using System.Collections.Generic;

namespace SelectShrineBoss;

internal static class LastBossSelection
{
    /// <summary>
    /// 保存済みIDが現在候補に含まれる場合だけ前回選択ボスを返す。
    /// </summary>
    internal static CardRow? GetValidBoss(IReadOnlyDictionary<string, CardRow> candidates)
    {
        var id = Plugin.LastBossId?.Value ?? "";

        // 保存IDが空なら前回選択は表示しない。
        if (id.IsEmpty())
            return null;

        return candidates.TryGetValue(id, out var row) ? row : null;
    }

    /// <summary>
    /// 前回選択ボスIDを設定へ保存する。
    /// </summary>
    internal static void Record(string id)
    {
        // 空IDは保存しない。
        if (id.IsEmpty())
            return;

        // 設定が初期化済みの場合だけ保存する。
        if (Plugin.LastBossId != null)
            Plugin.LastBossId.Value = id;
    }
}
