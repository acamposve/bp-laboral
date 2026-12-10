using Bplaboral.Application.Authorization;
using Bplaboral.Application.Content;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Tenant-scoped glossary API. Every action flows through the tenant context; a customer can
/// never see or mutate another tenant's entries.
/// </summary>
[ApiController]
[Route("api/glossary")]
public sealed class GlossaryController : ControllerBase
{
    private readonly IServiceProvider services;

    public GlossaryController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.GlossaryRead)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        return service is null
            ? this.StatusCode(StatusCodes.Status503ServiceUnavailable)
            : this.Ok(await service.ListAsync(cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.GlossaryUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromForm] CreateGlossaryEntryRequest request,
        CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        GlossaryResult result = await service.CreateAsync(request.Term, request.Definition, cancellationToken);
        return result.Outcome == GlossaryOutcome.Success
            ? this.Created($"/api/glossary/{result.Entry!.Id}", result.Entry)
            : this.MapFailure(result.Outcome);
    }

    [HttpPut("{entryId:long}")]
    [Authorize(Policy = AuthorizationPolicies.GlossaryUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        long entryId,
        [FromForm] CreateGlossaryEntryRequest request,
        CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        GlossaryResult result = await service.UpdateAsync(entryId, request.Term, request.Definition, cancellationToken);
        return result.Outcome == GlossaryOutcome.Success
            ? this.Ok(result.Entry)
            : this.MapFailure(result.Outcome);
    }

    [HttpDelete("{entryId:long}")]
    [Authorize(Policy = AuthorizationPolicies.GlossaryUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(long entryId, CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        GlossaryOutcome outcome = await service.DeactivateAsync(entryId, cancellationToken);
        return outcome == GlossaryOutcome.Success
            ? this.Ok()
            : this.MapFailure(outcome);
    }

    private IActionResult MapFailure(GlossaryOutcome outcome)
    {
        return outcome switch
        {
            GlossaryOutcome.NotFound => this.NotFound(),
            GlossaryOutcome.Duplicate => this.Conflict(),
            GlossaryOutcome.InvalidTerm
                or GlossaryOutcome.InvalidDefinition
                or GlossaryOutcome.NotCustomerTenant => this.BadRequest(outcome.ToString()),
            _ => this.StatusCode(StatusCodes.Status503ServiceUnavailable),
        };
    }
}

public sealed record CreateGlossaryEntryRequest(string Term, string Definition);