using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace SelectShrineBoss
{
    [HarmonyPatch]
    internal class Patch
    {
        private static readonly Random Rng = new();

        /// <summary>
        /// 争いの祠使用時にボス選択ダイアログを表示する。
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(TraitPowerStatue), nameof(TraitPowerStatue.OnUse))]
        private static bool Prefix(TraitPowerStatue __instance, Chara c)
        {
            // Modが無効な場合はバニラの処理を実行
            if (Plugin.EnableMod != null && !Plugin.EnableMod.Value)
                return true;

            // 争いの祠以外はバニラ処理へ戻す。
            if (__instance is not TraitShrine shrine || shrine.Shrine.id != "strife")
                return true;

            // 未実装の祠はバニラ処理へ戻す。
            if (!shrine.IsImplemented())
                return true;

            // 使用不可ならバニラ消費を止める。
            if (!shrine.CanUse(c))
                return false;

            // 祠の座標を取得
            var point = shrine.owner.ExistsOnMap ? shrine.owner.pos : EClass.pc.pos;

            // バイオーム情報を祠座標から取得
            var biome = point.cell.biome;

            // バイオームの水中判定 (Zone.SpawnMob: L2789-2792)
            // NOTE: ランダム性排除のためにコメントアウト
            // if (EClass._zone.IsUnderwater && EClass.rnd(15) != 0)
            // {
            //     biome = ((EClass.rnd(4) != 0) ? EClass.core.refs.biomes.Water : EClass.core.refs.biomes.Sand);
            // }

            // ボス用のスポーン設定を生成
            var spawnSettings = SpawnSetting.Boss(shrine.owner.LV);

            // 危険度取得
            var dangerLv = spawnSettings.dangerLv == -1 ? EClass._zone.DangerLv : spawnSettings.dangerLv;

            // 生成レベル取得
            var lv = spawnSettings.filterLv == -1 ? dangerLv : spawnSettings.filterLv;

            // すくつスケーリングの反映処理 (Zone.SpawnMob: L2812-2819)
            if (EClass._zone.ScaleType == ZoneScaleType.Void)
            {
                // 生成レベルに危険度を反映
                lv = ((dangerLv - 1) % 50 + 5) * 150 / 100;

                // NOTE: ランダム性排除のためにコメントアウト
                // if (lv >= 20 && EClass.rnd(100) < lv)
                //     lv = dangerLv;
            }

            // 生成可能モンスターリストを取得
            var spawnList = CreateSpawnList(spawnSettings, biome);

            // レベルでリストをフィルタ
            var filteredList = spawnList.Filter(lv);
            var previousCandidates = filteredList.rows.ToList();
            var candidates = previousCandidates.ToList();
            var lastBoss = GetLastBoss(previousCandidates);

            // 選択肢数の制限 (ChoiceCount > 0 の場合、ランダムに抽出)
            if (Plugin.ChoiceCount != null && Plugin.ChoiceCount.Value > 0 && candidates.Count > Plugin.ChoiceCount.Value)
            {
                var rng = new System.Random();
                candidates = candidates.OrderBy(x => rng.Next()).Take(Plugin.ChoiceCount.Value).ToList();
            }

            // Lvで降順ソート
            var sortedRows = candidates
                .OrderByDescending(row => row.LV)
                .ToList();

            // 複数体選択モードなら全選択完了まで召喚を遅延する。
            if (Plugin.EnableSelectMob != null && Plugin.EnableSelectMob.Value)
            {
                // 生成予定数
                var count = 3 + EClass.rnd(2);

                // 選択モンスター情報格納変数
                var selectedRows = new System.Collections.Generic.List<CardRow>();

                // 選択処理を開始
                SelectNext(count);

                // 残り選択数に応じて次の選択ダイアログを表示する。
                void SelectNext(int remaining)
                {
                    // 全選択が終わった時だけ祠消費と召喚を行う。
                    if (remaining <= 0)
                    {
                        SpawnEnemies(point, shrine, selectedRows);
                        return;
                    }

                    // UI表示
                    var title = selectedRows.Count == 0 ? "Select Boss" : $"Select Mob ({selectedRows.Count}/{count})";
                    var stepLastBoss = GetLastBoss(previousCandidates);
                    var menuItems = BuildMenuItems(sortedRows, stepLastBoss);

                    var layer = EClass.ui.AddLayer<LayerList>();
                    layer
                        .SetSize(400)
                        .SetList(menuItems,
                            GetBossText,
                            (index, _) =>
                            {
                                // 選択失敗時はダイアログを維持する。
                                if (!TrySelectBoss(menuItems[index], sortedRows, out var row))
                                    return;

                                selectedRows.Add(row!);
                                layer.Close();
                                SelectNext(remaining - 1);
                            },
                            autoClose: false)
                        .SetHeader($"{title} (Lv.{lv})(Biome:{biome.name})");
                }
            }
            else
            {
                // UI表示
                var menuItems = BuildMenuItems(sortedRows, lastBoss);
                var layer = EClass.ui.AddLayer<LayerList>();
                layer
                    .SetSize(400)
                    .SetList(menuItems,
                        GetBossText,
                        (index, _) =>
                        {
                            // 選択失敗時はダイアログを維持する。
                            if (!TrySelectBoss(menuItems[index], sortedRows, out var row))
                                return;

                            // リスト選択時処理を設定
                            SpawnEnemies(point, shrine, new List<CardRow> { row! });
                            layer.Close();
                        },
                        autoClose: false)
                    .SetHeader($"Select Boss (Lv.{lv})");
            }

            // 既存処理をスキップ
            return false;
        }

        /// <summary>
        /// 前回選択ボタンに表示できるボス候補を取得する。
        /// </summary>
        private static CardRow? GetLastBoss(List<CardRow> previousCandidates)
        {
            // Previousボタンが無効なら表示しない。
            if (Plugin.ShowPreviousBoss == null || !Plugin.ShowPreviousBoss.Value)
                return null;

            var candidateMap = previousCandidates.GroupBy(r => r.id).ToDictionary(g => g.Key, g => g.First());
            return LastBossSelection.GetValidBoss(candidateMap);
        }

        /// <summary>
        /// ボス選択ダイアログに表示する項目を作成する。
        /// </summary>
        private static List<BossMenuItem> BuildMenuItems(List<CardRow> candidates, CardRow? lastBoss)
        {
            var items = new List<BossMenuItem>();

            // 前回選択ボスが有効なら先頭に追加する。
            if (lastBoss != null)
                items.Add(new BossMenuItem { Text = $"Previous: {lastBoss.GetName()}", Row = lastBoss, IsLastBoss = true });

            items.Add(new BossMenuItem { Text = "Random", IsRandom = true });
            items.AddRange(candidates.Select(r => new BossMenuItem { Text = $"LV.{r.LV} {r.GetName()}", Row = r }));
            return items;
        }

        /// <summary>
        /// ボス選択項目の表示文字列を返す。
        /// </summary>
        private static string GetBossText(BossMenuItem item)
        {
            return item.Text ?? "";
        }

        /// <summary>
        /// 選択された項目から召喚対象ボスを決定して前回選択へ記録する。
        /// </summary>
        private static bool TrySelectBoss(BossMenuItem item, List<CardRow> candidates, out CardRow? row)
        {
            row = item.Row;

            // Randomボタンなら現在候補から抽選する。
            if (item.IsRandom)
                row = SelectRandomBoss(candidates);

            // 候補が決まらなければ選択失敗にする。
            if (row == null)
                return false;

            LastBossSelection.Record(row.id);
            return true;
        }

        /// <summary>
        /// 現在表示中の候補からランダムに1件選択する。
        /// </summary>
        private static CardRow? SelectRandomBoss(List<CardRow> candidates)
        {
            // 候補がなければ何もしない。
            if (candidates.Count == 0)
                return null;

            return candidates[Rng.Next(candidates.Count)];
        }

        /// <summary>
        /// 既存処理と同じ流れで敵キャラを生成する。
        /// </summary>
        private static void SpawnEnemies(Point point, TraitShrine shrine, List<CardRow> rows)
        {
            // ボスを生成 (リストの最初)
            UseShrine(shrine);

            // 先頭の選択候補をボスとして生成する。
            if (rows.Count > 0)
            {
                EClass._zone
                    .SpawnMob(point.GetNearestPoint(allowChara: false),
                        SpawnSetting.Boss(rows[0].id, fixedLv: shrine.owner.LV))?.PlayEffect("teleport");
            }

            // 追加選択があればモブとして生成する。
            if (rows.Count > 1)
            {
                // 選択されたモブを生成
                for (var i = 1; i < rows.Count; i++)
                {
                    // NOTE: デフォルト処理(SpawnSetting.DefenseEnemy)ではNormalのみ生成されるため、rarityをNormalに指定することでボスキャラが生成される可能性を排除する
                    var mob = EClass._zone
                        .SpawnMob(point.GetNearestPoint(allowChara: false),
                            new SpawnSetting { id = rows[i].id, fixedLv = shrine.owner.LV, rarity = Rarity.Normal });

                    // 生成できなければ次の候補へ進む。
                    if (mob != null)
                    {
                        // NOTE: Configが有効な場合のみ強制的に Normalレアリティを設定後に描画を更新する(生まれつき伝説級レアリティのモンスター対策)
                        // 設定が有効なら通常レアリティへ戻す。
                        if (Plugin.EnableForceNormalRareMob != null && Plugin.EnableForceNormalRareMob.Value)
                        {
                            mob.rarity = Rarity.Normal;
                            mob.renderer.RefreshExtra(); // 描写（足元のアイコン等）を更新
                        }

                        mob.PlayEffect("teleport");
                    }
                }
            }
            else
            {
                // ランダムなモブを生成
                var count = 3 + EClass.rnd(2);
                for (var i = 1; i < count; i++)
                {
                    EClass._zone
                        .SpawnMob(point.GetNearestPoint(allowChara: false),
                            SpawnSetting.DefenseEnemy(shrine.owner.LV))?.PlayEffect("teleport");
                }
            }
        }

        /// <summary>
        /// 祠の使用演出と消費処理を実行する。
        /// </summary>
        private static void UseShrine(TraitShrine shrine)
        {
            Msg.Say("shrine_power", shrine.owner);
            SE.Play("shrine");
            shrine.owner.PlayEffect("buff");
            shrine.owner.isOn = false;
            shrine.owner.rarity = Rarity.Normal;
            shrine.owner.renderer.RefreshExtra();
        }

        /// <summary>
        /// Zone.SpawnMob と同じ条件でスポーンリストを作成する。
        /// </summary>
        private static SpawnList CreateSpawnList(SpawnSetting setting, BiomeProfile? biome)
        {
            SpawnList spawnList;

            // 専用スポーンリストがあれば優先する。
            if (setting.idSpawnList != null)
            {
                spawnList = SpawnList.Get(setting.idSpawnList);
            }
            else
            {
                switch (EClass._zone)
                {
                    case Zone_DungeonYeek _ when EClass.rnd(5) != 0:
                        spawnList = SpawnListChara.Get("dungeon_yeek",
                            (Func<SourceChara.Row, bool>)(r => r.race == "yeek" && r.quality == 0));
                        break;
                    case Zone_DungeonDragon _ when EClass.rnd(5) != 0:
                        spawnList = SpawnListChara.Get("dungeon_dragon",
                            (Func<SourceChara.Row, bool>)(r =>
                                (r.race == "dragon" || r.race == "drake" || r.race == "wyvern" ||
                                 r.race == "lizardman" || r.race == "dinosaur") && r.quality == 0));
                        break;
                    case Zone_DungeonMino _ when EClass.rnd(5) != 0:
                        spawnList = SpawnListChara.Get("dungeon_mino",
                            (Func<SourceChara.Row, bool>)(r => r.race == "minotaur" && r.quality == 0));
                        break;
                    default:
                        // 中立スポーン条件を満たす場合は中立リストを使う。
                        if (setting.hostility == SpawnHostility.Neutral || setting.hostility != SpawnHostility.Enemy &&
                            Rand.Range(0.0f, 1f) < (double)EClass._zone.ChanceSpawnNeutral)
                        {
                            spawnList = SpawnList.Get("c_neutral");
                            break;
                        }

                        // バイオーム固有リストがあればそこから選ぶ。
                        if (biome?.spawn.chara.Count > 0)
                        {
                            spawnList = SpawnList.Get(biome.spawn.GetRandomCharaId());
                            break;
                        }

                        spawnList = SpawnList.Get(biome?.name, "chara", new CharaFilter()
                        {
                            ShouldPass = (Func<SourceChara.Row, bool>)(s =>
                            {
                                // 敵対指定のある行は通常スポーンから除外する。
                                if (s.hostility != "")
                                    return false;

                                return s.biome == biome?.name || s.biome.IsEmpty();
                            })
                        });
                        break;
                }
            }
            return spawnList;
        }
    }
}
