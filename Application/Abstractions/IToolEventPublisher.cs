using DurofixToolKit.Domain.Entities;

namespace DurofixToolKit.Application.Abstractions
{
    public interface IToolEventPublisher
    {
        Task SessionChangedAsync(ToolSessionSnapshot snapshot);

        Task TighteningResultReceivedAsync(TighteningResult result);
    }
}
