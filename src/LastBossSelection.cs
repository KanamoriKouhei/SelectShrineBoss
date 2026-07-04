using System.Collections.Generic;

namespace SelectShrineBoss;

internal static class LastBossSelection
{
    internal static CardRow? GetValidBoss(IReadOnlyDictionary<string, CardRow> candidates)
    {
        var id = Plugin.LastBossId?.Value ?? "";
        if (id.IsEmpty())
            return null;

        return candidates.TryGetValue(id, out var row) ? row : null;
    }

    internal static void Record(string id)
    {
        if (id.IsEmpty())
            return;

        if (Plugin.LastBossId != null)
            Plugin.LastBossId.Value = id;
    }
}
