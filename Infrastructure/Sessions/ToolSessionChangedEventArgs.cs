namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed class ToolSessionChangedEventArgs(string propertyName) : EventArgs
    {
        public string PropertyName { get; } = propertyName;
    }
}
