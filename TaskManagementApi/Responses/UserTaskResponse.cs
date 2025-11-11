using UserTaskManagementApi.Models;

namespace UserTaskManagementApi.Responses;

public record UserTaskResponse(
    Guid Id,
    string Title,
    UserTaskState State,
    Guid? AssigneeId,
    Guid? PreviousAssigneeId,
    List<Guid> AssigneeIdHistory,
    DateTime CreatedAt
);
