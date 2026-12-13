namespace Assignments.Core.Interfaces;

public interface IArchiveService
{
    Task<int> ArchiveEligibleAsync(CancellationToken cancellationToken = default);
}
