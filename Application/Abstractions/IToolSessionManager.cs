using DurofixToolKit.Domain.ValueObjects;

namespace DurofixToolKit.Application.Abstractions
{
    public interface IToolSessionManager : IAsyncDisposable
    {
        IReadOnlyCollection<IToolSession> Sessions { get; }

        IToolSession GetOrCreate(ToolEndpoint endpoint);

        bool TryGet(ToolEndpoint endpoint, out IToolSession? session);

        Task RemoveAsync(ToolEndpoint endpoint, CancellationToken cancellationToken);
    }
}
