using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Infrastructure.Protocol.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Core;
using DurofixToolKit.Infrastructure.Protocol.Messages;
using DurofixToolKit.Infrastructure.Strategies.Abstractions;

namespace DurofixToolKit.Infrastructure.Strategies.Implementations
{
    public sealed class JobSelectionStrategy : IProgramSelectionStrategy
    {
        public JobSelectionStrategy(int revision)
        {
            if (revision is not (1 or 2))
            {
                throw new UnsupportedOpenProtocolRevisionException(38, revision);
            }

            Revision = revision;
        }

        public ProgramKind ProgramKind => ProgramKind.Job;

        public int Revision { get; }

        public void Validate(string programId)
        {
            var requiredLength = Revision == 1 ? 2 : 4;
            ValidateDigits(programId, requiredLength);
        }

        public IOpenProtocolMessage CreateSelectionMessage(string programId)
        {
            Validate(programId);
            return new SelectJobMessage(programId, Revision);
        }

        private static void ValidateDigits(string programId, int requiredLength)
        {
            if (programId is null ||
                programId.Length != requiredLength ||
                programId.Any(character => character is < '0' or > '9'))
            {
                throw new ProgramSelectionValidationException(
                    ProgramKind.Job,
                    programId,
                    $"revision requires exactly {requiredLength} ASCII digits");
            }
        }
    }
}
