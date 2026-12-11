using System.Diagnostics.CodeAnalysis;

namespace UltimateFlags.Abstraction.Entities;

/// <summary>
///     The single rule for FLAG names.
///     A KEY is the names of the FLAG and its ancestors joined by dots,
///     so a name may not be empty and may not contain a dot('.').
/// </summary>
public static class FlagNameKeyRules
{
    /// <summary>
    ///     For <see cref="System.ComponentModel.DataAnnotations.RegularExpressionAttribute" />,
    ///     which matches it against the whole value.
    ///     The attribute lets an empty string through, so <see cref="IsValid" /> is what the services check.
    /// </summary>
    public const string NamePattern = @"^[^.\s]+$";

    public const string KeyPattern = @"^[^\s]+$";

    public const string NameErrorMessage = "Flag name must not be empty and may not have the following characters: dot(.), whitespace.";

    public const string KeyErrorMessage = "Flag key must not be empty and may not have whitespace.";

    public static bool IsValid([NotNullWhen(true)] string? name)
    {
        return
            !string.IsNullOrEmpty(name)
            && !name.Any(c => c == '.' || char.IsWhiteSpace(c));
    }
}
