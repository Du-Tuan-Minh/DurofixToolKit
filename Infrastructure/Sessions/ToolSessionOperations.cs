using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Protocol.Messages;
using DurofixToolKit.Infrastructure.Strategies.Implements;
using DurofixToolKit.Infrastructure.Strategies.Implementations;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed class ToolSessionOperations : IToolSessionOperations
    {
        private readonly IToolSessionManager _sessionManager;
        private readonly IToolEventPublisher _events;
        private readonly ILogger<ToolSessionOperations> _logger;
        private readonly ConcurrentDictionary<IToolSession, byte> _observedSessions = new();
        private readonly object _resultsLock = new();
        private readonly List<TighteningResult> _results = [];

        public ToolSessionOperations(
            IToolSessionManager sessionManager,
            IToolEventPublisher events,
            ILogger<ToolSessionOperations> logger)
        {
            _sessionManager = sessionManager;
            _events = events;
            _logger = logger;
        }

        public Task<IReadOnlyList<ToolSessionSnapshot>> GetSessionsAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            IReadOnlyList<ToolSessionSnapshot> snapshots = _sessionManager.Sessions
                .Select(CreateSnapshot)
                .ToArray();
            return Task.FromResult(snapshots);
        }

        public Task<IReadOnlyList<TighteningResult>> GetResultsAsync(
            ToolEndpoint? endpoint,
            CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            TighteningResult[] results;
            lock (_resultsLock)
            {
                results = _results
                    .Where(result => endpoint is null || result.Endpoint == endpoint)
                    .OrderByDescending(result => result.PcReceivedAt)
                    .ThenByDescending(result => result.ReceiveSequence)
                    .ToArray();
            }

            return Task.FromResult<IReadOnlyList<TighteningResult>>(results);
        }

        public void ClearResults()
        {
            lock (_resultsLock)
                _results.Clear();
        }

        public async Task StartAsync(
            ToolEndpoint endpoint,
            bool subscribeToResults,
            bool resetBusinessTimeout,
            CancellationToken ct)
        {
            var session = GetSession(endpoint);
            await session.StartAsync(
                subscribeToResults,
                resetBusinessTimeout,
                ct).ConfigureAwait(false);
        }

        public async Task SelectProgramAsync(
            ToolEndpoint endpoint,
            string programId,
            ControllerProfile profile,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(profile);

            var session = GetSession(endpoint);
            var strategy = new ProgramSelectionStrategyFactory().Create(profile);
            await session.SelectProgramAsync(programId, strategy, ct).ConfigureAwait(false);
        }

        public async Task<JobDeselectionResult> DisableJobAsync(
            ToolEndpoint endpoint,
            ControllerProfile profile,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(profile);

            var session = GetSession(endpoint);
            var strategy = JobDeselectionStrategies.Create(profile);
            return await session.DisableJobAsync(
                strategy,
                profile.DeselectionRequiresTighteningSubscription,
                ct).ConfigureAwait(false);
        }

        public async Task SetToolEnabledAsync(
            ToolEndpoint endpoint,
            bool enabled,
            CancellationToken ct)
        {
            var session = GetSession(endpoint);
            await session.SetToolEnabledAsync(enabled, ct).ConfigureAwait(false);
        }

        public async Task SetResultSubscriptionAsync(
            ToolEndpoint endpoint,
            bool subscribe,
            int revision,
            CancellationToken ct)
        {
            var session = GetSession(endpoint);
            await session.SetTighteningResultSubscriptionAsync(
                subscribe,
                revision,
                ct).ConfigureAwait(false);
        }

        public async Task StopAsync(ToolEndpoint endpoint, CancellationToken ct)
        {
            if (_sessionManager.TryGet(endpoint, out var session) && session is not null)
                await session.StopAsync(ct).ConfigureAwait(false);
        }

        public async Task RemoveAsync(ToolEndpoint endpoint, CancellationToken ct)
        {
            _sessionManager.TryGet(endpoint, out var session);
            try
            {
                await _sessionManager.RemoveAsync(endpoint, ct).ConfigureAwait(false);
            }
            finally
            {
                if (session is not null)
                    StopObserving(session);
            }
        }

        private IToolSession GetSession(ToolEndpoint endpoint)
        {
            var session = _sessionManager.GetOrCreate(endpoint);
            if (_observedSessions.TryAdd(session, 0))
            {
                session.StateChanged += HandleStateChanged;
                session.MessageReceived += HandleMessageReceived;
            }

            return session;
        }

        private void StopObserving(IToolSession session)
        {
            if (_observedSessions.TryRemove(session, out _))
            {
                session.StateChanged -= HandleStateChanged;
                session.MessageReceived -= HandleMessageReceived;
            }
        }

        private void HandleStateChanged(object? sender, ToolSessionChangedEventArgs args)
        {
            if (sender is not IToolSession session)
                return;

            Publish(_events.SessionChangedAsync(CreateSnapshot(session)));
        }

        private void HandleMessageReceived(object? sender, OpenProtocolMessageReceivedEventArgs args)
        {
            if (sender is not IToolSession session ||
                args.Message is not LastTighteningResultMessage message ||
                args.IsDuplicate)
            {
                return;
            }

            var result = new TighteningResult(
                args.ReceiveSequence,
                args.ReceivedAt,
                message.ToolTimestamp,
                session.Endpoint.Host,
                session.Endpoint.Port,
                message.ControllerName,
                message.CellId,
                message.ChannelId,
                message.JobId,
                message.ParameterSetId,
                message.TighteningId,
                message.Torque,
                message.Angle,
                message.TighteningStatus,
                message.TorqueStatus,
                message.AngleStatus,
                message.Revision);

            lock (_resultsLock)
                _results.Add(result);

            Publish(_events.TighteningResultReceivedAsync(result));
        }

        private void Publish(Task publication)
        {
            _ = publication.ContinueWith(
                task => _logger.LogError(task.Exception, "Failed to publish tool event"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);
        }

        private static ToolSessionSnapshot CreateSnapshot(IToolSession session) => new(
            session.Endpoint,
            session.State,
            session.LastError,
            session.PendingCommandMid,
            session.ProtocolLastExchange,
            session.BusinessLastActivity,
            session.LastResultAt,
            session.BusinessTimeoutExpiresAt,
            session.SelectedProgramId,
            session.SelectedProgramKind,
            session.ProgramSelectionState,
            session.IsAwaitingKeepAliveResponse,
            session.IsTighteningResultSubscribed,
            session.ReconnectAttemptCount,
            session.NextReconnectAt);
    }
}
