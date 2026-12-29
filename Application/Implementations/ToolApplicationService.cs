using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Application.Dtos;
using DurofixToolKit.Application.Mappings;
using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Abstractions;
using DurofixToolKit.Infrastructure.Strategies.Abstractions;

namespace DurofixToolKit.Application.Implementations
{
    public sealed class ToolApplicationService : IToolApplicationService
    {
        private readonly IToolSessionOperations _sessions;
        private readonly ISettingsService _settings;
        private readonly IControllerCatalog _controllerLog;
        private readonly IProgramSelectionStrategyFactory _selectionStrategies;
        private readonly IDiagnosticLogService _diagnosticLog;

        public ToolApplicationService(
            IToolSessionOperations sessions,
            ISettingsService settings,
            IControllerCatalog controllerLog,
            IProgramSelectionStrategyFactory selectionStrategies,
            IDiagnosticLogService diagnosticLog)
        {
            _sessions = sessions;
            _settings = settings;
            _controllerLog = controllerLog;
            _selectionStrategies = selectionStrategies;
            _diagnosticLog = diagnosticLog;
        }

        public SettingsDto GetSettings() =>
            ApiMapper.ToDto(_settings.Current, _diagnosticLog.LogFilePath);

        public SettingsDto UpdateSettings(UpdateSettingsRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.BusinessTimeoutMinutes <= 0 || request.KeepAliveSeconds <= 0)
                throw new InvalidOperationException("Timeout values must be positive numbers.");

            if (request.JobRevision is not (1 or 2))
                throw new InvalidOperationException("MID 0038 revision must be 1 or 2.");

            if (request.TighteningResultRevision is not (1 or 999))
                throw new InvalidOperationException("This build supports MID 0061 revision 1 or 999.");

            if (request.MaximumReconnectAttempts < 0)
                throw new InvalidOperationException("Maximum reconnect attempts must be zero or a positive integer.");

            if (request.MaximumReconnectDelaySeconds <= 0)
                throw new InvalidOperationException("Maximum reconnect delay must be a positive number.");

            if (!Enum.IsDefined(request.ProgramKind))
                throw new InvalidOperationException("ProgramKind không hợp lệ.");

            if (!Enum.IsDefined(request.JobDeselectionStrategy))
                throw new InvalidOperationException("JobDeselectionStrategy không hợp lệ.");

            var current = _settings.Current;
            _settings.Update(current with
            {
                BusinessInactivityTimeout = TimeSpan.FromMinutes(request.BusinessTimeoutMinutes),
                KeepAliveInactivityInterval = TimeSpan.FromSeconds(request.KeepAliveSeconds),
                TighteningResultRevision = request.TighteningResultRevision,
                EnableAutomaticReconnect = request.EnableAutomaticReconnect,
                MaximumReconnectAttempts = request.MaximumReconnectAttempts,
                MaximumReconnectDelay = TimeSpan.FromSeconds(request.MaximumReconnectDelaySeconds),
                RestoreSelectedProgramAfterReconnect = request.RestoreSelectedProgramAfterReconnect,
                ControllerProfile = new ControllerProfile(
                    $"{request.ProgramKind} profile",
                    request.ProgramKind,
                    request.JobRevision,
                    request.JobDeselectionStrategy,
                    DeselectionRequiresTighteningSubscription: false,
                    CommandAcceptanceVerifiesDeselection: false)
            });

            return GetSettings();
        }

        public async Task<ToolSessionSnapshot> ConnectAsync(
            ToolEndpoint endpoint,
            bool saveAsDefault,
            CancellationToken ct)
        {
            _controllerLog.Remember(endpoint);
            await _sessions.StartAsync(
                endpoint,
                subscribeToResults: true,
                resetBusinessTimeout: true,
                ct);

            var snapshot = (await _sessions.GetSessionsAsync(ct))
                .SingleOrDefault(session => session.Endpoint == endpoint)
                ?? throw new InvalidOperationException(
                    $"Không tìm thấy session cho endpoint {endpoint} sau khi kết nối.");

            if (saveAsDefault)
                SaveDefaultEndpoint(endpoint);
            return snapshot;
        }

        public async Task SelectProgramAsync(
            ToolEndpoint endpoint,
            string programId,
            ProgramKind kind,
            bool saveAsDefault,
            CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(programId);

            var profile = _settings.Current.ControllerProfile with
            {
                ProgramKind = kind
            };
            var strategy = _selectionStrategies.Create(profile);
            var normalizedProgramId = programId.Trim();
            strategy.Validate(normalizedProgramId);

            _controllerLog.Remember(endpoint);
            await _sessions.StartAsync(
                endpoint,
                subscribeToResults: true,
                resetBusinessTimeout: true,
                ct);

            await _sessions.SelectProgramAsync(
                endpoint,
                normalizedProgramId,
                strategy,
                ct);

            if (saveAsDefault)
                SaveDefaultEndpoint(endpoint);
        }

        public Task<JobDeselectionResult> DisableJobAsync(
            ToolEndpoint endpoint,
            CancellationToken ct)
        {
            var profile = _settings.Current.ControllerProfile;
            return _sessions.DisableJobAsync(endpoint, profile, ct);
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
    }
}
