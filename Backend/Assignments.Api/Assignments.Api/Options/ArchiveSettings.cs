namespace Assignments.Api.Options;

public sealed class ArchiveSettings
{
    public const string SectionName = "ArchiveSettings";

    public bool Enabled { get; set; } = true;

    public int CheckIntervalMinutes { get; set; } = 60;
}
