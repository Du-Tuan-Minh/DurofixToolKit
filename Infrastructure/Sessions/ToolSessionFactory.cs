using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Abstractions;
using DurofixToolKit.Infrastructure.Diagnostics;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed class ToolSessionFactory : IToolSessionFactory
    {
        private readonly ISettingsService _settingsService;
        private readonly TimeProvider _timeProvider;
        private readonly IDiagnosticLogService _diagnosticLog;

        public ToolSessionFactory(
            ISettingsService settingsService,
            TimeProvider? timeProvider = null,
            IDiagnosticLogService? diagnosticLog = null)
        {
            _settingsService = settingsService;
            _timeProvider = timeProvider ?? TimeProvider.System;
            _diagnosticLog = diagnosticLog ?? NullDiagnosticLogService.Instance;
        }

        public IToolSession Create(ToolEndpoint endpoint) =>
            new ToolSession(endpoint, _settingsService, _timeProvider, _diagnosticLog);
    }
}
