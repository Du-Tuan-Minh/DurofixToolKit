using DurofixToolKit.Domain.Enums;

namespace DurofixToolKit.Domain.ValueObjects
{
    public sealed record ControllerProfile(
     string Name,
     ProgramKind ProgramKind,
     int JobSelectionRevision = 1,
     JobDeselectionStrategyKind JobDeselectionStrategy = JobDeselectionStrategyKind.Unverified,
     bool DeselectionRequiresTighteningSubscription = false,
     bool CommandAcceptanceVerifiesDeselection = false)
    {
        public static ControllerProfile Default { get; } = new(
            "Default Parameter Set profile",
            ProgramKind.ParameterSet,
            JobSelectionRevision: 1);
    }
}
