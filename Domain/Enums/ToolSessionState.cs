using System;
using System.Collections.Generic;
namespace DurofixToolKit.Domain.Enums
{
    public enum ToolSessionState
    {
        Disconnected,
        Connecting,
        StartingCommunication,
        Subscribing,
        Ready,
        Reconnecting,
        Closing,
        Faulted
    }
}
