using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Infrastructure.Protocol.Core;
using DurofixToolKit.Infrastructure.Protocol.Messages;
using DurofixToolKit.Infrastructure.Strategies.Implementations;
using System.Net.Sockets;
using System.Text;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed partial class ToolSession
    {
        private void HandlePendingCommandChanged(object? sender, EventArgs e) =>
            NotifyStateChanged(nameof(PendingCommandMid));

        private void HandleSettingsChanged(object? sender, EventArgs e) =>
            NotifyStateChanged(nameof(BusinessTimeoutExpiresAt));

        private async Task MaintenanceLoopAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    var settings = _settingsService.Current;
                    await Task.Delay(
                        settings.MaintenanceCheckInterval,
                        _timeProvider,
                        cancellationToken).ConfigureAwait(false);

                    if (GetElapsed(_businessLastActivityTimestamp) >= settings.BusinessInactivityTimeout)
                    {
                        await CloseFromMaintenanceAsync(
                            "Business inactivity timeout",
                            isFault: false).ConfigureAwait(false);
                        return;
                    }

                    if (IsAwaitingKeepAliveResponse)
                    {
                        if (GetElapsed(_keepAliveSentTimestamp) >= settings.KeepAliveResponseTimeout)
                        {
                            await CloseFromMaintenanceAsync(
                                "Keepalive response timeout",
                                isFault: true).ConfigureAwait(false);
                            return;
                        }

                        continue;
                    }

                    if (GetElapsed(_protocolLastExchangeTimestamp) >= settings.KeepAliveInactivityInterval)
                    {
                        await SendMessageAsync(new KeepAliveMessage(), cancellationToken).ConfigureAwait(false);
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                await CloseFromMaintenanceAsync(exception.Message, isFault: true).ConfigureAwait(false);
            }
        }

        private async Task CloseFromMaintenanceAsync(string reason, bool isFault)
        {
            _diagnosticLog.Error(Endpoint, $"Maintenance closing session | Fault={isFault} | Reason={reason}");
            LastError = reason;
            State = isFault ? ToolSessionState.Faulted : ToolSessionState.Closing;
            IsAwaitingKeepAliveResponse = false;
            _commandQueue.FailPending(new TimeoutException(reason));

            if (_connectionCancellation is not null)
            {
                await _connectionCancellation.CancelAsync().ConfigureAwait(false);
            }

            _networkStream?.Dispose();
            _tcpClient?.Dispose();

            if (!isFault)
            {
                _stopRequested = true;
                State = ToolSessionState.Disconnected;
            }
            else
            {
                ScheduleReconnect(new TimeoutException(reason));
            }
        }

        private static TimeSpan GetReconnectBaseDelay(int attempt, TimeSpan maximumDelay)
        {
            var seconds = attempt switch
            {
                <= 1 => 1,
                2 => 2,
                3 => 5,
                _ => 10
            };
            return TimeSpan.FromTicks(Math.Min(TimeSpan.FromSeconds(seconds).Ticks, maximumDelay.Ticks));
        }

        private void ScheduleReconnect(Exception reason)
        {
            var settings = _settingsService.Current;
            if (_stopRequested || _disposed || !settings.EnableAutomaticReconnect)
                return;

            lock (_reconnectSync)
            {
                if (_reconnectLoopTask is { IsCompleted: false })
                    return;

                _reconnectCancellation?.Dispose();
                _reconnectCancellation = new CancellationTokenSource();
                _reconnectLoopTask = ReconnectLoopAsync(reason, _reconnectCancellation.Token);
            }
        }

        private async Task ReconnectLoopAsync(Exception initialReason, CancellationToken cancellationToken)
        {
            var reason = initialReason;
            try
            {
                while (!cancellationToken.IsCancellationRequested && !_stopRequested && !_disposed)
                {
                    var settings = _settingsService.Current;
                    var attempt = ReconnectAttemptCount + 1;
                    if (settings.MaximumReconnectAttempts > 0 && attempt > settings.MaximumReconnectAttempts)
                    {
                        LastError = $"Automatic reconnect stopped after {ReconnectAttemptCount} attempts. Last error: {reason.Message}";
                        State = ToolSessionState.Faulted;
                        return;
                    }

                    if (GetElapsed(_businessLastActivityTimestamp) >= settings.BusinessInactivityTimeout)
                    {
                        _stopRequested = true;
                        LastError = "Business inactivity timeout";
                        State = ToolSessionState.Disconnected;
                        return;
                    }

                    ReconnectAttemptCount = attempt;
                    var baseDelay = GetReconnectBaseDelay(attempt, settings.MaximumReconnectDelay);
                    var jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(0, 251));
                    var delay = TimeSpan.FromTicks(Math.Min(
                        (baseDelay + jitter).Ticks,
                        settings.MaximumReconnectDelay.Ticks));
                    NextReconnectAt = _timeProvider.GetUtcNow() + delay;
                    State = ToolSessionState.Reconnecting;
                    _diagnosticLog.Error(
                        Endpoint,
                        $"Reconnect scheduled | Attempt={attempt} | Delay={delay} | RetryAt={NextReconnectAt:O} | " +
                        $"ReasonType={reason.GetType().Name} | Reason={reason.Message}",
                        reason is SocketException or IOException ? reason : null);

                    await Task.Delay(delay, _timeProvider, cancellationToken).ConfigureAwait(false);
                    NextReconnectAt = null;
                    if (_stopRequested || cancellationToken.IsCancellationRequested)
                        return;

                    try
                    {
                        State = ToolSessionState.Faulted;
                        await StartAsync(
                            subscribeToTighteningResults: true,
                            resetBusinessTimeout: false,
                            cancellationToken).ConfigureAwait(false);
                        if (State != ToolSessionState.Ready)
                            throw new OpenProtocolException($"Reconnect attempt ended in state {State}.");

                        _diagnosticLog.Info(Endpoint, $"Reconnect succeeded | Attempt={attempt}");
                        ReconnectAttemptCount = 0;
                        NextReconnectAt = null;
                        await RestoreProgramAfterReconnectAsync(cancellationToken).ConfigureAwait(false);
                        return;
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception exception)
                    {
                        reason = exception;
                        LastError = $"Reconnect attempt {attempt} failed: {exception.Message}";
                        _diagnosticLog.Error(Endpoint, $"Reconnect failed | Attempt={attempt}", exception);
                    }
                }
            }
            finally
            {
                NextReconnectAt = null;
                lock (_reconnectSync)
                {
                    if (_reconnectLoopTask?.Id == Task.CurrentId)
                        _reconnectLoopTask = null;
                }
            }
        }

        private async Task RestoreProgramAfterReconnectAsync(CancellationToken cancellationToken)
        {
            if (!_settingsService.Current.RestoreSelectedProgramAfterReconnect ||
                string.IsNullOrWhiteSpace(_lastAcceptedProgramId) ||
                _lastAcceptedProgramKind is null)
                return;

            try
            {
                var profile = _settingsService.Current.ControllerProfile with { ProgramKind = _lastAcceptedProgramKind.Value };
                var strategy = new ProgramSelectionStrategyFactory().Create(profile);
                await SelectProgramAsync(_lastAcceptedProgramId, strategy, cancellationToken).ConfigureAwait(false);
                _diagnosticLog.Info(
                    Endpoint,
                    $"Program restored after reconnect | Kind={_lastAcceptedProgramKind} | Program={_lastAcceptedProgramId}");
            }
            catch (Exception exception)
            {
                State = ToolSessionState.Ready;
                LastError = $"Reconnect succeeded, but program restore failed: {exception.Message}";
                _diagnosticLog.Error(Endpoint, "Program restore after reconnect failed; connection remains Ready", exception);
            }
        }

        private void MarkProtocolActivity()
        {
            _protocolLastExchangeTimestamp = _timeProvider.GetTimestamp();
            ProtocolLastExchange = _timeProvider.GetUtcNow();
        }

        private void MarkBusinessActivity()
        {
            _businessLastActivityTimestamp = _timeProvider.GetTimestamp();
            BusinessLastActivity = _timeProvider.GetUtcNow();
            NotifyStateChanged(nameof(BusinessTimeoutExpiresAt));
        }

        private TimeSpan GetElapsed(long startingTimestamp) =>
            _timeProvider.GetElapsedTime(startingTimestamp, _timeProvider.GetTimestamp());

        private static string EscapeReceivedBytes(ReadOnlySpan<byte> bytes)
        {
            var builder = new StringBuilder(bytes.Length + 16);
            foreach (var value in bytes)
            {
                builder.Append(value switch
                {
                    0 => "<NUL>",
                    >= 32 and <= 126 => ((char)value).ToString(),
                    _ => $"\\x{value:X2}"
                });
            }
            return builder.ToString();
        }

        private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
