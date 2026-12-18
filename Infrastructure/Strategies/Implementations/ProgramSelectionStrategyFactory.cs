using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Strategies.Abstractions;

namespace DurofixToolKit.Infrastructure.Strategies.Implementations
{
    public sealed class ProgramSelectionStrategyFactory : IProgramSelectionStrategyFactory
    {
        public IProgramSelectionStrategy Create(ControllerProfile profile)
        {
            ArgumentNullException.ThrowIfNull(profile);

            return profile.ProgramKind switch
            {
                ProgramKind.Job => new JobSelectionStrategy(profile.JobSelectionRevision),
                ProgramKind.ParameterSet => new ParameterSetSelectionStrategy(),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(profile),
                    profile.ProgramKind,
                    "Unsupported program kind.")
            };
        }
    }
}
