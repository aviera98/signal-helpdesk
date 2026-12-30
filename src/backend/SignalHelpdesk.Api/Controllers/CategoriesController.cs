using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SignalHelpdesk.Api.Authorization;
using SignalHelpdesk.Api.Infrastructure;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Features.Categories;
using SignalHelpdesk.Application.Features.Categories.CreateCategory;
using SignalHelpdesk.Application.Features.Categories.GetCategories;

namespace SignalHelpdesk.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/categories")]
public sealed class CategoriesController(
    IQueryHandler<GetCategoriesQuery, IReadOnlyList<CategoryDto>> getCategoriesHandler,
    ICommandHandler<CreateCategoryCommand, CategoryDto> createCategoryHandler)
    : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var result = await getCategoriesHandler.HandleAsync(new GetCategoriesQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireOrgAdmin)]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCategory(
        [FromBody] CreateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var result = await createCategoryHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? Created($"/api/v1/categories/{result.Value.Id}", result.Value)
            : result.ToProblemDetails(HttpContext);
    }
}
