using System.ComponentModel.DataAnnotations;

namespace UltimateFlags.Abstraction.Entities;

public class Flag
{
    public Guid Id { get; init; }

    public required Guid? ParentId { get; init; }

    public required bool IsOn { get; set; }

    [RegularExpression(FlagNameKeyRules.NamePattern, ErrorMessage = FlagNameKeyRules.NameErrorMessage)]
    public required string Name { get; init; }

    [RegularExpression(FlagNameKeyRules.KeyPattern, ErrorMessage = FlagNameKeyRules.KeyErrorMessage)]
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
