using DurofixToolKit.Infrastructure.Protocol.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Core;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed class ToolCommandQueue : IDisposable
    {
        private readonly Func<IOpenProtocolMessage, CancellationToken, Task> _sendAsync;
        private readonly SemaphoreSlim _commandGate = new(1, 1);
        private readonly object _sync = new();
        private PendingCommand? _pending;
        private Exception? _fault;
        private bool _disposed;

        public ToolCommandQueue(Func<IOpenProtocolMessage, CancellationToken, Task> sendAsync)
        {
            _sendAsync = sendAsync ?? throw new ArgumentNullException(nameof(sendAsync));
        }

        public event EventHandler? PendingCommandChanged;

        public int? PendingMid
        {
            get
            {
                lock (_sync)
                {
                    return _pending?.CommandMid;
                }
            }
        }

        public async Task<IOpenProtocolMessage> EnqueueAsync(
            IOpenProtocolMessage command,
            Func<IOpenProtocolMessage, bool> isExpectedResponse,
            TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            ArgumentNullException.ThrowIfNull(isExpectedResponse);

            if (timeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(timeout));
            }

            await _commandGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                PendingCommand pending;
                lock (_sync)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);

                    if (_fault is not null)
                    {
                        throw new OpenProtocolException(
                            "The command queue is faulted and must be reset by reconnecting.",
                            _fault);
                    }

                    pending = new PendingCommand(command.Mid, isExpectedResponse);
                    _pending = pending;
                }

                PendingCommandChanged?.Invoke(this, EventArgs.Empty);

                try
                {
                    await _sendAsync(command, cancellationToken).ConfigureAwait(false);
                    return await pending.Completion.Task.WaitAsync(timeout, cancellationToken).ConfigureAwait(false);
                }
                catch (TimeoutException)
                {
                    var timeoutException = new OpenProtocolCommandTimeoutException(command.Mid, timeout);
                    throw timeoutException;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                finally
                {
                    ClearPending(pending);
                }
            }
            finally
            {
                _commandGate.Release();
            }
        }

        public bool TryHandleResponse(IOpenProtocolMessage message)
        {
            ArgumentNullException.ThrowIfNull(message);
            PendingCommand? pending;

            lock (_sync)
            {
                pending = _pending;
                if (pending is null || !pending.IsExpectedResponse(message))
                {
                    return false;
                }

                _pending = null;
            }

            PendingCommandChanged?.Invoke(this, EventArgs.Empty);
            return pending.Completion.TrySetResult(message);
        }

        public void FailPending(Exception exception)
        {
            ArgumentNullException.ThrowIfNull(exception);
            PendingCommand? pending;

            lock (_sync)
            {
                _fault = exception;
                pending = _pending;
                _pending = null;
            }

            PendingCommandChanged?.Invoke(this, EventArgs.Empty);
            pending?.Completion.TrySetException(exception);
        }

        public void Reset()
        {
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_pending is not null)
                {
                    throw new InvalidOperationException("Cannot reset a command queue while a command is pending.");
                }

                _fault = null;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            FailPending(new ObjectDisposedException(nameof(ToolCommandQueue)));
            _commandGate.Dispose();
        }

        private void ClearPending(PendingCommand pending)
        {
            var changed = false;
            lock (_sync)
            {
                if (ReferenceEquals(_pending, pending))
                {
                    _pending = null;
                    changed = true;
                }
            }

            if (changed)
            {
                PendingCommandChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private sealed class PendingCommand(
            int commandMid,
            Func<IOpenProtocolMessage, bool> isExpectedResponse)
        {
            public int CommandMid { get; } = commandMid;

            public Func<IOpenProtocolMessage, bool> IsExpectedResponse { get; } = isExpectedResponse;

            public TaskCompletionSource<IOpenProtocolMessage> Completion { get; } =
                new(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }
}
