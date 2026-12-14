using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Utils;

namespace UltimateFlags.Configuration.Config;

/// <summary>
///     Checks the flags of the configuration against the rules the EF backend enforces when it creates flags,
///     so that a mistyped Key or ParentId fails loudly instead of silently changing IsOn results.
///     IsOn walks the ancestors by splitting the Key, while Get and the hierarchy follow ParentId,
///     so the two must agree.
/// </summary>
internal static class FlagsConfigValidator
{
    /// <returns>One message per problem found; empty when the flags are valid.</returns>
    public static List<string> Validate(IReadOnlyList<Flag> flags)
    {
        List<string> failures = [];

        // The first flag with an Id wins; a duplicate Id is reported below.
        Dictionary<Guid, Flag> byId = new();

        foreach (Flag flag in flags)
        {
            byId.TryAdd(flag.Id, flag);
        }

        for (int i = 0; i < flags.Count; i++)
        {
            Flag flag = flags[i];
            string at = _Describe(i, flag);

            if (flag.Id == Guid.Empty)
            {
                failures.Add($"{at}: Id is missing.");
            }

            if (!FlagNameKeyRules.IsValid(flag.Name))
            {
                failures.Add($"{at}: {FlagNameKeyRules.NameErrorMessage}");
            }

            if (string.IsNullOrEmpty(flag.Key))
            {
                failures.Add($"{at}: Key is missing.");
            }

            if (flag.ParentId is { } parentId)
            {
                if (!byId.TryGetValue(parentId, out Flag? parent))
                {
                    failures.Add($"{at}: ParentId {parentId} does not match the Id of any flag.");
                }
                else if (flag.DeletedAt is null && parent.DeletedAt is not null)
                {
                    // Deleting a flag deletes its descendants, so a live flag never has a deleted parent.
                    // Checking the parent alone is enough: a live flag under a deleted ancestor
                    // always has a live flag with a deleted parent on the way up, and that one is reported.
                    failures.Add($"{at}: it is not deleted but its parent, '{parent.Key}', is. Set its DeletedAt too.");
                }
            }

            string? expectedKey = _GetExpectedKey(flag, byId, out bool hasCycle);

            if (hasCycle)
            {
                failures.Add($"{at}: the chain of ParentIds loops back on itself.");
            }
            else if (expectedKey is not null && !string.IsNullOrEmpty(flag.Key) && flag.Key != expectedKey)
            {
                failures.Add($"{at}: Key must be '{expectedKey}', the Names of its ancestors and itself joined by '{Constants.KeyDelimiter}'.");
            }
        }

        _AddDuplicates(failures, flags, flag => flag.Id == Guid.Empty ? null : flag.Id.ToString(), "Id");
        _AddDuplicates(failures, flags, flag => string.IsNullOrEmpty(flag.Key) ? null : flag.Key, "Key");

        return failures;
    }

    // The Key the flag must have: the Names from the root down to the flag.
    // null when it cannot be known because of a problem reported elsewhere
    // (an invalid Name or a missing parent along the chain) or because the chain loops.
    private static string? _GetExpectedKey(Flag flag, Dictionary<Guid, Flag> byId, out bool hasCycle)
    {
        hasCycle = false;

        Stack<string> names = new();
        HashSet<Flag> visited = [];
        Flag? current = flag;

        while (current is not null)
        {
            if (!visited.Add(current))
            {
                hasCycle = true;
                return null;
            }

            if (!FlagNameKeyRules.IsValid(current.Name))
            {
                return null;
            }

            names.Push(current.Name);

            if (current.ParentId is not { } parentId)
            {
                break;
            }

            if (!byId.TryGetValue(parentId, out current))
            {
                return null;
            }
        }

        // A Stack enumerates from the last pushed, which is the root.
        return string.Join(Constants.KeyDelimiter, names);
    }

    private static void _AddDuplicates(
        List<string> failures,
        IReadOnlyList<Flag> flags,
        Func<Flag, string?> getValue,
        string propertyName)
    {
        IEnumerable<IGrouping<string, int>> duplicates =
            Enumerable
                .Range(0, flags.Count)
                .Select(index => (Index: index, Value: getValue(flags[index])))
                .Where(x => x.Value is not null)
                .GroupBy(x => x.Value!, x => x.Index, StringComparer.Ordinal)
                .Where(group => group.Count() > 1);

        foreach (IGrouping<string, int> duplicate in duplicates)
        {
            string at = string.Join(", ", duplicate.Select(index => $"Flags[{index}]"));
            failures.Add($"{propertyName} '{duplicate.Key}' is used by more than one flag: {at}.");
        }
    }

    private static string _Describe(int index, Flag flag)
    {
        return $"Flags[{index}] (Name: '{flag.Name}', Key: '{flag.Key}')";
    }
}
