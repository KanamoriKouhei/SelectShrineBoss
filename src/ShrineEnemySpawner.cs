namespace SelectShrineBoss;

internal static class ShrineEnemySpawner
{
    internal static Chara? Spawn(Point point, SpawnSetting setting)
    {
        // ボスと取り巻きの全生成経路でキャラ固有やフィート由来の友好化を防ぐ。
        setting.forcedHostility = Hostility.Enemy;
        return EClass._zone.SpawnMob(point.GetNearestPoint(allowChara: false), setting);
    }
}
