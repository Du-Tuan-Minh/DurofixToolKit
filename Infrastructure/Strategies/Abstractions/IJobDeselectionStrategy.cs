using DurofixToolKit.Infrastructure.Protocol.Abstractions;

namespace DurofixToolKit.Infrastructure.Strategies.Abstractions
{
    public interface IJobDeselectionStrategy
    {
        bool IsVerified { get; }

        bool CommandAcceptanceVerifiesDeselection { get; }

        IReadOnlyList<IOpenProtocolMessage> CreateMessages();
    }
}
