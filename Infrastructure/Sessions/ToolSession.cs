using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Core;
using DurofixToolKit.Infrastructure.Protocol.Messages;
using System.Net.Sockets;
using System.Runtime.CompilerServices;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed partial class ToolSession : IToolSession
    {
        private const int ReceiveBufferSize = 8192;
        private static long s_resultReceiveSequence;

        private readonly ISettingsService _settingsService;
        private readonly TimeProvider _timeProvider;
        private readonly IDiagnosticLogService _diagnosticLog;
        private readonly OpenProtocolFrameCodec _encoder = new();
        private readonly OpenProtocolMessageCodec _messageCodec = new();
        private readonly OpenProtocolStreamDecoder _streamDecoder;
        private readonly SemaphoreSlim _lifecycleGate = new(1, 1);
        private readonly SemaphoreSlim _sendGate = new(1, 1);
        private readonly ToolCommandQueue _commandQueue;
        private TcpClient? _tcpClient;
        private NetworkStream? _networkStream;
        private CancellationTokenSource? _connectionCancellation;
        private Task? _receiveLoopTask;
        private Task? _maintenanceLoopTask;
        private ToolSessionState _state = ToolSessionState.Disconnected;
        private string? _lastError;
        private DateTimeOffset _protocolLastExchange;
        private DateTimeOffset _businessLastActivity;
        private DateTimeOffset? _lastResultAt;
        private string? _selectedProgramId;
        private ProgramKind? _selectedProgramKind;
        private ProgramSelectionState _programSelectionState;
        private bool _isAwaitingKeepAliveResponse;
        private bool _isTighteningResultSubscribed;
        private long _protocolLastExchangeTimestamp;
        private long _businessLastActivityTimestamp;
        private long _keepAliveSentTimestamp;
        private readonly HashSet<LastTighteningResultMessage> _receivedTighteningResults = [];
        private readonly object _reconnectSync = new();
        private CancellationTokenSource? _reconnectCancellation;
        private Task? _reconnectLoopTask;
        private int _reconnectAttemptCount;
        private DateTimeOffset? _nextReconnectAt;
        private bool _stopRequested;
        private string? _lastAcceptedProgramId;
        private ProgramKind? _lastAcceptedProgramKind;
        private bool _disposed;

        public ToolSession(
            ToolEndpoint endpoint,
            ISettingsService settingsService,
            TimeProvider timeProvider,
            IDiagnosticLogService diagnosticLog)
        {
            Endpoint = endpoint;
            _settingsService = settingsService;
            _timeProvider = timeProvider;
            _diagnosticLog = diagnosticLog;
            _streamDecoder = new OpenProtocolStreamDecoder(_encoder);
            _commandQueue = new ToolCommandQueue(SendMessageAsync);
            _commandQueue.PendingCommandChanged += HandlePendingCommandChanged;
            _settingsService.SettingsChanged += HandleSettingsChanged;

            var now = _timeProvider.GetUtcNow();
            var timestamp = _timeProvider.GetTimestamp();
            _protocolLastExchange = now;
            _businessLastActivity = now;
            _protocolLastExchangeTimestamp = timestamp;
            _businessLastActivityTimestamp = timestamp;
        }

        public event EventHandler<ToolSessionChangedEventArgs>? StateChanged;

        public event EventHandler<OpenProtocolMessageReceivedEventArgs>? MessageReceived;

        private bool SetSessionProperty<T>(
        ref T field,
        T value,
        [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;

            field = value;
            StateChanged?.Invoke(
                this,
                new ToolSessionChangedEventArgs(propertyName ?? string.Empty));

            return true;
        }

        private void NotifyStateChanged(string propertyName)
        {
            StateChanged?.Invoke(this, new ToolSessionChangedEventArgs(propertyName));
        }

        public ToolEndpoint Endpoint { get; }

        public ToolSessionState State
        {
            get => _state;
            private set => SetSessionProperty(ref _state, value);
        }

        public string? LastError
        {
            get => _lastError;
            private set
            {
                if (SetSessionProperty(ref _lastError, value) && !string.IsNullOrWhiteSpace(value))
                    _diagnosticLog.Error(Endpoint, $"LastError updated | {value}");
            }
        }

        public int? PendingCommandMid => _commandQueue.PendingMid;

        public DateTimeOffset ProtocolLastExchange
        {
            get => _protocolLastExchange;
            private set => SetSessionProperty(ref _protocolLastExchange, value);
        }

        public DateTimeOffset BusinessLastActivity
        {
            get => _businessLastActivity;
            private set => SetSessionProperty(ref _businessLastActivity, value);
        }

        public DateTimeOffset? LastResultAt
        {
            get => _lastResultAt;
            private set => SetSessionProperty(ref _lastResultAt, value);
        }

        public DateTimeOffset BusinessTimeoutExpiresAt =>
            BusinessLastActivity + _settingsService.Current.BusinessInactivityTimeout;

        public string? SelectedProgramId
        {
            get => _selectedProgramId;
            private set => SetSessionProperty(ref _selectedProgramId, value);
        }

        public ProgramKind? SelectedProgramKind
        {
            get => _selectedProgramKind;
            private set => SetSessionProperty(ref _selectedProgramKind, value);
        }

        public ProgramSelectionState ProgramSelectionState
        {
            get => _programSelectionState;
            private set => SetSessionProperty(ref _programSelectionState, value);
        }

        public bool IsAwaitingKeepAliveResponse
        {
            get => _isAwaitingKeepAliveResponse;
            private set => SetSessionProperty(ref _isAwaitingKeepAliveResponse, value);
        }

        public bool IsTighteningResultSubscribed
        {
            get => _isTighteningResultSubscribed;
            private set => SetSessionProperty(ref _isTighteningResultSubscribed, value);
        }

        public int ReconnectAttemptCount
        {
            get => _reconnectAttemptCount;
            private set => SetSessionProperty(ref _reconnectAttemptCount, value);
        }

        public DateTimeOffset? NextReconnectAt
        {
            get => _nextReconnectAt;
            private set => SetSessionProperty(ref _nextReconnectAt, value);
        }

        public ToolSessionSnapshot GetSnapshot() => new(
            Endpoint,
            State,
            LastError,
            PendingCommandMid,
            ProtocolLastExchange,
            BusinessLastActivity,
            LastResultAt,
            BusinessTimeoutExpiresAt,
            SelectedProgramId,
            SelectedProgramKind,
            ProgramSelectionState,
            IsAwaitingKeepAliveResponse,
            IsTighteningResultSubscribed,
            ReconnectAttemptCount,
            NextReconnectAt);

        public Task StartAsync(CancellationToken cancellationToken) =>
            StartAsync(
                subscribeToTighteningResults: true,
                resetBusinessTimeout: true,
                cancellationToken);

        public async Task StartAsync(
            bool subscribeToTighteningResults,
            bool resetBusinessTimeout,
            CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            _stopRequested = false;
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                _diagnosticLog.Info(
                    Endpoint,
                    $"Start requested | State={State} | SubscribeResults={subscribeToTighteningResults} | " +
                    $"ResultRevision={_settingsService.Current.TighteningResultRevision} | " +
                    $"ResetBusinessTimeout={resetBusinessTimeout}");
                if (resetBusinessTimeout)
                    MarkBusinessActivity();
                if (State == ToolSessionState.Ready)
                {
                    if (subscribeToTighteningResults && !_isTighteningResultSubscribed)
                    {
                        State = ToolSessionState.Subscribing;
                        var response = await ExecuteCommandAsync(
                            new LastTighteningResultSubscribeMessage(
                                _settingsService.Current.TighteningResultRevision,
                                NoAck: false),
                            cancellationToken).ConfigureAwait(false);
                        ThrowIfCommandRejected(response);
                        IsTighteningResultSubscribed = true;
                        State = ToolSessionState.Ready;
                    }
                    return;
                }

                await CloseTransportAsync(waitForReceiveLoop: true).ConfigureAwait(false);
                _commandQueue.Reset();
                _streamDecoder.Reset();
                _receivedTighteningResults.Clear();
                LastError = null;
                IsAwaitingKeepAliveResponse = false;
                IsTighteningResultSubscribed = false;
                State = ToolSessionState.Connecting;

                _connectionCancellation = new CancellationTokenSource();
                _tcpClient = new TcpClient();

                using var connectCancellation = CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken,
                    _connectionCancellation.Token);
                connectCancellation.CancelAfter(_settingsService.Current.ConnectTimeout);

                await _tcpClient.ConnectAsync(
                    Endpoint.Host,
                    Endpoint.Port,
                    connectCancellation.Token).ConfigureAwait(false);

                _diagnosticLog.Info(Endpoint, "TCP connected");

                _networkStream = _tcpClient.GetStream();
                MarkProtocolActivity();
                _receiveLoopTask = ReceiveLoopAsync(_networkStream, _connectionCancellation.Token);

                using var startupCancellation = CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken,
                    _connectionCancellation.Token);

                State = ToolSessionState.StartingCommunication;
                var startResponse = await ExecuteCommandAsync(
                    new CommunicationStartMessage(_settingsService.Current.CommunicationStartRevision),
                    startupCancellation.Token).ConfigureAwait(false);
                ThrowIfCommandRejected(startResponse);

                if (subscribeToTighteningResults)
                {
                    State = ToolSessionState.Subscribing;
                    var subscribeResponse = await ExecuteCommandAsync(
                        new LastTighteningResultSubscribeMessage(
                            _settingsService.Current.TighteningResultRevision,
                            NoAck: false),
                        startupCancellation.Token).ConfigureAwait(false);
                    ThrowIfCommandRejected(subscribeResponse);
                    IsTighteningResultSubscribed = true;
                }

                State = ToolSessionState.Ready;
                _diagnosticLog.Info(
                    Endpoint,
                    $"Session Ready | TighteningSubscription={_isTighteningResultSubscribed}");
                _maintenanceLoopTask = MaintenanceLoopAsync(_connectionCancellation.Token);
            }
            catch (OpenProtocolCommandTimeoutException exception)
                when (State == ToolSessionState.Subscribing && _networkStream is not null)
            {
                LastError = exception.Message +
                    " Connection remains open; subscription state is unconfirmed.";
                _diagnosticLog.Error(
                    Endpoint,
                    "MID 0060 response timeout; keeping TCP open and continuing with unconfirmed subscription",
                    exception);
                IsTighteningResultSubscribed = true;
                State = ToolSessionState.Ready;
                _maintenanceLoopTask ??= MaintenanceLoopAsync(_connectionCancellation!.Token);
            }
            catch (OpenProtocolCommandTimeoutException exception)
            {
                _diagnosticLog.Error(
                    Endpoint,
                    $"Start command timeout | State={State}; TCP remains open",
                    exception);
                LastError = exception.Message + " TCP connection remains open.";
                State = ToolSessionState.Faulted;
                _maintenanceLoopTask ??= MaintenanceLoopAsync(_connectionCancellation!.Token);
                ScheduleReconnect(exception);
                throw;
            }
            catch (Exception exception)
            {
                _diagnosticLog.Error(Endpoint, $"Start failed | State={State}", exception);
                LastError = exception.Message;
                State = ToolSessionState.Faulted;
                _commandQueue.FailPending(exception);
                await CloseTransportAsync(waitForReceiveLoop: true).ConfigureAwait(false);
                ScheduleReconnect(exception);
                throw;
            }
            finally
            {
                _lifecycleGate.Release();
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _stopRequested = true;
            CancellationTokenSource? reconnectCancellation;
            lock (_reconnectSync)
                reconnectCancellation = _reconnectCancellation;
            reconnectCancellation?.Cancel();
            _connectionCancellation?.Cancel();
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                if (State == ToolSessionState.Disconnected && _tcpClient is null)
                {
                    return;
                }

                State = ToolSessionState.Closing;
                _commandQueue.FailPending(new OperationCanceledException("Tool session is closing."));
                await CloseTransportAsync(waitForReceiveLoop: true).ConfigureAwait(false);
                IsAwaitingKeepAliveResponse = false;
                State = ToolSessionState.Disconnected;
                NextReconnectAt = null;
                ReconnectAttemptCount = 0;
            }
            finally
            {
                _lifecycleGate.Release();
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            await StopAsync(CancellationToken.None).ConfigureAwait(false);
            Task? reconnectLoop;
            lock (_reconnectSync)
                reconnectLoop = _reconnectLoopTask;
            if (reconnectLoop is not null)
            {
                try { await reconnectLoop.ConfigureAwait(false); }
                catch (OperationCanceledException) { }
            }
            _disposed = true;
            _commandQueue.PendingCommandChanged -= HandlePendingCommandChanged;
            _settingsService.SettingsChanged -= HandleSettingsChanged;
            _commandQueue.Dispose();
            _sendGate.Dispose();
            _lifecycleGate.Dispose();
        }

    }
}
