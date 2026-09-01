namespace Desk.Core.Actions
{
    public interface IActionBusyGate
    {
        bool IsBusy { get; }
    }
}
