using System.ComponentModel.DataAnnotations;

namespace UltimateFlags.Abstraction.Entities;

public class Flag
{
    public Guid Id { get; init; }

    public required Guid? ParentId { get; init; }

    public required bool IsOn { get; set; }

    [RegularExpression(FlagNameRules.Pattern, ErrorMessage = FlagNameRules.ErrorMessage)]
    public required string Name { get; init; }

    [RegularExpression(@"^[^\s]+$", ErrorMessage = "Flag key must not be empty and may not have whitespace.")]
    public required string Key { get; init; }

    public string? Description { get; set; }

    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();

    public required DateTime CreatedAt { get; init; }

    public required DateTime UpdatedAt { get; set; }

    public required DateTime? DeletedAt { get; set; }

    #region navigation

    public Flag? Parent { get; set; }

    public ICollection<Flag>? Children { get; set; }

    #endregion navigation
}
