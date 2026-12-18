using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Protocol.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Messages;
using DurofixToolKit.Infrastructure.Strategies.Abstractions;

namespace DurofixToolKit.Infrastructure.Strategies.Implements
{
    public static class JobDeselectionStrategies
    {
        public static IJobDeselectionStrategy Create(ControllerProfile profile) =>
            profile.JobDeselectionStrategy switch
            {
                JobDeselectionStrategyKind.VerifiedAbortJob =>
                new AbortJobDeselectionStrategy(profile.CommandAcceptanceVerifiesDeselection),
                JobDeselectionStrategyKind.VerifiedJobOff =>
                new JobOffDeselectionStrategy(profile.CommandAcceptanceVerifiesDeselection),
                _ => new UnverifiedJobDeselectionStrategy()
            };
    }

    public class UnsupportedJobDeselectionStrategy : IJobDeselectionStrategy
    {
        public string Name => "Unverified - no command";
        public bool IsVerified => false;
        public bool CommandAcceptanceVerifiesDeselection => false;
        public IReadOnlyList<IOpenProtocolMessage> CreateMessages() => [];
    }

    internal sealed class UnverifiedJobDeselectionStrategy : UnsupportedJobDeselectionStrategy;

    internal sealed class AbortJobDeselectionStrategy(bool commandAcceptanceVerifiesDeselection)
        : IJobDeselectionStrategy
    {
        public string Name => "Verified Abort Job (MID 0127)";
        public bool IsVerified => true;
        public bool CommandAcceptanceVerifiesDeselection { get; } = commandAcceptanceVerifiesDeselection;
        public IReadOnlyList<IOpenProtocolMessage> CreateMessages() => [new AbortJobMessage()];
    }

    internal sealed class JobOffDeselectionStrategy(bool commandAcceptanceVerifiesDeselection)
        : IJobDeselectionStrategy
    {
        public string Name => "Verified Job off (MID 0130)";
        public bool IsVerified => true;
        public bool CommandAcceptanceVerifiesDeselection { get; } = commandAcceptanceVerifiesDeselection;
        public IReadOnlyList<IOpenProtocolMessage> CreateMessages() => [new JobOffMessage(SetJobOff: true)];
    }
}
