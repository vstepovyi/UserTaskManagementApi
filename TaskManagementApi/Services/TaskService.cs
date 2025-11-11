using UserTaskManagementApi.Models;

namespace UserTaskManagementApi.Services;

public class TaskService(InMemoryStorage storage, ILogger<TaskService> logger)
{
    private const int MAX_TASKS_PER_USER = 3;

    /// <exception cref="InvalidOperationException">Thrown when a task with the same title already exists</exception>
    public async Task<UserTask?> CreateAsync(string title)
    {
        var existingTask = await GetByTitleAsync(title);

        if (existingTask is not null)
        {
            throw new InvalidOperationException($"Task with title: \"{title}\" already exists");
        }

        var task = new UserTask
        {
            Title = title
        };

        var assigneeId = await GetNextAssigneeIdAsync(task);

        if (assigneeId is not null)
        {
            task.AssigneeId = assigneeId;
            task.State = UserTaskState.InProgress;
        }

        storage.Tasks.TryAdd(task.Id, task);
        return await Task.FromResult(task);
    }

    public async Task<ICollection<UserTask>> GetAllAsync()
    {
        return await Task.FromResult(storage.Tasks.Values);
    }

    public async Task<UserTask?> GetByIdAsync(Guid id)
    {
        storage.Tasks.TryGetValue(id, out var task);

        return await Task.FromResult(task);
    }

