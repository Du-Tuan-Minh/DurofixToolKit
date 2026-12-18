using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Protocol.Core;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed class ProgramSelectionException : Exception
    {
        public ProgramSelectionException(
            ToolEndpoint endpoint,
            ProgramKind programKind,
            string programId,
            int commandMid,
            int errorCode)
            : base(CreateMessage(endpoint, programKind, programId, commandMid, errorCode))
        {
            Endpoint = endpoint;
            ProgramKind = programKind;
            ProgramId = programId;
            CommandMid = commandMid;
            ErrorCode = errorCode;
        }

        public ToolEndpoint Endpoint { get; }

        public ProgramKind ProgramKind { get; }

        public string ProgramId { get; }

        public int CommandMid { get; }

        public int ErrorCode { get; }

        private static string CreateMessage(
            ToolEndpoint endpoint,
            ProgramKind programKind,
            string programId,
            int commandMid,
            int errorCode)
        {
            var detail = (programKind, errorCode) switch
            {
                (ProgramKind.ParameterSet, 2) => "Parameter Set ID does not exist",
                (ProgramKind.ParameterSet, 3) => "Parameter Set cannot be selected",
                (ProgramKind.Job, 17) => "Job ID does not exist",
                (ProgramKind.Job, 20) => "Job cannot be selected",
                (_, 1) => "Invalid data",
                (_, 97) => "MID revision is not supported",
                (_, 99) => "MID is not supported by the controller",
                _ => OpenProtocolErrorCodes.GetDescription(errorCode)
            };

            return $"{endpoint} | {programKind} | Program ID {programId} | " +
                   $"MID {commandMid:0000} | Error {errorCode:00}: {detail}";
        }
    }
}
