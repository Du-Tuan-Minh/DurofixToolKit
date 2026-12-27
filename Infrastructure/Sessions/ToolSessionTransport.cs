using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Infrastructure.Protocol.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Core;
using DurofixToolKit.Infrastructure.Protocol.Messages;
using System.Net.Sockets;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed partial class ToolSession
    {
        private async Task<IOpenProtocolMessage> ExecuteCommandAsync(
            IOpenProtocolMessage command,
            CancellationToken cancellationToken)
        {
            return await _commandQueue.EnqueueAsync(
                command,
                response => IsExpectedResponse(command, response),
                _settingsService.Current.CommandTimeout,
                cancellationToken).ConfigureAwait(false);
        }

        private static bool IsExpectedResponse(
            IOpenProtocolMessage command,
            IOpenProtocolMessage response)
        {
            if (command.Mid == 1)
            {
                return response is CommunicationStartAcknowledgementMessage or
                    CommandErrorMessage { FailedMid: 1 };
            }

            return response is CommandAcceptedMessage accepted && accepted.AcceptedMid == command.Mid ||
                   response is CommandErrorMessage error && error.FailedMid == command.Mid;
        }

        private async Task SendMessageAsync(
            IOpenProtocolMessage message,
            CancellationToken cancellationToken)
        {
            var stream = _networkStream ??
                throw new InvalidOperationException("Tool session is not connected.");
            var frame = _messageCodec.CreateFrame(message);
            var bytes = _encoder.Encode(frame);

            await _sendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                _diagnosticLog.Frame(Endpoint, "TX", frame, bytes);
                await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
                _diagnosticLog.Info(Endpoint, $"TX completed | MID={message.Mid:0000} | Bytes={bytes.Length}");
                MarkProtocolActivity();

                switch (message)
                {
                    case SelectJobMessage selectJob:
                        SelectedProgramKind = ProgramKind.Job;
                        SelectedProgramId = selectJob.JobId;
                        ProgramSelectionState = ProgramSelectionState.Pending;
                        MarkBusinessActivity();
                        break;
                    case SelectParameterSetMessage selectParameterSet:
                        SelectedProgramKind = ProgramKind.ParameterSet;
                        SelectedProgramId = selectParameterSet.ParameterSetId;
                        ProgramSelectionState = ProgramSelectionState.Pending;
                        MarkBusinessActivity();
                        break;
                    case KeepAliveMessage:
                        IsAwaitingKeepAliveResponse = true;
                        _keepAliveSentTimestamp = _timeProvider.GetTimestamp();
                        break;
                }
            }
            finally
            {
                _sendGate.Release();
            }
        }

        private async Task ReceiveLoopAsync(
      NetworkStream stream,
      CancellationToken cancellationToken)
        {
            var receiveBuffer = new byte[ReceiveBufferSize];

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    var bytesRead = await stream
                        .ReadAsync(receiveBuffer, cancellationToken)
                        .ConfigureAwait(false);

                    if (bytesRead == 0)
                    {
                        throw new IOException("Controller closed the TCP connection.");
                    }

                    IReadOnlyList<OpenProtocolFrame> frames;
                    try
                    {
                        frames = _streamDecoder.Append(
                            receiveBuffer.AsSpan(0, bytesRead));
                    }
                    catch (Exception exception)
                    {
                        LogReceiveDecodeFailure(receiveBuffer, bytesRead, exception);
                        throw;
                    }

                    _diagnosticLog.Info(
                        Endpoint,
                        $"RX chunk | Bytes={bytesRead} | CompleteFrames={frames.Count}");

                    foreach (var frame in frames)
                    {
                        _diagnosticLog.Frame(
                            Endpoint,
                            "RX",
                            frame,
                            _encoder.Encode(frame));

                        MarkProtocolActivity();

                        var message = _messageCodec.Parse(frame);
                        var receivedAt = _timeProvider.GetUtcNow();
                        var receiveSequence = message is LastTighteningResultMessage
                            ? Interlocked.Increment(ref s_resultReceiveSequence)
                            : 0;

                        var isDuplicate = UpdateMessageState(message, receivedAt);
                        var matchedPendingCommand =
                            _commandQueue.TryHandleResponse(message);

                        if (message is CommandAcceptedMessage or CommandErrorMessage)
                        {
                            _diagnosticLog.Info(
                                Endpoint,
                                $"Command response correlation | MID={message.Mid:0000} | " +
                                $"MatchedPending={matchedPendingCommand} | " +
                                $"PendingNow={PendingCommandMid?.ToString("0000") ?? "none"}");
                        }

                        if (message is LastTighteningResultMessage)
                        {
                            await SendMessageAsync(
                                new LastTighteningResultAcknowledgementMessage(),
                                cancellationToken).ConfigureAwait(false);
                        }

                        MessageReceived?.Invoke(
                            this,
                            new OpenProtocolMessageReceivedEventArgs(
                                message,
                                receivedAt,
                                isDuplicate,
                                receiveSequence));
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                _diagnosticLog.Error(
                    Endpoint,
                    $"Receive loop failed | State={State}",
                    exception);

                LastError = exception.Message;
                _commandQueue.FailPending(exception);
                _connectionCancellation?.Cancel();

                if (State != ToolSessionState.Closing)
                {
                    State = ToolSessionState.Faulted;
                    ScheduleReconnect(exception);
                }
            }
            finally
            {
                stream.Dispose();
            }
        }

        private void LogReceiveDecodeFailure(
            byte[] receiveBuffer,
            int bytesRead,
            Exception exception)
        {
            var failedChunk = receiveBuffer.AsSpan(0, bytesRead);

            _diagnosticLog.Error(
                Endpoint,
                $"RX decode failed | Bytes={bytesRead} | " +
                $"ASCII=\"{EscapeReceivedBytes(failedChunk)}\" | " +
                $"HEX={Convert.ToHexString(failedChunk)}",
                exception);
        }

        private bool UpdateMessageState(IOpenProtocolMessage message, DateTimeOffset receivedAt)
        {
            var isDuplicate = false;
            switch (message)
            {
                case LastTighteningResultMessage result:
                    // Some Durofix firmware/simulators reuse Tightening ID across
                    // distinct cycles. Record equality identifies a true retransmission
                    // while allowing the same ID with a new timestamp/counter/result.
                    isDuplicate = !_receivedTighteningResults.Add(result);
                    if (!isDuplicate)
                    {
                        LastResultAt = receivedAt;
                        MarkBusinessActivity();
                    }
                    IsTighteningResultSubscribed = true;
                    if (LastError?.Contains("subscription state is unconfirmed", StringComparison.Ordinal) == true)
                        LastError = null;
                    break;
                case KeepAliveMessage:
                    IsAwaitingKeepAliveResponse = false;
                    break;
                case CommandAcceptedMessage { AcceptedMid: 18 or 38 }:
                    ProgramSelectionState = ProgramSelectionState.Accepted;
                    LastError = null;
                    break;
                case CommandErrorMessage { FailedMid: 18 or 38 } error:
                    ProgramSelectionState = ProgramSelectionState.Rejected;
                    LastError = $"{Endpoint} | {SelectedProgramKind} | Program ID {SelectedProgramId} | " +
                                $"MID {error.FailedMid:0000} | Error {error.ErrorCode:00}: {error.Description}";
                    break;
                case CommandAcceptedMessage { AcceptedMid: 60 }:
                    IsTighteningResultSubscribed = true;
                    if (LastError?.Contains("subscription state is unconfirmed", StringComparison.Ordinal) == true)
                        LastError = null;
                    break;
                case CommandErrorMessage { FailedMid: 60 } error:
                    IsTighteningResultSubscribed = false;
                    LastError = $"{Endpoint} | MID 0060 | Error {error.ErrorCode:00}: {error.Description}";
                    break;
            }

            return isDuplicate;
        }

        private static void ThrowIfCommandRejected(IOpenProtocolMessage response)
        {
            if (response is CommandErrorMessage error)
            {
                throw new OpenProtocolCommandException(error.FailedMid, error.ErrorCode, error.Description);
            }
        }

        private async Task CloseTransportAsync(bool waitForReceiveLoop)
        {
            var cancellation = _connectionCancellation;
            var stream = _networkStream;
            var client = _tcpClient;
            var receiveLoop = _receiveLoopTask;
            var maintenanceLoop = _maintenanceLoopTask;

            _connectionCancellation = null;
            _networkStream = null;
            _tcpClient = null;
            _receiveLoopTask = null;
            _maintenanceLoopTask = null;

            if (cancellation is not null)
            {
                await cancellation.CancelAsync().ConfigureAwait(false);
            }

            stream?.Dispose();
            client?.Dispose();

            if (waitForReceiveLoop && receiveLoop is not null)
            {
                try
                {
                    await receiveLoop.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
            }

            if (maintenanceLoop is not null)
            {
                try
                {
                    await maintenanceLoop.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
            }

            cancellation?.Dispose();
            IsTighteningResultSubscribed = false;
            _streamDecoder.Reset();
        }

    }
}
