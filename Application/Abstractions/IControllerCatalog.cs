using DurofixToolKit.Domain.ValueObjects;

namespace DurofixToolKit.Application.Abstractions
{
    public interface IControllerCatalog
    {
        void Remember(ToolEndpoint endpoint);

        IReadOnlyList<ToolEndpoint> Load();
    }
}
