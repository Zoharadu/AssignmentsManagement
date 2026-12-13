using Assignments.Core.DTOs;
using Assignments.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Assignments.Api.Controllers;

[ApiController]
[Route("api/task-types")]
public sealed class TaskTypesController(ITaskTypeService taskTypeService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TaskTypeResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<TaskTypeResponseDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var taskTypes = await taskTypeService.GetAllAsync(cancellationToken);
        return Ok(taskTypes);
    }
}
