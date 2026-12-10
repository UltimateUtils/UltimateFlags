using System.ComponentModel.DataAnnotations;
using UltimateFlags.Abstraction.Entities;

namespace UltimateFlags.Abstraction.Contracts;

public record FlagCreationRequest
{
    [RegularExpression(FlagNameRules.Pattern, ErrorMessage = FlagNameRules.ErrorMessage)]
    public required string Name { get; init; }

    public required bool IsOn { get; init; }

    public required string? Description { get; init; }

    public required Guid? ParentId { get; init; }
}
