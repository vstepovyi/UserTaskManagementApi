using UserTaskManagementApi.Models;

namespace UserTaskManagementApi.Services;

public class UserService(InMemoryStorage storage, TaskService taskService)
{
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<User?> CreateAsync(string name)
    {
        var existingUser = await GetByNameAsync(name);

        if (existingUser is not null)
        {
            throw new InvalidOperationException($"User with name: \"{name}\"  already exists");
        }

        var user = new User
        {
            Name = name
        };

        storage.Users.TryAdd(user.Id, user);

        return await Task.FromResult(user);
    }

    public async Task<ICollection<User>> GetAllAsync()
    {
        return await Task.FromResult(storage.Users.Values);
    }

    public async Task<User?> GetByIdAsync(Guid id)
    {
        storage.Users.TryGetValue(id, out var user);

        return await Task.FromResult(user);
    }

    public async Task<User?> UpdateAsync(Guid id, string name)
    {
        if (!storage.Users.TryGetValue(id, out var user))
        {
            return null;
        }

        if (user.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        {
            return await Task.FromResult(user);
        }

        if (storage.Users.Values.Any(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"User with name: \"{name}\" already exists.");
        }

        user.Name = name;

        return await Task.FromResult(user);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        await taskService.ReassignUserTasksAsync(id);

        var isDeleted = storage.Tasks.TryRemove(id, out _);

        return await Task.FromResult(isDeleted);
    }

    private async Task<User?> GetByNameAsync(string name)
    {
        var user = storage.Users.Values.FirstOrDefault(u => u.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        return await Task.FromResult(user);
    }
}
