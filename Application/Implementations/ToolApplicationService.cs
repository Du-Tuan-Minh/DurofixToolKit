using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;

namespace DurofixToolKit.Application.Implementations
{
    public sealed class ToolApplicationService : IToolApplicationService
    {
        private readonly IToolSessionOperations _sessions;
        private readonly ISettingsService _settings;

        public ToolApplicationService(
            IToolSessionOperations sessions,
            ISettingsService settings)
        {
            _sessions = sessions;
            _settings = settings;
        }

        public Task<IReadOnlyList<ToolSessionSnapshot>> GetSessionsAsync(
            CancellationToken ct) =>
            _sessions.GetSessionsAsync(ct);

        public Task<IReadOnlyList<TighteningResult>> GetResultsAsync(
            ToolEndpoint? endpoint,
            CancellationToken ct) =>
            _sessions.GetResultsAsync(endpoint, ct);


        public Task DisconnectAsync(ToolEndpoint endpoint, CancellationToken ct) =>
            _sessions.RemoveAsync(endpoint, ct);

        public async Task SelectProgramAsync(
            ToolEndpoint endpoint,
            string programId,
            ProgramKind kind,
            CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(programId);

            var profile = _settings.Current.ControllerProfile with
            {
                ProgramKind = kind
            };

            // Giữ thứ tự cũ: kết nối/subscribe trước, sau đó chọn chương trình.
            await _sessions.StartAsync(
                endpoint,
                subscribeToResults: true,
                resetBusinessTimeout: true,
                ct);

            await _sessions.SelectProgramAsync(
                endpoint,
                programId.Trim(),
                profile,
                ct);

            SaveDefaultEndpoint(endpoint);
        }

        public Task<JobDeselectionResult> DisableJobAsync(
            ToolEndpoint endpoint,
            CancellationToken ct)
        {
            var profile = _settings.Current.ControllerProfile;

            // Hành vi Unsupported mặc định do profile/Infrastructure quyết định.
            return _sessions.DisableJobAsync(endpoint, profile, ct);
        }

        public async Task SetToolEnabledAsync(
            ToolEndpoint endpoint,
            bool enabled,
            CancellationToken ct)
        {
            await _sessions.StartAsync(
                endpoint,
                subscribeToResults: false,
                resetBusinessTimeout: false,
                ct);

            await _sessions.SetToolEnabledAsync(endpoint, enabled, ct);
        }

        public async Task SetResultSubscriptionAsync(
            ToolEndpoint endpoint,
            bool subscribe,
            int revision,
            CancellationToken ct)
        {
            if (revision is not (1 or 999))
                throw new ArgumentOutOfRangeException(nameof(revision));

            await _sessions.StartAsync(
                endpoint,
                subscribeToResults: false,
                resetBusinessTimeout: false,
                ct);

            await _sessions.SetResultSubscriptionAsync(
                endpoint,
                subscribe,
                revision,
                ct);
        }

        private void SaveDefaultEndpoint(ToolEndpoint endpoint)
        {
            var current = _settings.Current;
            if (current.DefaultHost == endpoint.Host &&
                current.DefaultPort == endpoint.Port)
            {
                return;
            }

            _settings.Update(current with
            {
                DefaultHost = endpoint.Host,
                DefaultPort = endpoint.Port
            });
        }

        public async Task<ToolSessionSnapshot> ConnectAsync(
            ToolEndpoint endpoint,
            CancellationToken ct)
        {
            await _sessions.StartAsync(
                endpoint,
                subscribeToResults: true,
                resetBusinessTimeout: true,
                ct);

            var snapshot = (await _sessions.GetSessionsAsync(ct))
                .SingleOrDefault(session => session.Endpoint == endpoint)
                ?? throw new InvalidOperationException(
                    $"Không tìm thấy session cho endpoint {endpoint} sau khi kết nối.");

            SaveDefaultEndpoint(endpoint);
            return snapshot;
        }

        public async Task SelectProgramAsync(
       ToolEndpoint endpoint,
       string programId,
       ProgramKind kind,
       int jobRevision,
       CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(programId);

            if (jobRevision is not (1 or 2))
                throw new ArgumentOutOfRangeException(nameof(jobRevision));

            var profile = _settings.Current.ControllerProfile with
            {
                ProgramKind = kind,
                JobSelectionRevision = jobRevision
            };

            await _sessions.StartAsync(
                endpoint,
                subscribeToResults: true,
                resetBusinessTimeout: true,
                ct);

            await _sessions.SelectProgramAsync(
                endpoint,
                programId.Trim(),
                profile,
                ct);

            SaveDefaultEndpoint(endpoint);
        }
    }
}
