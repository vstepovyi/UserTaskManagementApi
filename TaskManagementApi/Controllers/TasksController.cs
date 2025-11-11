using Microsoft.AspNetCore.Mvc;
using UserTaskManagementApi.Requests;
using UserTaskManagementApi.Services;

namespace UserTaskManagementApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class TasksController(TaskService taskService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTaskRequest request)
    {
        try
        {
            // Validate Title
            if (string.IsNullOrWhiteSpace(request.Title))
            {
                return BadRequest("Title can't be null, empty, or consist of whitespaces.");
            }

            var task = await taskService.CreateAsync(request.Title);

            return CreatedAtAction(nameof(Create), task);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await taskService.GetAllAsync());
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        return Ok(await taskService.GetByIdAsync(id));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserTaskRequest request)
    {
        try
        {
            // Validate Title
            if (string.IsNullOrWhiteSpace(request.Title))
            {
                return BadRequest("Title can't be null, empty, or consist of whitespaces.");
            }

            var task = await taskService.UpdateAsync(
                id,
                request.Title.Trim()
            );

            if (task == null)
                return NotFound($"Task with Id: {id} not found.");

            return Ok(task);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var isDeleted = await taskService.DeleteAsync(id);

        if (!isDeleted)
            return NotFound($"Task with Id: {id} not found.");

        return NoContent();
    }
}
