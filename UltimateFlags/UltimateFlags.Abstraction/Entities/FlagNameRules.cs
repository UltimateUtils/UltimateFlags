using System.Diagnostics.CodeAnalysis;

namespace UltimateFlags.Abstraction.Entities;

/// <summary>
///     The single rule for FLAG names. A KEY is the names of the FLAG and its ancestors joined by dots, so a name may not
///     be empty (a child of an empty-named root would get the same KEY as a root FLAG) and may not contain a dot.
/// </summary>
public static class FlagNameRules
{
    /// <summary>
    ///     For <see cref="System.ComponentModel.DataAnnotations.RegularExpressionAttribute" />, which matches it against the
    ///     whole value. The attribute lets an empty string through, so <see cref="IsValid" /> is what the services check.
    /// </summary>
    public const string Pattern = @"^[^.\s]+$";

    public const string ErrorMessage = "Flag name must not be empty and may not have the following characters: dot(.), whitespace.";

    public static bool IsValid([NotNullWhen(true)] string? name)
    {
        return
            !string.IsNullOrEmpty(name)
            && !name.Any(c => c == '.' || char.IsWhiteSpace(c));
    }
}
