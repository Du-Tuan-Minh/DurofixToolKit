using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Infrastructure.Protocol.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Messages;
using DurofixToolKit.Infrastructure.Strategies.Abstractions;

namespace DurofixToolKit.Infrastructure.Strategies.Implementations
{
    public sealed class ParameterSetSelectionStrategy : IProgramSelectionStrategy
    {
        public ProgramKind ProgramKind => ProgramKind.ParameterSet;

        public int Revision => 1;

        public void Validate(string programId)
        {
            if (programId is null ||
                programId.Length != 3 ||
                programId.Any(character => character is < '0' or > '9'))
            {
                throw new ProgramSelectionValidationException(
                    ProgramKind.ParameterSet,
                    programId,
                    "revision 1 requires exactly 3 ASCII digits");
            }
        }

        public IOpenProtocolMessage CreateSelectionMessage(string programId)
        {
            Validate(programId);
            return new SelectParameterSetMessage(programId);
        }
    }
}
