namespace DurofixToolKit.Domain.Enums
{
    public sealed record JobDeselectionResult(
     JobDeselectionOutcome Outcome,
     string Message,
     int? CommandMid = null,
     int? ErrorCode = null);
}
