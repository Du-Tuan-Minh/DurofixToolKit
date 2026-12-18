using DurofixToolKit.Domain.ValueObjects;

namespace DurofixToolKit.Infrastructure.Strategies.Abstractions
{
    public interface IProgramSelectionStrategyFactory
    {
        IProgramSelectionStrategy Create(ControllerProfile profile);
    }
}
