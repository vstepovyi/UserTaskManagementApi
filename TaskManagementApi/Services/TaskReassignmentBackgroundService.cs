namespace UserTaskManagementApi.Services;

public class TaskReassignmentBackgroundService(IServiceProvider services, ILogger<TaskReassignmentBackgroundService> logger) : BackgroundService
{
    private const int TASK_REASSIGNMENT_PERIOD_IN_MINUTES = 2;

    private readonly TimeSpan _taskReassinmentPeriod = TimeSpan.FromMinutes(TASK_REASSIGNMENT_PERIOD_IN_MINUTES);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation($"TaskReassignmentBackgroundService reassigns tasks every {TASK_REASSIGNMENT_PERIOD_IN_MINUTES} minutes.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ReassignTasks();
            }
            catch (Exception ex)
            {
                logger.LogError($"Task reassignment failed. \n{ex.Message}");
            }

            await Task.Delay(_taskReassinmentPeriod, stoppingToken);
        }
    }

    private async Task ReassignTasks()
    {
        using var scope = services.CreateScope();

        var taskService = scope.ServiceProvider.GetRequiredService<TaskService>();

        logger.LogInformation($"Reassigning Tasks");

        await taskService.ReassignAllTasksAsync();
    }
}
