using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Infrastructure.Protocol.Abstractions;

namespace DurofixToolKit.Infrastructure.Strategies.Abstractions
{
    public interface IProgramSelectionStrategy
    {
        ProgramKind ProgramKind { get; }

        int Revision { get; }

        void Validate(string programId);

        IOpenProtocolMessage CreateSelectionMessage(string programId);
    }
}
