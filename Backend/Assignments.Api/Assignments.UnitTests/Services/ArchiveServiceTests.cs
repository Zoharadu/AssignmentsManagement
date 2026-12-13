using Assignments.Core.Interfaces;
using Assignments.Core.Services;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Xunit;

namespace Assignments.UnitTests.Services;

public sealed class ArchiveServiceTests
{
    [Fact]
    public async Task ArchiveEligibleAsync_FixedUtcTime_DelegatesReturnsCountAndDoesNotSave()
    {
        var utcNow = new DateTimeOffset(2026, 3, 1, 9, 15, 0, TimeSpan.Zero);
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);

        assignmentRepository
            .Setup(repository => repository.ArchiveEligibleAsync(
                utcNow.UtcDateTime,
                cancellationToken))
            .ReturnsAsync(4);

        var service = new ArchiveService(
            assignmentRepository.Object,
            new FakeTimeProvider(utcNow));

        var result = await service.ArchiveEligibleAsync(cancellationToken);

        Assert.Equal(4, result);
        assignmentRepository.Verify(
            repository => repository.ArchiveEligibleAsync(
                utcNow.UtcDateTime,
                cancellationToken),
            Times.Once);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
