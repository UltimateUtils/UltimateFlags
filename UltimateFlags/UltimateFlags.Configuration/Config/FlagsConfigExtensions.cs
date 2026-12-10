using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Utils;

namespace UltimateFlags.Configuration.Config;

internal static class FlagsConfigExtensions
{
    public static FlagsComplex GetFlagsComplex(this IEnumerable<Flag>? flags)
    {
        if (flags is null)
        {
            return
                new FlagsComplex
                {
                    All = [],
                    ByKey = new Dictionary<string, Flag>(),
                    ById = new Dictionary<Guid, Flag>(),
                    ByName = new Dictionary<(string, Guid?), Flag>(),
                };
        }

        return _GetFlagsComplex(flags);
    }

    private static FlagsComplex _GetFlagsComplex(IEnumerable<Flag> flags)
    {
        Flag[] allFlags = [.. flags];

        _Validate(allFlags);

        Dictionary<string, Flag> byKey = allFlags.ToDictionary(f => f.Key);
        Dictionary<Guid, Flag> byId = allFlags.ToDictionary(f => f.Id);
        Dictionary<(string, Guid?), Flag> byName = allFlags.ToDictionary(f => (f.Name, f.ParentId));

        foreach (Flag flag in allFlags)
        {
            if (flag.ParentId is not null)
            {
                flag.Parent = byId[flag.ParentId.Value];

                flag.Parent.Children ??= new List<Flag>();
                flag.Parent.Children.Add(flag);
            }
        }

        return
            new FlagsComplex
            {
                All = allFlags,
                ByKey = byKey,
                ById = byId,
                ByName = byName,
            };
    }

    // Reports every problem at once, so a broken file can be fixed in one pass.
    // IsOn finds a flag's ancestors from its KEY alone, so a KEY that does not match the names along the
    // ParentId chain would silently skip or swap ancestors; it is rejected here instead.
    private static void _Validate(Flag[] allFlags)
    {
        List<string> errors = [];
        Dictionary<Guid, Flag> byId = new();

        for (int i = 0; i < allFlags.Length; i++)
        {
            Flag flag = allFlags[i];
            string at = _Describe(flag, i);

            if (flag.Id == Guid.Empty)
                errors.Add($"{at}: Id is missing.");
            else if (!byId.TryAdd(flag.Id, flag))
                errors.Add($"{at}: Id {flag.Id} is used by more than one flag.");

            if (!FlagNameRules.IsValid(flag.Name))
                errors.Add($"{at}: {FlagNameRules.ErrorMessage}");
        }

        for (int i = 0; i < allFlags.Length; i++)
        {
            Flag flag = allFlags[i];
            string at = _Describe(flag, i);

            if (flag.ParentId is not null && !byId.ContainsKey(flag.ParentId.Value))
            {
                errors.Add($"{at}: ParentId {flag.ParentId} does not match the Id of any flag.");
                continue;
            }

            (string? expectedKey, bool loops) = _GetExpectedKey(flag, byId);

            if (loops)
                errors.Add($"{at}: following ParentId from this flag loops back to a flag already visited.");
            else if (expectedKey is not null && flag.Key != expectedKey)
                errors.Add(
                    string.IsNullOrEmpty(flag.Key)
                        ? $"{at}: Key is missing; it must be '{expectedKey}'."
                        : $"{at}: Key is '{flag.Key}', but its name and its ancestors' names make '{expectedKey}'.");
        }

        foreach (IGrouping<string, Flag> sameKey in allFlags.Where(f => !string.IsNullOrEmpty(f.Key)).GroupBy(f => f.Key).Where(g => g.Count() > 1))
            errors.Add($"Key '{sameKey.Key}' is used by more than one flag.");

        foreach (IGrouping<(string Name, Guid? ParentId), Flag> sameName in allFlags.Where(f => f.Name is not null).GroupBy(f => (f.Name, f.ParentId)).Where(g => g.Count() > 1))
            errors.Add($"Name '{sameName.Key.Name}' is used by more than one flag under the same parent ({sameName.Key.ParentId?.ToString() ?? "root"}).");

        if (errors.Count > 0)
            throw new InvalidOperationException($"Invalid UltimateFlags configuration:{string.Concat(errors.Select(error => $"\n  - {error}"))}");
    }

    // The KEY the flag must have: its ancestors' names and its own, joined by dots.
    // Null when it cannot be worked out because a name on the way is invalid or a parent is missing (reported elsewhere).
    private static (string? ExpectedKey, bool Loops) _GetExpectedKey(Flag flag, Dictionary<Guid, Flag> byId)
    {
        List<string> names = [];
        HashSet<Guid> visited = [];
        Flag curr = flag;

        while (true)
        {
            if (!visited.Add(curr.Id))
                return (null, true);

            if (!FlagNameRules.IsValid(curr.Name))
                return (null, false);

            names.Add(curr.Name);

            if (curr.ParentId is null)
                break;

            if (!byId.TryGetValue(curr.ParentId.Value, out Flag? parent))
                return (null, false);

            curr = parent;
        }

        names.Reverse();

        return (string.Join(Constants.KeyDelimiter, names), false);
    }

    private static string _Describe(Flag flag, int index)
    {
        return
            flag.Name is null
                ? $"Flags[{index}]"
                : $"Flags[{index}] ('{flag.Name}')";
    }
}
