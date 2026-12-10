using Bplaboral.Application.Authorization;
using Bplaboral.Application.Content;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Tenant-scoped links of interest. URLs are validated by the domain (absolute http/https,
/// no credentials); the API never stores a client-controlled script URL.
/// </summary>
[ApiController]
[Route("api/links")]
public sealed class InterestLinksController : ControllerBase
{
    private readonly IServiceProvider services;

    public InterestLinksController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.LinksRead)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        return service is null
            ? this.StatusCode(StatusCodes.Status503ServiceUnavailable)
            : this.Ok(await service.ListAsync(cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.LinksUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromForm] CreateInterestLinkRequest request,
        CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        InterestLinkResult result = await service.CreateAsync(request.Title, request.Url, cancellationToken);
        return result.Outcome == InterestLinkOutcome.Success
            ? this.Created($"/api/links/{result.Link!.Id}", result.Link)
            : this.MapFailure(result.Outcome);
    }

    [HttpPut("{linkId:long}")]
    [Authorize(Policy = AuthorizationPolicies.LinksUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        long linkId,
        [FromForm] CreateInterestLinkRequest request,
        CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        InterestLinkResult result = await service.UpdateAsync(linkId, request.Title, request.Url, cancellationToken);
        return result.Outcome == InterestLinkOutcome.Success
            ? this.Ok(result.Link)
            : this.MapFailure(result.Outcome);
    }

    [HttpDelete("{linkId:long}")]
    [Authorize(Policy = AuthorizationPolicies.LinksUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(long linkId, CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        InterestLinkOutcome outcome = await service.DeactivateAsync(linkId, cancellationToken);
        return outcome == InterestLinkOutcome.Success
            ? this.Ok()
            : this.MapFailure(outcome);
    }

    private IActionResult MapFailure(InterestLinkOutcome outcome)
    {
        return outcome switch
        {
            InterestLinkOutcome.NotFound => this.NotFound(),
            InterestLinkOutcome.Duplicate => this.Conflict(),
            InterestLinkOutcome.InvalidTitle
                or InterestLinkOutcome.InvalidUrl
                or InterestLinkOutcome.NotCustomerTenant => this.BadRequest(outcome.ToString()),
            _ => this.StatusCode(StatusCodes.Status503ServiceUnavailable),
        };
    }
}

public sealed record CreateInterestLinkRequest(string Title, string Url);