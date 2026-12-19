using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Infrastructure.Protocol.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Messages;
using DurofixToolKit.Infrastructure.Strategies.Abstractions;
using System.Net.Sockets;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed partial class ToolSession
    {
        public async Task SelectProgramAsync(
            string programId,
            IProgramSelectionStrategy strategy,
            CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(strategy);
            strategy.Validate(programId);

            await StartAsync(cancellationToken).ConfigureAwait(false);

            var command = strategy.CreateSelectionMessage(programId);
            IOpenProtocolMessage response;
            try
            {
                response = await ExecuteCommandAsync(command, cancellationToken).ConfigureAwait(false);
            }
            catch (OpenProtocolCommandTimeoutException exception)
            {
                _diagnosticLog.Error(
                    Endpoint,
                    $"Program selection response timeout; keeping TCP open | Kind={strategy.ProgramKind} | " +
                    $"Program={programId} | MID={command.Mid:0000}",
                    exception);
                ProgramSelectionState = ProgramSelectionState.TimedOut;
                LastError = $"{Endpoint} | {strategy.ProgramKind} | Program ID {programId} | " +
                            $"MID {command.Mid:0000}: {exception.Message} TCP connection remains open.";
                State = ToolSessionState.Ready;
                throw;
            }
            catch (Exception exception)
            {
                _diagnosticLog.Error(
                    Endpoint,
                    $"Program selection failed | Kind={strategy.ProgramKind} | Program={programId} | MID={command.Mid:0000}",
                    exception);
                ProgramSelectionState = ProgramSelectionState.Rejected;
                LastError = $"{Endpoint} | {strategy.ProgramKind} | Program ID {programId} | " +
                            $"MID {command.Mid:0000}: {exception.Message}";
                State = ToolSessionState.Faulted;
                _connectionCancellation?.Cancel();
                if (exception is SocketException or IOException)
                    ScheduleReconnect(exception);
                throw;
            }

            if (response is CommandErrorMessage error)
            {
                ProgramSelectionState = ProgramSelectionState.Rejected;
                var selectionException = new ProgramSelectionException(
                    Endpoint,
                    strategy.ProgramKind,
                    programId,
                    command.Mid,
                    error.ErrorCode);
                LastError = selectionException.Message;
                throw selectionException;
            }

            ProgramSelectionState = ProgramSelectionState.Accepted;
            _lastAcceptedProgramId = programId;
            _lastAcceptedProgramKind = strategy.ProgramKind;
            LastError = null;
        }

        public async Task SetToolEnabledAsync(bool enabled, CancellationToken cancellationToken)
        {
            await StartAsync(subscribeToTighteningResults: false, resetBusinessTimeout: false, cancellationToken)
                .ConfigureAwait(false);
            var command = enabled ? (IOpenProtocolMessage)new EnableToolMessage() : new DisableToolMessage();
            var response = await ExecuteCommandAsync(command, cancellationToken).ConfigureAwait(false);
            ThrowIfCommandRejected(response);
            LastError = null;
            _diagnosticLog.Info(Endpoint, $"Tool {(enabled ? "enabled" : "disabled")} | MID={command.Mid:0000}");
        }

        public async Task SetTighteningResultSubscriptionAsync(
            bool subscribe,
            int revision,
            CancellationToken cancellationToken)
        {
            if (revision is not (1 or 999))
                throw new ArgumentOutOfRangeException(nameof(revision), "MID 0061 revision must be 1 or 999.");

            await StartAsync(subscribeToTighteningResults: false, resetBusinessTimeout: false, cancellationToken)
                .ConfigureAwait(false);
            var command = subscribe
                ? (IOpenProtocolMessage)new LastTighteningResultSubscribeMessage(revision, NoAck: false)
                : new LastTighteningResultUnsubscribeMessage();
            var response = await ExecuteCommandAsync(command, cancellationToken).ConfigureAwait(false);
            ThrowIfCommandRejected(response);
            IsTighteningResultSubscribed = subscribe;
            LastError = null;
            _diagnosticLog.Info(Endpoint, $"Tightening result {(subscribe ? "subscribed" : "unsubscribed")} | MID={command.Mid:0000} | Revision={revision}");
        }

        public async Task<JobDeselectionResult> DisableJobAsync(
            IJobDeselectionStrategy strategy,
            bool requiresTighteningSubscription,
            CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(strategy);
            try
            {
                await StartAsync(
                    requiresTighteningSubscription,
                    resetBusinessTimeout: true,
                    cancellationToken).ConfigureAwait(false);

                if (!strategy.IsVerified)
                {
                    LastError = "Disable Job chưa được xác minh cho firmware này";
                    return new JobDeselectionResult(JobDeselectionOutcome.Unsupported, LastError);
                }

                int? acceptedMid = null;
                foreach (var message in strategy.CreateMessages())
                {
                    var response = await ExecuteCommandAsync(message, cancellationToken).ConfigureAwait(false);
                    if (response is CommandErrorMessage error)
                    {
                        LastError = $"Disable Job failed: MID {message.Mid:0000}, error {error.ErrorCode:00} - {error.Description}";
                        return new JobDeselectionResult(
                            JobDeselectionOutcome.Failed, LastError, message.Mid, error.ErrorCode);
                    }
                    acceptedMid = message.Mid;
                }

                if (strategy.CommandAcceptanceVerifiesDeselection)
                {
                    SelectedProgramId = null;
                    SelectedProgramKind = null;
                    ProgramSelectionState = ProgramSelectionState.None;
                    LastError = null;
                    return new JobDeselectionResult(
                        JobDeselectionOutcome.Verified,
                        "Disable Job accepted and deselection is verified by the controller profile.",
                        acceptedMid);
                }

                LastError = "Command accepted, but the deselected state has not been verified.";
                return new JobDeselectionResult(JobDeselectionOutcome.Accepted, LastError, acceptedMid);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                return new JobDeselectionResult(JobDeselectionOutcome.Failed, exception.Message);
            }
        }

    }
}
