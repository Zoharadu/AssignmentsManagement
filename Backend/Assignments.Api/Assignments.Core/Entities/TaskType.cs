namespace Assignments.Core.Entities;

public sealed class TaskType
{
    public const int MaxNameLength = 100;

    private TaskType()
    {
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public ICollection<Assignment> Assignments { get; private set; } = new List<Assignment>();
}
