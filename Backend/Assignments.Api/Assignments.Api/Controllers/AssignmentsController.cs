using Assignments.Api.Configuration;
using Assignments.Core.DTOs;
using Assignments.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Assignments.Api.Controllers;

[ApiController]
[Route("api/assignments")]
public sealed class AssignmentsController(IAssignmentService assignmentService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AssignmentResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<AssignmentResponseDto>>> GetAll(
        [FromQuery] AssignmentFilterDto filter,
        CancellationToken cancellationToken)
    {
        var assignments = await assignmentService.GetAllAsync(filter, cancellationToken);
        return Ok(assignments);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AssignmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<AssignmentResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var assignment = await assignmentService.GetByIdAsync(id, cancellationToken);
        return Ok(assignment);
    }

    [HttpGet("completed")]
    [Authorize(Policy = PolicyNames.MoagEmail)]
    [ProducesResponseType(typeof(IReadOnlyList<AssignmentResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<AssignmentResponseDto>>> GetCompleted(
        [FromQuery] bool includeArchived = false,
        CancellationToken cancellationToken = default)
    {
        var assignments = await assignmentService.GetCompletedAsync(
            includeArchived,
            cancellationToken);

        return Ok(assignments);
    }

    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(AssignmentResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<AssignmentResponseDto>> Create(
        [FromBody] CreateAssignmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var assignment = await assignmentService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = assignment.Id },
            assignment);
    }

    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(AssignmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<AssignmentResponseDto>> Update(
        int id,
        [FromBody] UpdateAssignmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var assignment = await assignmentService.UpdateAsync(id, request, cancellationToken);
        return Ok(assignment);
    }

    [HttpPatch("{id:int}/status")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(AssignmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<AssignmentResponseDto>> UpdateStatus(
        int id,
        [FromBody] UpdateStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var assignment = await assignmentService.UpdateStatusAsync(
            id,
            request,
            cancellationToken);

        return Ok(assignment);
    }

    [HttpPatch("{id:int}/archive")]
    [ProducesResponseType(typeof(AssignmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<AssignmentResponseDto>> Archive(
        int id,
        CancellationToken cancellationToken)
    {
        var assignment = await assignmentService.ArchiveAsync(id, cancellationToken);
        return Ok(assignment);
    }

    [HttpPatch("{id:int}/restore")]
    [ProducesResponseType(typeof(AssignmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<AssignmentResponseDto>> Restore(
        int id,
        CancellationToken cancellationToken)
    {
        var assignment = await assignmentService.RestoreAsync(id, cancellationToken);
        return Ok(assignment);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        await assignmentService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
