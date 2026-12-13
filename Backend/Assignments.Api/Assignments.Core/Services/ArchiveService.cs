using Assignments.Core.Interfaces;

namespace Assignments.Core.Services;

public sealed class ArchiveService(
    IAssignmentRepository assignmentRepository,
    TimeProvider timeProvider) : IArchiveService
{
    public Task<int> ArchiveEligibleAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        return assignmentRepository.ArchiveEligibleAsync(utcNow, cancellationToken);
    }
}
