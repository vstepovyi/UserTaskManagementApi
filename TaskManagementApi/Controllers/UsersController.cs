using Microsoft.AspNetCore.Mvc;
using UserTaskManagementApi.Requests;
using UserTaskManagementApi.Services;

namespace UserTaskManagementApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UsersController(UserService userService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        try
        {
            // Validate Name
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest("Name can't be null, empty, or consist of whitespaces.");
            }

            var user = await userService.CreateAsync(request.Name);

            return CreatedAtAction(nameof(Create), user);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await userService.GetAllAsync());
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        return Ok(await userService.GetByIdAsync(id));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request)
    {
        try
        {
            // Validate Name
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest("Name can't be null, empty, or consist of whitespaces.");
            }

            var task = await userService.UpdateAsync(
                id,
                request.Name.Trim()
            );

            if (task == null)
                return NotFound($"User with Id: {id} not found.");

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
        var isDeleted = await userService.DeleteAsync(id);

        if (!isDeleted)
            return NotFound($"User with Id: {id} not found.");

        return NoContent();
    }
}