    /// <exception cref="InvalidOperationException">Thrown when a task with the same title already exists</exception>
    public async Task<UserTask?> UpdateAsync(Guid id, string title)
    {
        if (!storage.Tasks.TryGetValue(id, out var task))
        {
            return null;
        }

        var taskSemaphore = GetOrAddTaskSemaphore(task.Id);

        await taskSemaphore.WaitAsync();

        try
        {
            if (task.Title.Equals(title, StringComparison.OrdinalIgnoreCase))
            {
                return task;
            }

            if (storage.Tasks.Values.Any(t => t.Title.Equals(title, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"Task with title: \"{title}\" already exists.");
            }

            task.Title = title;

            return await Task.FromResult(task);
        }
        finally
        {
            taskSemaphore.Release();
        }
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var isDeleted = storage.Tasks.TryRemove(id, out _);

        if (isDeleted)
        {
            RemoveTaskSemaphore(id);
        }

        return await Task.FromResult(isDeleted);
    }

    public async Task ReassignAllTasksAsync()
    {
        var tasks = (await GetAllAsync())
            .Where(t => t.State != UserTaskState.Completed)
            .OrderBy(t => t.CreatedAt);

        // Complete tasks from previous iteration, so on reassignment when max task limit is checked
        // all users have only tasks assigned during current reassignment iteration
        foreach (var task in tasks)
        {
            var taskSemaphore = GetOrAddTaskSemaphore(task.Id);

            await taskSemaphore.WaitAsync();

            try
            {
                if (task.AssigneeId is not null)
                {
                    task.AssigneeIdHistory.Add(task.AssigneeId.Value);
                }

                task.AssigneeId = null;

                if (await WasTaskAssignedToEveryUser(task))
                {
                    task.State = UserTaskState.Completed;
                }
            }
            finally
            {
                taskSemaphore.Release();
            }
        }

        var tasksForReassignment = (await GetAllAsync())
            .Where(t => t.State != UserTaskState.Completed)
            .OrderBy(t => t.CreatedAt);

        foreach (var task in tasksForReassignment)
        {
            logger.LogInformation($"Reassigning task with title: \"{task.Title}\"");

            var taskSemaphore = GetOrAddTaskSemaphore(task.Id);

            await taskSemaphore.WaitAsync();

            try
            {
                await AssignToNextAssigneeAsync(task);
            }
            finally
            {
                taskSemaphore.Release();
            }
        }
    }

    public async Task ReassignUserTasksAsync(Guid userId)
    {
        var tasks = (await GetAllAsync())
            .Where(t => t.AssigneeId == userId)
            .OrderBy(t => t.CreatedAt);

        foreach (var task in tasks)
        {
            task.AssigneeIdHistory.Add(task.AssigneeId!.Value);
            await AssignToNextAssigneeAsync(task);
        }
    }

    private async Task AssignToNextAssigneeAsync(UserTask task)
    {
        var nextAssigneeId = await GetNextAssigneeIdAsync(task);

        if (nextAssigneeId is not null)
        {
            storage.Users.TryGetValue(nextAssigneeId.Value, out var user);
            logger.LogInformation($"Next assignee for task with title: \"{task.Title}\" is user with name: \"{user!.Name}\"");
        }
        else
        {
            logger.LogInformation($"Next assignee for task with title: \"{task.Title}\" was not found");
        }

        task.AssigneeId = nextAssigneeId;
        task.State = nextAssigneeId is null ? UserTaskState.Waiting : UserTaskState.InProgress;
    }

    private SemaphoreSlim GetOrAddTaskSemaphore(Guid taskId)
    {
        return storage.TaskSemaphores.GetOrAdd(taskId, _ => new SemaphoreSlim(1, 1));
    }

    private void RemoveTaskSemaphore(Guid taskId)
    {
        if (storage.TaskSemaphores.TryRemove(taskId, out var semaphore))
        {
            semaphore.Dispose();
        }
    }

    private async Task<bool> WasTaskAssignedToEveryUser(UserTask task)
    {
        var taskAssigneeIds = task.AssigneeIdHistory.Distinct();

        var userIds = storage.Users.Values.Select(u => u.Id);

        return await Task.FromResult(userIds.All(u => taskAssigneeIds.Contains(u)));
    }

    private async Task<Guid?> GetNextAssigneeIdAsync(UserTask task)
    {
        Guid? currentAssigneeId = task.AssigneeIdHistory.LastOrDefault();
        Guid? previousAssigneeId = task.AssigneeIdHistory.Count > 1 ? task.AssigneeIdHistory[^2] : null;

        // Filter out current and previous assignees
        var users = storage.Users.Values
            .Where(u => u.Id != currentAssigneeId
                     && u.Id != previousAssigneeId);

        // Find users that don't exceed max task per user limit
        var userIdsElegibleForAssignment = new List<Guid>();

        foreach (var user in users)
        {
            if (await CanUserTakeTask(user.Id))
            {
                userIdsElegibleForAssignment.Add(user.Id);
            }
        }

        if (userIdsElegibleForAssignment.Count == 0)
        {
            return null;
        }

        // Try to find next assignee from users that have never worked on this task, so it becomes "Completed" faster
        var neverAssignedUserIds = userIdsElegibleForAssignment.Where(u => !task.AssigneeIdHistory.Distinct().Contains(u)).ToList();

        var random = new Random();

        if (neverAssignedUserIds.Count != 0)
        {
            return neverAssignedUserIds[random.Next(neverAssignedUserIds.Count)];
        }

        return userIdsElegibleForAssignment[random.Next(userIdsElegibleForAssignment.Count)];
    }

    /// <summary>
    /// Determines whether the specified user is eligible to take on additional tasks.
    /// </summary>
    /// <remarks>A user is considered eligible to take on additional tasks if the total number of tasks 
    /// currently assigned to them is less than the maximum allowed tasks per user name defined by <see cref="MAX_TASKS_PER_USER"/> const.</remarks>
    /// <param name="userId">The unique identifier of the user to evaluate.</param>
    /// <returns><see langword="true"/> if the user
    /// can take on more tasks; otherwise, <see langword="false"/>.</returns>
    private async Task<bool> CanUserTakeTask(Guid userId)
    {
        var userTasks = await GetUserTasksByUserIdAsync(userId);

        return userTasks.Count() < MAX_TASKS_PER_USER;
    }

    private async Task<IEnumerable<UserTask>> GetUserTasksByUserIdAsync(Guid userId)
    {
        return (await GetAllAsync()).Where(t => t.AssigneeId == userId);
    }

    private async Task<UserTask?> GetByTitleAsync(string title)
    {
        var task = storage.Tasks.Values.FirstOrDefault(t => t.Title.Equals(title, StringComparison.OrdinalIgnoreCase));

        return await Task.FromResult(task);
    }
}
