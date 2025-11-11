namespace UserTaskManagementApi.Models;

public class UserTask
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;

    public UserTaskState State { get; set; } = UserTaskState.Waiting;

    public Guid? AssigneeId { get; set; }

    public List<Guid> AssigneeIdHistory { get; set; } = [];

    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}
