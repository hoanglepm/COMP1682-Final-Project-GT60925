using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecurePR.Infrastructure.Persistence;

namespace SecurePR.Api.Controllers;

[ApiController]
[Authorize]
public class JobsController(JobStore jobStore) : ControllerBase
{
    [HttpGet("/jobs")]
    public async Task<IActionResult> List([FromQuery(Name = "include_closed")] bool includeClosed = false)
        => Ok(await jobStore.ListAsync(includeClosed));

    [HttpGet("/jobs/{jobId}")]
    public async Task<IActionResult> Get(string jobId)
    {
        var job = await jobStore.GetAsync(jobId);
        return job == null ? NotFound(new { detail = "Job not found" }) : Ok(job);
    }

    [HttpDelete("/jobs")]
    public async Task<IActionResult> DeleteAll(
        [FromQuery] bool confirm = false,
        [FromQuery] string? status = null,
        [FromQuery(Name = "pr_state")] string? prState = null)
    {
        if (!confirm)
            return BadRequest(new { detail = "Refusing to delete jobs without confirmation. Repeat with ?confirm=true" });
        var deleted = await jobStore.DeleteAllAsync(status, prState);
        return Ok(new { ok = true, deleted, filter = new { status, pr_state = prState } });
    }

    [HttpDelete("/jobs/{jobId}")]
    public async Task<IActionResult> Delete(string jobId)
    {
        var ok = await jobStore.DeleteAsync(jobId);
        return ok ? Ok(new { ok = true }) : NotFound(new { detail = "Job not found" });
    }
}
