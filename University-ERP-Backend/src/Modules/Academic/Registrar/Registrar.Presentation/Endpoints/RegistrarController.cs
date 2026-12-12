using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Academic.Application.Features.Registrar.GetValidationQueue;
using Academic.Application.Features.Registrar.GetPendingClearances;
using global::Registrar.Application.Features.GetTranscriptRequests;
using global::Registrar.Application.Features.GetGraduationCandidates;
using global::Registrar.Application.Features.ProcessTranscriptRequest;
using global::Registrar.Application.Features.LockSectionGrades;
using global::Registrar.Application.Features.ValidateEnrollment;
using global::Registrar.Application.Features.EvaluateCandidate;

namespace Academic.Presentation.Endpoints
{
    [ApiController]
    [Route("api/v1/academic/registrar")]
    public class RegistrarController : ControllerBase
    {
        private readonly ISender _sender;

        public RegistrarController(ISender sender) => _sender = sender;

        [HttpGet("enrollment/validation-queue")]
        public async Task<IActionResult> GetValidationQueue(CancellationToken cancellationToken)
        {
            var result = await _sender.Send(new GetEnrollmentValidationQueueQuery(), cancellationToken);
            return Ok(result);
        }

        [HttpGet("clearances/pending")]
        public async Task<IActionResult> GetPendingClearances(CancellationToken cancellationToken)
        {
            var result = await _sender.Send(new GetPendingClearancesQuery(), cancellationToken);
            return Ok(result);
        }

        [HttpGet("certifications/transcript-requests")]
        public async Task<IActionResult> GetTranscriptRequests(CancellationToken cancellationToken)
        {
            var result = await _sender.Send(new GetTranscriptRequestsQuery(), cancellationToken);
            return Ok(result);
        }

        [HttpPost("certifications/transcript-requests/{requestId:guid}/process")]
        public async Task<IActionResult> ProcessTranscriptRequest(
            [FromRoute] Guid requestId,
            CancellationToken cancellationToken)
        {
            var result = await _sender.Send(new ProcessTranscriptRequestCommand(requestId), cancellationToken);
            if (result.IsFailure)
            {
                return result.Error.Code == "Registrar.NotFound"
                    ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                    : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
            }

            return Ok(new { status = "Approved_Ready_For_Printing", message = result.Value });
        }

        [HttpGet("records/official-grades")]
        public IActionResult GetOfficialGrades() => Ok(new List<object>());

        [HttpGet("graduation/candidates")]
        public async Task<IActionResult> GetGraduationCandidates(CancellationToken cancellationToken)
        {
            var result = await _sender.Send(new GetGraduationCandidatesQuery(), cancellationToken);
            return Ok(result);
        }

        [HttpPost("sections/{sectionId}/lock-grades")]
        public async Task<IActionResult> LockSectionGrades([FromRoute] string sectionId, CancellationToken cancellationToken)
        {
            var result = await _sender.Send(new LockSectionGradesCommand(sectionId), cancellationToken);
            if (result.IsFailure)
            {
                return result.Error.Code == "Registrar.NotFound"
                    ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                    : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
            }
            return Ok(new { sectionId, message = result.Value });
        }

        [HttpPost("enrollment/validate")]
        public async Task<IActionResult> ValidateEnrollment([FromBody] ValidateEnrollmentCommand command, CancellationToken cancellationToken)
        {
            var result = await _sender.Send(command, cancellationToken);
            return result.IsSuccess
                ? Ok(new { message = result.Value })
                : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        [HttpPost("graduation/candidates/{studentId:guid}/evaluate")]
        public async Task<IActionResult> EvaluateCandidate([FromRoute] Guid studentId, [FromBody] EvaluateCandidateRequest request, CancellationToken cancellationToken)
        {
            var result = await _sender.Send(new EvaluateCandidateCommand(studentId, request.FinalGpa), cancellationToken);
            if (result.IsFailure)
            {
                return result.Error.Code == "Registrar.NotFound"
                    ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                    : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
            }
            return Ok(new { studentId, message = result.Value });
        }

        [HttpGet("security/audit-logs")]
        public IActionResult GetAuditLogs() => Ok(new List<object>());
    }

    public sealed record EvaluateCandidateRequest(decimal FinalGpa);
}
