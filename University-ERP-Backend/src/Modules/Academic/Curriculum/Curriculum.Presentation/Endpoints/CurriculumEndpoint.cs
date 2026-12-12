namespace Curriculum.Presentation.Endpoints;

using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Curriculum.Application.Features.GetAllCourses;
using Curriculum.Application.Features.GetAllPrograms;
using Curriculum.Application.Features.GetCurriculumByProgram;
using Curriculum.Application.Features.UpdateMasterData;
using Curriculum.Application.Features.UpdatePrerequisite;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

[ApiController]
[Route("api/v1/academic/registrar/curriculum")]
public sealed class CurriculumEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public CurriculumEndpoint(ISender sender) => _sender = sender;

    [HttpGet("catalog")]
    [ProducesResponseType(typeof(IReadOnlyList<CourseCatalogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSubjectCatalog(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetAllCoursesQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("catalog/{courseId}")]
    public async Task<IActionResult> UpdateMasterData(
        [FromRoute] string courseId,
        [FromBody] UpdateCourseMasterDataCommand command,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(command.CourseId) && command.CourseId != courseId)
        {
            return BadRequest(new { error = "Curriculum.CourseIdMismatch", message = "Route courseId does not match request body CourseId." });
        }

        var normalizedCommand = string.IsNullOrWhiteSpace(command.CourseId)
            ? command with { CourseId = courseId }
            : command;

        var result = await _sender.Send(normalizedCommand, cancellationToken);
        return result.IsSuccess
            ? Ok(new { success = result.Value })
            : BadRequest(new { error = result.Error.Code, message = result.Error.Description });
    }

    [HttpPost("prerequisites/{courseId}/{ruleId}/enforcement")]
    public async Task<IActionResult> TogglePrerequisite(
        [FromRoute] string courseId,
        [FromRoute] string ruleId,
        [FromBody] bool isEnforced,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new UpdatePrerequisiteEnforcementCommand(courseId, ruleId, isEnforced), cancellationToken);
        return result.IsSuccess
            ? Ok(new { success = result.Value })
            : BadRequest(new { error = result.Error.Code, message = result.Error.Description });
    }

    [HttpGet("programs")]
    [ProducesResponseType(typeof(IReadOnlyList<AcademicProgramDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllPrograms(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetAllProgramsQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("programs/{programCode}")]
    [ProducesResponseType(typeof(ProgramCurriculumDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurriculumByProgram(
        [FromRoute] string programCode,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetCurriculumByProgramQuery(programCode), cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(new { error = result.Error.Code, message = result.Error.Description });
    }
}
