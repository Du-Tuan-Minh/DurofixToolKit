using DurofixToolKit.Domain.Enums;

namespace DurofixToolKit.Infrastructure.Strategies.Implementations
{
    public sealed class ProgramSelectionValidationException : ArgumentException
    {
        public ProgramSelectionValidationException(
            ProgramKind programKind,
            string? programId,
            string reason)
            : base($"{programKind} Program ID '{programId}' is invalid: {reason}", nameof(programId))
        {
            ProgramKind = programKind;
            ProgramId = programId;
        }

        public ProgramKind ProgramKind { get; }

        public string? ProgramId { get; }
    }
}
