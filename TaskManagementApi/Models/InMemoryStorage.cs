using System.Collections.Concurrent;

namespace UserTaskManagementApi.Models;

public class InMemoryStorage
{
    public readonly ConcurrentDictionary<Guid, User> Users = new();
    public readonly ConcurrentDictionary<Guid, UserTask> Tasks = new();
    public readonly ConcurrentDictionary<Guid, SemaphoreSlim> TaskSemaphores = new();
}
