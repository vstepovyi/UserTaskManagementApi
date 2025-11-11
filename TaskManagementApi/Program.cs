using UserTaskManagementApi.Models;
using UserTaskManagementApi.Services;

namespace UserTaskManagementApi;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddSingleton<InMemoryStorage>();
        builder.Services.AddTransient<TaskService>();
        builder.Services.AddTransient<UserService>();

        builder.Services.AddHostedService<TaskReassignmentBackgroundService>();

        builder.Services.AddControllers();
        builder.Services.AddOpenApi();

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();

        app.MapControllers();

        app.Run();
    }
}
