using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Abstractions;
using System.Collections.Concurrent;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed class ToolSessionManager(IToolSessionFactory sessionFactory) : IToolSessionManager
    {
        private readonly ConcurrentDictionary<ToolEndpoint, IToolSession> _sessions = new();

        public IReadOnlyCollection<IToolSession> Sessions => _sessions.Values.ToArray();

        public IToolSession GetOrCreate(ToolEndpoint endpoint) =>
            _sessions.GetOrAdd(endpoint, sessionFactory.Create);

        public bool TryGet(ToolEndpoint endpoint, out IToolSession? session) =>
            _sessions.TryGetValue(endpoint, out session);

        public async Task RemoveAsync(ToolEndpoint endpoint, CancellationToken cancellationToken)
        {
            if (!_sessions.TryRemove(endpoint, out var session))
            {
                return;
            }

            try
            {
                await session.StopAsync(cancellationToken);
            }
            finally
            {
                await session.DisposeAsync();
            }
        }

        public async ValueTask DisposeAsync()
        {
            var sessions = _sessions.ToArray();
            _sessions.Clear();

            await Task.WhenAll(sessions.Select(entry => entry.Value.DisposeAsync().AsTask()))
                .ConfigureAwait(false);
        }
    }
}
