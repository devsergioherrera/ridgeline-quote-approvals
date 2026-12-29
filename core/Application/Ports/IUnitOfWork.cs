namespace Ridgeline.Application.Ports;

public interface IUnitOfWork
{
    /// <summary>Saves everything pending in one transaction. Throws StateConflictException when someone else saved first.</summary>
    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>Forgets unsaved changes, so one failed quote cannot affect the next one.</summary>
    void Discard();
}
