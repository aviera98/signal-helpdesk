using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Categories.CreateCategory;

public sealed record CreateCategoryCommand(string Name, string? ColorHex) : ICommand<CategoryDto>;

internal sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithErrorCode("Category.NameRequired")
            .MinimumLength(2).WithErrorCode("Category.NameTooShort")
            .MaximumLength(64).WithErrorCode("Category.NameTooLong");

        RuleFor(x => x.ColorHex)
            .Matches("^#[0-9a-fA-F]{6}$")
            .When(x => !string.IsNullOrWhiteSpace(x.ColorHex))
            .WithErrorCode("Category.ColorInvalid");
    }
}

internal sealed class CreateCategoryCommandHandler(
    ITenantContext tenantContext,
    ICategoryRepository categoryRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateCategoryCommand, CategoryDto>
{
    public async Task<Result<CategoryDto>> HandleAsync(
        CreateCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.OrganizationId.HasValue)
        {
            return Result.Failure<CategoryDto>(OrganizationErrors.TenantNotResolved);
        }

        if (await categoryRepository.ExistsByNameInCurrentTenantAsync(command.Name.Trim(), cancellationToken))
        {
            return Result.Failure<CategoryDto>(TicketErrors.CategoryNameAlreadyExists);
        }

        var category = Category.Create(tenantContext.OrganizationId.Value, command.Name, command.ColorHex);
        categoryRepository.Add(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new CategoryDto(category.Id, category.Name, category.ColorHex, category.CreatedAtUtc));
    }
}
