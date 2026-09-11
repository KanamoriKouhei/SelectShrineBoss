namespace SelectShrineBoss;

internal static class ShrineEnemySpawner
{
    internal static Chara? Spawn(Point point, SpawnSetting setting)
    {
        // バニラの祠と同様にボスだけ強制敵対し、取り巻きはゲーム側の判定に従う。
        if (setting.isBoss) setting.forcedHostility = Hostility.Enemy;
        return EClass._zone.SpawnMob(point.GetNearestPoint(allowChara: false), setting);
    }
}
