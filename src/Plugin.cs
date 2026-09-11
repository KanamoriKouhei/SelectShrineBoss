using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace SelectShrineBoss;

public static class ModInfo
{
    public const string Guid = "Elin.Select_Shrine_Boss";
    public const string Name = "Select Shrine Boss";
    public const string Version = "1.0.10";
}

[BepInPlugin(ModInfo.Guid, ModInfo.Name, ModInfo.Version)]
internal class Plugin : BaseUnityPlugin
{
    internal static Plugin? Instance;

    internal static ConfigEntry<bool>? EnableMod;
    internal static ConfigEntry<bool>? EnableSelectMob;
    internal static ConfigEntry<bool>? EnableForceNormalRareMob;
    internal static ConfigEntry<bool>? ShowPreviousBoss;
    internal static ConfigEntry<string>? LastBossId;
    internal static ConfigEntry<int>? ChoiceCount;

    /// <summary>
    /// MOD設定を初期化してHarmonyパッチを適用する。
    /// </summary>
    private void Awake()
    {
        Instance = this;
        EnableMod = Config.Bind("General", "EnableMod", true, "Enable this mod");
        EnableSelectMob = Config.Bind("General", "EnableSelectMob", false, "Enable Select Mob Enemies");
        EnableForceNormalRareMob = Config.Bind("General", "EnableForceNormalRareMob", false, "Forces second and subsequent selected mobs to Normal rarity (No star).");
        ShowPreviousBoss = Config.Bind("General", "ShowPreviousBoss", false, "Show previous boss button");
        LastBossId = Config.Bind("General", "LastBossId", "", "Boss id saved automatically for the previous boss button. Manual edits require a valid boss id; invalid or unavailable ids will not show the button.");
        ChoiceCount = Config.Bind("General", "ChoiceCount", 0, "Number of choices to display. 0 = All.");
        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), ModInfo.Guid);
    }

    /// <summary>
    /// 呼び出し元名付きでデバッグログを出力する。
    /// </summary>
    internal static void LogDebug(object message, [CallerMemberName] string caller = "")
    {
        Instance?.Logger.LogDebug($"[{caller}] {message}");
    }

    /// <summary>
    /// 情報ログを出力する。
    /// </summary>
    internal static void LogInfo(object message)
    {
        Instance?.Logger.LogInfo(message);
    }

    /// <summary>
    /// エラーログを出力する。
    /// </summary>
    internal static void LogError(object message)
    {
        Instance?.Logger.LogError(message);
    }
}
