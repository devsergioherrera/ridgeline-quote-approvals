namespace Ridgeline.Application.Ports;

/// <summary>Wakes the worker early. Losing a signal is harmless, because the work is found by status.</summary>
public interface ICheckSignal
{
    void Notify();
}
