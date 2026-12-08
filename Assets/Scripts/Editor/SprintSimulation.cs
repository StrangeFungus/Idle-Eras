using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using IdleEras.Combat;
using IdleEras.Core;
using IdleEras.Estate;
using IdleEras.Items;
using IdleEras.Skills;
using IdleEras.UI;
using IdleEras.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IdleEras.Editor
{
    /// <summary>
    /// Editor simulation for the first-sprint loop. It writes a temp save and does not touch the real save file.
    /// </summary>
    [InitializeOnLoad]
    public static class SprintSimulation
    {
        const string RequestName = "request-sprint.txt";

        static SprintSimulation()
        {
            EditorApplication.update += PollRequest;
        }

        static void PollRequest()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", RequestName);
            if (!File.Exists(path))
                return;

            File.Delete(path);
            EditorApplication.update -= PollRequest;
            Run();
        }

        [MenuItem("Idle Eras/Run Sprint Simulation")]
        public static void Run()
        {
            var failures = new List<string>();
            var notes = new List<string>();
            string realPath = SaveSystem.SavePath;
            string before = File.Exists(realPath) ? File.ReadAllText(realPath) : null;

            if (EditorApplication.isPlaying)
            {
                failures.Add("Exit play mode before running the sprint simulation.");
                WriteReport(failures, notes);
                return;
            }

            try
            {
                StarterContentFactory.CreateAndValidate();
                MapArtSetup.Build();
                string contentReport = ReadProjectFile("Logs/batch3-content-result.txt");
                if (!contentReport.StartsWith("PASS"))
                    failures.Add("Starter content validation did not pass.");

                ContentCatalog catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/Resources/StarterCatalog.asset");
                ContentDatabase content = ContentDatabase.FromCatalog(catalog);
                if (content.GetAction("tree_normal") == null || content.GetMonster("mon_goblin") == null)
                    failures.Add("Starter catalog is missing tree_normal or mon_goblin.");

                RunChopAndBank(content, failures, notes);
                RunOffline(content, failures, notes);
                RunMasteryAndTool(content, failures, notes);
                RunFullLoop(content, failures, notes);
                RunDeath(content, failures, notes);
                RunEstate(content, failures, notes);
                RunIron(content, failures, notes);
                RunQuality(content, failures, notes);
                RunDepth(content, failures, notes);
                RunLoadout(content, failures, notes);
                RunGathering(content, failures, notes);
                RunCircuit(content, failures, notes);
                RunMap(content, failures, notes);
                RunHud(content, failures, notes);
                RunPanels(content, failures, notes);
                EnsureEstateScene(failures, notes);
                HudSceneSetup.EnsureInScenes();
                notes.Add("hud prefab in scenes");
            }
            catch (Exception ex)
            {
                failures.Add(ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace);
            }

            string after = File.Exists(realPath) ? File.ReadAllText(realPath) : null;
            if (before != after)
                failures.Add("The real save file was modified.");

            WriteReport(failures, notes);
        }

        static void RunChopAndBank(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession session = NewSession(content);
            if (!session.StartAction("tree_normal"))
                failures.Add("Could not start Normal tree.");
            session.FastForward(30);
            int logs = session.Data.GetItemQuantity(session.Data.inventory, "log_normal");
            double xp = session.Data.GetSkill(SkillIds.Woodcutting).xp;
            double mastery = MasteryXp(session.Data, SkillIds.Woodcutting, "tree_normal");
            if (logs != 10)
                failures.Add("Chop expected 10 logs, got " + logs + ".");
            if (Math.Abs(xp - 250d) > 0.001)
                failures.Add("Woodcutting XP expected 250, got " + xp + ".");
            if (Math.Abs(mastery - 250d) > 0.001)
                failures.Add("Normal mastery XP expected 250, got " + mastery + ".");

            session.Bank("log_normal", 10);
            if (session.Data.GetItemQuantity(session.Data.inventory, "log_normal") != 0)
                failures.Add("Logs remained in the inventory after banking.");
            if (session.Data.GetItemQuantity(session.Data.bank, "log_normal") != 10)
                failures.Add("Bank did not receive 10 logs.");

            string path = TempSavePath("batch4-save.json");
            SaveSystem.Save(session.Data, path);
            PlayerData loaded = SaveSystem.Load(path);
            if (loaded == null || loaded.GetItemQuantity(loaded.bank, "log_normal") != 10)
                failures.Add("Reloaded bank did not keep 10 logs.");
            if (loaded == null || Math.Abs(loaded.GetSkill(SkillIds.Woodcutting).xp - 250d) > 0.001)
                failures.Add("Reloaded Woodcutting XP was not 250.");
            notes.Add("batch4 logs=10 xp=250 bankReload=10");
        }

        static void RunOffline(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession session = NewSession(content);
            session.StartAction("tree_normal");
            session.Data.pendingOfflineSeconds = 30;
            session.ApplyPendingOffline();
            int logs = session.Data.GetItemQuantity(session.Data.inventory, "log_normal");
            if (logs != 10 || session.Data.pendingOfflineSeconds != 0)
                failures.Add("Offline 30s expected 10 logs and a cleared timer, got " + logs + ".");
            session.ApplyPendingOffline();
            if (session.Data.GetItemQuantity(session.Data.inventory, "log_normal") != 10)
                failures.Add("A second offline apply added more logs.");
            notes.Add("offline 30s=10 logs");
        }

        static void RunMasteryAndTool(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession fresh = NewSession(content);
            if (fresh.StartAction("tree_oak"))
                failures.Add("Oak started below level 15.");
            if (fresh.StartAction("bar_bronze"))
                failures.Add("Bronze bar started with no ore.");

            GameSession session = NewSession(content);
            session.Data.SetSkillXp(SkillIds.Woodcutting, SkillCurve.XpToReachLevel(15));
            ActionDefinition oak = content.GetAction("tree_oak");
            if (!session.StartAction("tree_oak"))
                failures.Add("Oak did not start at Woodcutting 15.");
            double penalized = session.EffectiveTime(oak);
            if (Math.Abs(penalized - 6d) > 0.001)
                failures.Add("Oak time at mastery 1 expected 6s, got " + penalized + ".");

            SkillProgress skill = session.Data.GetSkill(SkillIds.Woodcutting);
            double masteryTen = SkillCurve.MasteryXpToReachLevel(10);
            if (SkillCurve.MasteryLevelFromXp(SkillCurve.XpToReachLevel(2)) != 1)
                failures.Add("Skill level 2 XP should not reach mastery 2.");
            if (Math.Abs(SkillCurve.MasteryXpToReachLevel(2) - Math.Floor(SkillCurve.XpToReachLevel(2) * 1.33d)) > 0.001)
                failures.Add("Mastery level 2 should cost 1.33 times the skill XP.");
            if (SkillCurve.MasteryLevelFromXp(masteryTen) != 10)
                failures.Add("Mastery XP for level 10 did not reach mastery 10.");
            skill.mastery.Add(new MasteryProgress
            {
                actionId = "tree_oak",
                xp = masteryTen,
                level = SkillCurve.MasteryLevelFromXp(masteryTen)
            });
            double cleared = session.EffectiveTime(oak);
            if (Math.Abs(cleared - 4d) > 0.001)
                failures.Add("Oak time at mastery 10 expected 4s, got " + cleared + ".");

            GameSession tool = NewSession(content);
            tool.Data.SetItemQuantity(tool.Data.inventory, "tool_bronze_axe", 1);
            if (!tool.EquipFromInventory("tool_bronze_axe"))
                failures.Add("Could not equip the bronze axe.");
            double withAxe = tool.EffectiveTime(content.GetAction("tree_normal"));
            if (Math.Abs(withAxe - (3d / 1.05d)) > 0.0001)
                failures.Add("Axe speed expected 3/1.05, got " + withAxe + ".");
            if (tool.EquippedItemId(SkillIds.Woodcutting) != "tool_bronze_axe")
                failures.Add("Woodcutting gearset did not keep the axe.");
            notes.Add("mastery penalty 6s to 4s, axe 3/1.05, mastery xp 1.33x");
        }

        static void RunFullLoop(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession session = NewSession(content);
            session.StartAction("tree_normal");
            session.FastForward(30);
            session.StartAction("ore_copper");
            session.FastForward(96);
            if (session.Data.GetSkill(SkillIds.Mining).level < 10)
                failures.Add("Mining did not reach level 10 from copper.");
            if (!session.StartAction("ore_tin"))
                failures.Add("Tin did not start at Mining 10.");
            session.FastForward(60);
            int tin = session.Data.GetItemQuantity(session.Data.inventory, "tin_ore");
            int copper = session.Data.GetItemQuantity(session.Data.inventory, "copper_ore");
            if (tin < 10 || copper < 10)
                failures.Add("Need at least 10 copper and 10 tin, got " + copper + " and " + tin + ".");

            session.StartAction("bar_bronze");
            session.FastForward(30);
            int bars = session.Data.GetItemQuantity(session.Data.inventory, "bar_bronze");
            if (bars != 10)
                failures.Add("Expected 10 bronze bars, got " + bars + ".");

            session.StartAction("tool_bronze_axe");
            session.FastForward(3);
            session.StartAction("tool_bronze_pick");
            session.FastForward(3);
            if (session.Data.GetItemQuantity(session.Data.inventory, "tool_bronze_axe") != 1)
                failures.Add("Bronze axe was not smithed.");
            if (session.Data.GetItemQuantity(session.Data.inventory, "tool_bronze_pick") != 1)
                failures.Add("Bronze pickaxe was not smithed.");

            session.StartAction("fish_shrimp");
            session.FastForward(24);
            session.StartAction("food_shrimp");
            session.FastForward(24);
            int cooked = session.Data.GetItemQuantity(session.Data.inventory, "food_shrimp");
            if (session.Data.GetItemQuantity(session.Data.inventory, "shrimp") != 0 || cooked < 8)
                failures.Add("Cooking did not turn the shrimp into at least 8 meals. Cooked=" + cooked + ".");

            session.StartCombat("mon_chicken");
            session.FastForward(30);
            if (!string.IsNullOrEmpty(session.Data.activeMonsterId))
                failures.Add("Chicken fight did not end.");
            int beforeGoblin = session.Data.GetItemQuantity(session.Data.inventory, "food_shrimp");
            session.StartCombat("mon_goblin");
            session.FastForward(30);
            int afterGoblin = session.Data.GetItemQuantity(session.Data.inventory, "food_shrimp");
            if (!string.IsNullOrEmpty(session.Data.activeMonsterId))
                failures.Add("Goblin fight did not end.");
            if (session.Data.playerHp <= 0 || session.Data.deathPile.Count > 0)
                failures.Add("Goblin fight killed the player.");
            if (afterGoblin >= beforeGoblin)
                failures.Add("Auto-eat did not consume cooked shrimp.");
            if (session.Data.GetSkill(SkillIds.Melee).xp < 35d)
                failures.Add("Melee XP was below chicken + goblin.");

            session.EquipFromInventory("tool_bronze_axe");
            session.EquipFromInventory("tool_bronze_pick");
            session.BankAll();
            string path = TempSavePath("batch5-save.json");
            SaveSystem.Save(session.Data, path);
            PlayerData loaded = SaveSystem.Load(path);
            if (loaded == null)
            {
                failures.Add("Full loop save did not load.");
                return;
            }

            if (loaded.GetItemQuantity(loaded.bank, "log_normal") != 10)
                failures.Add("Reloaded bank lost the logs.");
            if (loaded.GetItemQuantity(loaded.bank, "bar_bronze") != 8)
                failures.Add("Reloaded bank expected 8 bronze bars.");
            if (loaded.GetSkill(SkillIds.Woodcutting).xp != 250d)
                failures.Add("Reloaded Woodcutting XP changed.");
            if (loaded.GetSkill(SkillIds.Melee).xp < 35d)
                failures.Add("Reloaded Melee XP was lost.");
            if (Equipped(loaded, SkillIds.Woodcutting) != "tool_bronze_axe")
                failures.Add("Reloaded Woodcutting gearset lost the axe.");
            if (Equipped(loaded, SkillIds.Mining) != "tool_bronze_pick")
                failures.Add("Reloaded Mining gearset lost the pickaxe.");
            if (MasteryXp(loaded, SkillIds.Woodcutting, "tree_normal") != 250d)
                failures.Add("Reloaded mastery XP was lost.");
            notes.Add("loop chop-smelt-smith-eat-bank reload ok, food " + beforeGoblin + " to " + afterGoblin);
        }

        static void RunDeath(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession session = NewSession(content);
            session.Data.SetItemQuantity(session.Data.inventory, "tool_bronze_pick", 1);
            session.EquipFromInventory("tool_bronze_pick");
            session.Data.SetItemQuantity(session.Data.bank, "copper_ore", 5);
            string[] carried =
            {
                "pet_goblin", "pearl", "tool_bronze_axe", "bar_bronze", "iron_ore",
                "log_oak", "tin_ore", "log_normal", "feathers"
            };
            for (int i = 0; i < carried.Length; i++)
                session.Data.SetItemQuantity(session.Data.inventory, carried[i], 1);

            session.StartCombat("mon_goblin");
            session.FastForward(60);
            if (session.Data.deathPile.Count != 3)
                failures.Add("Death expected 3 dropped stacks, got " + session.Data.deathPile.Count + ".");
            if (session.Data.GetItemQuantity(session.Data.inventory, "pet_goblin") != 1)
                failures.Add("Death dropped the goblin pet.");
            if (session.Data.GetItemQuantity(session.Data.inventory, "feathers") != 0)
                failures.Add("Feathers should have been dropped.");
            if (session.Data.GetItemQuantity(session.Data.inventory, "log_oak") != 1)
                failures.Add("Oak logs should have been kept.");
            if (session.Data.GetItemQuantity(session.Data.bank, "copper_ore") != 5)
                failures.Add("Death touched the bank.");
            if (Equipped(session.Data, SkillIds.Mining) != "tool_bronze_pick")
                failures.Add("Death removed the equipped pickaxe.");
            if (session.Data.playerHp != CombatRules.MaxHp(session.Data))
                failures.Add("Death did not restore HP.");

            if (!DeathRules.TryRecover(session.Data, DateTime.UtcNow))
                failures.Add("Recovery failed inside the 3 hour window.");
            if (session.Data.GetItemQuantity(session.Data.inventory, "feathers") != 1)
                failures.Add("Recovery did not return feathers.");

            GameSession expired = NewSession(content);
            expired.Data.SetItemQuantity(expired.Data.inventory, "feathers", 8);
            expired.StartCombat("mon_goblin");
            expired.FastForward(60);
            expired.Data.deathPileExpiresUtc = DateTime.UtcNow.AddHours(-1).ToString("o");
            if (!DeathRules.ExpireIfNeeded(expired.Data, DateTime.UtcNow))
                failures.Add("Expired death pile was not cleared.");
            if (expired.Data.deathPile.Count != 0)
                failures.Add("Expired pile still has items.");
            notes.Add("death kept 6, recovered, then expired");
        }

        static void RunEstate(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession world = StockSmith(content);
            world.Data.stationMode = 0;
            world.StartAction("bar_bronze");
            world.FastForward(60);
            int worldBars = world.Data.GetItemQuantity(world.Data.inventory, "bar_bronze");
            if (worldBars != 30)
                failures.Add("World furnace expected 30 bronze bars, got " + worldBars + ".");

            GameSession estate = StockSmith(content);
            if (!estate.TryUpgradeFurnace(out string error))
                failures.Add("Furnace upgrade failed: " + error);
            if (estate.Data.estateFurnaceLevel != 1)
                failures.Add("Furnace level was not 1.");
            if (estate.Data.GetItemQuantity(estate.Data.inventory, "log_normal") != 30)
                failures.Add("Upgrade did not spend 10 logs.");
            if (estate.Data.GetItemQuantity(estate.Data.inventory, "bar_bronze") != 8)
                failures.Add("Upgrade did not spend 2 bronze bars.");
            if (Math.Abs(estate.Data.GetSkill(SkillIds.Construction).xp - 25d) > 0.001)
                failures.Add("Upgrade did not grant 25 Construction XP.");

            estate.Data.stationMode = 1;
            double worldTime = world.EffectiveTime(content.GetAction("bar_bronze"));
            double estateTime = estate.EffectiveTime(content.GetAction("bar_bronze"));
            if (!(estateTime < worldTime))
                failures.Add("Estate smelt was not faster than the world station.");

            estate.StartAction("bar_bronze");
            estate.FastForward(60);
            int gained = estate.Data.GetItemQuantity(estate.Data.inventory, "bar_bronze") - 8;
            if (gained <= 20)
                failures.Add("Estate smelt gained " + gained + " bars, world gained 20.");

            string path = TempSavePath("batch7-save.json");
            SaveSystem.Save(estate.Data, path);
            PlayerData loaded = SaveSystem.Load(path);
            if (loaded == null || loaded.estateFurnaceLevel != 1)
                failures.Add("Furnace level did not survive reload.");
            notes.Add("estate bars gained " + gained + " vs world 20");
        }

        static void RunIron(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession session = NewSession(content);
            session.Data.SetSkillXp(SkillIds.Mining, SkillCurve.XpToReachLevel(15));
            session.Data.SetSkillXp(SkillIds.Blacksmithing, SkillCurve.XpToReachLevel(15));
            if (!session.StartAction("ore_iron"))
                failures.Add("Iron ore did not start at Mining 15.");
            if (Math.Abs(session.EffectiveTime(content.GetAction("ore_iron")) - 6d) > 0.001)
                failures.Add("Iron ore time expected 6s before mastery.");
            session.FastForward(6);
            if (session.Data.GetItemQuantity(session.Data.inventory, "iron_ore") < 1)
                failures.Add("Iron ore was not mined.");
            if (!session.StartAction("bar_iron"))
                failures.Add("Iron bar did not start at Blacksmithing 15.");
            session.FastForward(6);
            if (session.Data.GetItemQuantity(session.Data.inventory, "bar_iron") < 1)
                failures.Add("Iron bar was not smelted.");
            notes.Add("iron ore and bar smelted");
        }

        static void RunQuality(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession session = NewSession(content);
            session.Data.SetItemQuantity(session.Data.inventory, "bar_bronze", 8);
            session.StartAction("tool_bronze_axe");
            session.FastForward(24);
            int axes = session.Data.GetItemQuantity(session.Data.inventory, "tool_bronze_axe");
            if (axes != 8)
                failures.Add("Smithing expected 8 bronze axes, got " + axes + ".");

            bool sawOther = false;
            int fine = 0;
            for (int i = 0; i < session.Data.inventory.Count; i++)
            {
                ItemStack stack = session.Data.inventory[i];
                if (stack == null || stack.itemId != "tool_bronze_axe")
                    continue;
                if (stack.quality != (int)ItemQuality.Normal)
                    sawOther = true;
                if (stack.quality == (int)ItemQuality.Fine)
                    fine += stack.quantity;
                string shown = QualityRules.DisplayName("Bronze axe", stack.quality, stack.refinement);
                if (stack.quality == (int)ItemQuality.Normal && shown != "Bronze axe")
                    failures.Add("Normal axe display changed: " + shown);
                if (stack.quality == (int)ItemQuality.Fine && shown != "Bronze axe (Fine)")
                    failures.Add("Fine axe display was " + shown);
            }

            if (!sawOther)
                failures.Add("Eight axes at mastery 1 were all Normal.");

            GameSession speed = NewSession(content);
            speed.Data.AddStack(speed.Data.inventory, "tool_bronze_axe", 1, (int)ItemQuality.Normal, 0);
            speed.EquipFromInventory("tool_bronze_axe", (int)ItemQuality.Normal);
            double normalTime = speed.EffectiveTime(content.GetAction("tree_normal"));
            speed.Data.AddStack(speed.Data.inventory, "tool_bronze_axe", 1, (int)ItemQuality.Fine, 0);
            speed.EquipFromInventory("tool_bronze_axe", (int)ItemQuality.Fine);
            double fineTime = speed.EffectiveTime(content.GetAction("tree_normal"));
            if (!(fineTime < normalTime))
                failures.Add("Fine axe was not faster than Normal. Normal " + normalTime + " Fine " + fineTime + ".");
            if (Math.Abs(normalTime - 3d / 1.05d) > 0.001)
                failures.Add("Normal axe time drifted from 3/1.05, got " + normalTime + ".");

            string path = TempSavePath("batch10-save.json");
            SaveSystem.Save(speed.Data, path);
            PlayerData loaded = SaveSystem.Load(path);
            GearsetSave gear = loaded != null ? loaded.GetGearset(SkillIds.Woodcutting) : null;
            int savedQuality = -1;
            if (gear != null && gear.slots != null)
            {
                for (int i = 0; i < gear.slots.Count; i++)
                {
                    if (gear.slots[i].slotId == GameSession.ToolSlotId)
                        savedQuality = gear.slots[i].quality;
                }
            }

            if (savedQuality != (int)ItemQuality.Fine)
                failures.Add("Reloaded axe quality was " + savedQuality + ".");
            notes.Add("quality roll fine=" + fine + " of " + axes + ", fine axe faster, reload kept Fine");
        }

        static void RunDepth(ContentDatabase content, List<string> failures, List<string> notes)
        {
            if (content.GetQuest("oakshade_timber") == null)
                failures.Add("Oakshade Timber was not in the catalog.");

            GameSession quest = NewSession(content);
            if (quest.Data.recoveryCreatureName != "Pip")
                failures.Add("New character recovery creature was " + quest.Data.recoveryCreatureName + ".");
            if (!quest.TryAcceptQuest("oakshade_timber", out _))
                failures.Add("Could not accept Oakshade Timber.");
            if (quest.TryTurnInQuest("oakshade_timber", out _))
                failures.Add("Quest turned in without logs.");
            quest.Data.SetItemQuantity(quest.Data.inventory, "log_normal", 5);
            if (!quest.TryTurnInQuest("oakshade_timber", out _))
                failures.Add("Quest did not turn in with 5 logs.");
            if (quest.Data.GetItemQuantity(quest.Data.inventory, "log_normal") != 0)
                failures.Add("Quest did not take the logs.");
            if (quest.Data.GetItemQuantity(quest.Data.inventory, "coins") != 20)
                failures.Add("Quest did not pay 20 coins.");
            if (quest.Data.GetSkill(SkillIds.Woodcutting).xp < 100d)
                failures.Add("Quest did not grant Woodcutting XP.");
            if (quest.Data.badges == null || !quest.Data.badges.Contains("Oakshade Timber"))
                failures.Add("Oakshade Timber did not grant its achievement.");

            GameSession refine = NewSession(content);
            refine.Data.AddStack(refine.Data.inventory, "tool_bronze_axe", 1, (int)ItemQuality.Normal, 0);
            refine.Data.SetItemQuantity(refine.Data.inventory, "bar_bronze", 12);
            int successes = 0;
            for (int i = 0; i < 6; i++)
            {
                if (refine.TryRefine("tool_bronze_axe", (int)ItemQuality.Normal, out _))
                    successes++;
            }

            ItemStack axe = null;
            for (int i = 0; i < refine.Data.inventory.Count; i++)
            {
                if (refine.Data.inventory[i] != null && refine.Data.inventory[i].itemId == "tool_bronze_axe")
                    axe = refine.Data.inventory[i];
            }

            if (axe == null)
                failures.Add("Axe disappeared during refinement.");
            else
            {
                axe.damaged = true;
                axe.refineFailures = 3;
                if (refine.TryRefine("tool_bronze_axe", (int)ItemQuality.Normal, out _))
                    failures.Add("Damaged axe refined.");
                int kept = axe.refinement;
                if (!refine.TryRepair("tool_bronze_axe", (int)ItemQuality.Normal, out _))
                    failures.Add("Damaged axe did not repair.");
                if (axe.damaged || axe.refinement != kept)
                    failures.Add("Repair did not keep refinement " + kept + ".");
            }

            if (refine.Data.GetItemQuantity(refine.Data.inventory, "bar_bronze") >= 12)
                failures.Add("Refinement did not spend bronze bars.");

            GameSession drop = NewSession(content);
            drop.Data.SetItemQuantity(drop.Data.inventory, "log_normal", 2);
            var root = new GameObject("DropTest");
            try
            {
                var hud = root.AddComponent<HudController>();
                hud.Show(drop);
                Transform canvas = root.transform.Find("HudCanvas");
                ItemContext row = FindDeep(canvas, "Item_log_normal").GetComponent<ItemContext>();
                row.OpenMenu();
                Button dropButton = FindButton(canvas, "Drop_log_normal");
                if (dropButton == null)
                    failures.Add("Drop button is missing.");
                else
                {
                    dropButton.onClick.Invoke();
                    if (drop.Data.GetItemQuantity(drop.Data.inventory, "log_normal") != 2)
                        failures.Add("The first Drop destroyed the logs.");
                    if (drop.Messages.Count == 0 || drop.Messages[drop.Messages.Count - 1].IndexOf("confirm", System.StringComparison.OrdinalIgnoreCase) < 0)
                        failures.Add("Drop did not ask for confirmation.");
                    row.OpenMenu();
                    dropButton = FindButton(canvas, "Drop_log_normal");
                    dropButton.onClick.Invoke();
                    if (drop.Data.GetItemQuantity(drop.Data.inventory, "log_normal") != 0)
                        failures.Add("Confirmed drop did not remove the logs.");
                }

                Button quests = FindButton(canvas, "Quests");
                if (quests != null)
                    quests.onClick.Invoke();
                if (!TextContains(FindDeep(canvas, "QuestsPage"), "Oakshade Timber"))
                    failures.Add("Quests page did not list Oakshade Timber.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            int chickenChance = CombatRules.HitChance(1, 1);
            int goblinChance = CombatRules.HitChance(1, 2);
            if (chickenChance < 25 || chickenChance > 95 || goblinChance >= chickenChance)
                failures.Add("Hit chance left the 25-95 band or ignored goblin defence.");

            notes.Add("quest, refine successes " + successes + ", drop confirm, hit " + chickenChance + "/" + goblinChance);
        }

        static void RunLoadout(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession session = NewSession(content);
            session.Data.AddStack(session.Data.inventory, "tool_bronze_axe", 1, (int)ItemQuality.Normal, 0);
            session.Data.SetItemQuantity(session.Data.inventory, "relic_copper", 1);
            if (!session.TrySocket("tool_bronze_axe", (int)ItemQuality.Normal, "relic_copper", out _))
                failures.Add("Could not socket the copper relic.");
            if (session.Data.GetItemQuantity(session.Data.inventory, "relic_copper") != 0)
                failures.Add("Socket did not consume the relic.");
            session.EquipFromInventory("tool_bronze_axe", (int)ItemQuality.Normal);
            double withRelic = session.EffectiveTime(content.GetAction("tree_normal"));
            double expected = 3d / 1.07d;
            if (System.Math.Abs(withRelic - expected) > 0.001)
                failures.Add("Socketed axe time expected 3/1.07, got " + withRelic + ".");

            session.Data.SetItemQuantity(session.Data.inventory, "log_normal", 2);
            session.SetLocked("log_normal", (int)ItemQuality.Normal, true);
            if (session.DropStack("log_normal", (int)ItemQuality.Normal))
                failures.Add("A locked stack was dropped.");
            if (session.Data.GetItemQuantity(session.Data.inventory, "log_normal") != 2)
                failures.Add("Lock did not keep the logs.");

            session.Data.SetItemQuantity(session.Data.inventory, "potion_attack", 3);
            session.StartCombat("mon_chicken");
            session.FastForward(3);
            if (session.Data.GetItemQuantity(session.Data.inventory, "potion_attack") != 2)
                failures.Add("Auto-drink did not use one dose.");
            if (session.Data.attackPotionRounds <= 0)
                failures.Add("Attack potion did not stay active after the swing.");

            notes.Add("socket 3/1.07, lock held, potion dose used");
        }

        static void RunGathering(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession field = NewSession(content);
            field.EnterLocation("millbrook", out _);
            if (!field.StartAction("forage_berries"))
                failures.Add("Could not gather wild berries.");
            field.FastForward(3);
            if (field.Data.GetItemQuantity(field.Data.inventory, "wild_berries") != 1)
                failures.Add("Wild berries did not yield a berry.");
            if (field.Data.GetSkill(SkillIds.Foraging).xp < 12d)
                failures.Add("Foraging did not grant 12 XP.");
            if (field.StartAction("forage_fiber"))
                failures.Add("Rough fiber started below level 3.");
            if (!field.StartAction("beast_rabbit"))
                failures.Add("Could not track a field rabbit.");
            field.FastForward(3);
            if (field.Data.GetItemQuantity(field.Data.inventory, "rabbit_meat") != 1)
                failures.Add("Field rabbit did not yield meat.");
            if (field.Data.GetSkill(SkillIds.Beastmastery).xp < 12d)
                failures.Add("Beastmastery did not grant 12 XP.");
            if (field.StartAction("tend_chickens"))
                failures.Add("Chicken care started away from the estate.");

            GameSession home = NewSession(content);
            home.Data.stationMode = 1;
            if (home.PlantCrop("potato"))
                failures.Add("Planted a potato with no seed.");
            home.Data.SetItemQuantity(home.Data.inventory, "potato_seed", 1);
            if (!home.PlantCrop("potato"))
                failures.Add("Could not plant a potato.");
            if (home.Data.GetItemQuantity(home.Data.inventory, "potato_seed") != 0)
                failures.Add("Planting did not take the potato seed.");
            if (home.StartAction("farm_potato"))
                failures.Add("Harvest started before the potato was ready.");
            home.Data.plotReadyUtc = DateTime.UtcNow.AddMinutes(-1).ToString("o");
            if (!home.StartAction("farm_potato"))
                failures.Add("Could not harvest a ready potato.");
            home.FastForward(3);
            if (home.Data.GetItemQuantity(home.Data.inventory, "potato") != 1)
                failures.Add("Harvest did not yield a potato.");
            if (home.Data.GetSkill(SkillIds.Farming).xp < 20d)
                failures.Add("Harvest did not grant 20 Farming XP.");
            if (!string.IsNullOrEmpty(home.Data.plotCropId))
                failures.Add("Harvest left the allotment planted.");
            if (!home.StartAction("tend_chickens"))
                failures.Add("Could not tend the chickens.");
            home.FastForward(3);
            if (home.Data.GetItemQuantity(home.Data.inventory, "eggs") != 1)
                failures.Add("Tending chickens did not yield an egg.");
            if (home.Data.GetSkill(SkillIds.Husbandry).xp < 15d)
                failures.Add("Husbandry did not grant 15 XP.");

            EventSystem existing = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            var root = new GameObject("GatherTest");
            try
            {
                var hud = root.AddComponent<HudController>();
                field.EnterLocation("millbrook", out _);
                hud.Show(field);
                Transform canvas = root.transform.Find("HudCanvas");
                OpenHexSkill(canvas, "Foraging");
                if (FindButton(canvas, "Wild berries") == null)
                    failures.Add("Millbrook is missing forage or rabbit.");
                OpenHexSkill(canvas, "Beastmastery");
                if (FindButton(canvas, "Field rabbit") == null)
                    failures.Add("Millbrook is missing forage or rabbit.");
                if (FindButton(canvas, "Plant potato") == null || FindButton(canvas, "Tend chickens") == null)
                    failures.Add("Estate page is missing the allotment or the chicken pen.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                if (existing == null)
                {
                    EventSystem created = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
                    if (created != null)
                        UnityEngine.Object.DestroyImmediate(created.gameObject);
                }
            }

            notes.Add("gathering berries rabbit potato eggs");
        }

        static void RunCircuit(ContentDatabase content, List<string> failures, List<string> notes)
        {
            if (content.Locations.Count != 4 || content.GetLocation("millbrook") == null || content.GetLocation("hillfort") == null)
                failures.Add("Starter map is missing the four settlements.");
            if (content.GetQuest("rivers_bounty") == null || content.GetQuest("bandits_of_hillfort") == null)
                failures.Add("Starter quest line is missing.");

            GameSession session = NewSession(content);
            if (session.TryTurnInQuest("millbrook_guide", out _))
                failures.Add("The Millbrook Guide turned in before it was accepted.");
            session.TryAcceptQuest("millbrook_guide", out _);
            if (session.TryTurnInQuest("millbrook_guide", out string early) || early.IndexOf("Visit", System.StringComparison.OrdinalIgnoreCase) < 0)
                failures.Add("The Millbrook Guide should wait for a visit. Got: " + early);

            EventSystem existing = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            var root = new GameObject("CircuitTest");
            try
            {
                var hud = root.AddComponent<HudController>();
                hud.Show(session);
                Transform canvas = root.transform.Find("HudCanvas");
                if (canvas == null)
                {
                    failures.Add("Circuit HUD was not created.");
                    return;
                }

                if (FindButton(canvas, "Millbrook") == null || FindButton(canvas, "Oakshade") == null
                    || FindButton(canvas, "Riverwatch") == null || FindButton(canvas, "Hillfort") == null)
                {
                    failures.Add("Map did not list the four settlements.");
                    return;
                }

                FindButton(canvas, "Millbrook").onClick.Invoke();
                if (!TextContains(FindDeep(canvas, "MapPlaceholder"), "Grasslands"))
                    failures.Add("Millbrook did not show the Grasslands.");
                OpenHexSkill(canvas, "Woodcutting");
                if (FindButton(canvas, "Normal") == null)
                    failures.Add("Millbrook did not offer trees and chickens.");
                OpenHexSkill(canvas, "Melee");
                if (FindButton(canvas, "Fight Chicken") == null)
                    failures.Add("Millbrook did not offer trees and chickens.");
                if (session.Data.GetItemQuantity(session.Data.inventory, "tool_bronze_axe") != 0)
                    failures.Add("The guide paid out before the turn-in.");

                FindButton(canvas, "Quests").onClick.Invoke();
                if (!TextContains(FindDeep(canvas, "QuestsPage"), "Visit Millbrook"))
                    failures.Add("The quest page did not ask for a visit to Millbrook.");

                Button turnIn = FindButton(canvas, "Turn in The Millbrook Guide");
                if (turnIn == null)
                {
                    failures.Add("Quest page is missing the Millbrook turn-in.");
                    return;
                }

                turnIn.onClick.Invoke();
                if (!session.QuestDone("millbrook_guide"))
                    failures.Add("The Millbrook Guide did not complete after the visit.");
                if (session.Data.GetItemQuantity(session.Data.inventory, "tool_bronze_axe") != 1
                    || session.Data.GetItemQuantity(session.Data.inventory, "relic_copper") != 1)
                    failures.Add("The guide should hand over a bronze axe and a copper relic.");

                FindButton(canvas, "All settlements").onClick.Invoke();
                if (FindButton(canvas, "Millbrook") == null)
                    failures.Add("All settlements did not return to the town list.");
                FindButton(canvas, "Oakshade").onClick.Invoke();
                OpenHexSkill(canvas, "Woodcutting");
                if (FindButton(canvas, "Oak") == null)
                    failures.Add("Oakshade did not offer oaks.");
                FindButton(canvas, "All settlements").onClick.Invoke();
                FindButton(canvas, "Riverwatch").onClick.Invoke();
                OpenHexSkill(canvas, "Fishing");
                if (FindButton(canvas, "Shrimp") == null)
                    failures.Add("Riverwatch did not offer shrimp.");
                FindButton(canvas, "All settlements").onClick.Invoke();
                FindButton(canvas, "Hillfort").onClick.Invoke();
                OpenHexSkill(canvas, "Mining");
                if (FindButton(canvas, "Copper") == null)
                    failures.Add("Hillfort did not offer copper and goblins.");
                OpenHexSkill(canvas, "Melee");
                if (FindButton(canvas, "Fight Goblin") == null)
                    failures.Add("Hillfort did not offer copper and goblins.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                if (existing == null)
                {
                    EventSystem created = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
                    if (created != null)
                        UnityEngine.Object.DestroyImmediate(created.gameObject);
                }
            }

            session.Data.SetItemQuantity(session.Data.inventory, "shrimp", 8);
            session.TryAcceptQuest("rivers_bounty", out _);
            if (!session.TryTurnInQuest("rivers_bounty", out _))
                failures.Add("River's Bounty did not accept 8 shrimp.");
            if (session.Data.GetItemQuantity(session.Data.inventory, "shrimp") != 0)
                failures.Add("River's Bounty did not take the shrimp.");
            if (session.Data.GetSkill(SkillIds.Fishing).xp < 80)
                failures.Add("River's Bounty did not grant fishing XP.");

            session.Data.SetItemQuantity(session.Data.inventory, "copper_ore", 10);
            session.TryAcceptQuest("highpeak_vein", out _);
            if (!session.TryTurnInQuest("highpeak_vein", out _))
                failures.Add("Highpeak Vein did not accept 10 copper ore.");
            if (session.Data.GetSkill(SkillIds.Mining).xp < 80)
                failures.Add("Highpeak Vein did not grant mining XP.");

            session.Data.playerHp = 999;
            for (int i = 0; i < 3; i++)
            {
                session.StartCombat("mon_goblin");
                session.Data.playerHp = 999;
                session.FastForward(90);
            }

            if (session.KillCount("mon_goblin") < 3)
                failures.Add("Three goblin fights did not record 3 kills. Got " + session.KillCount("mon_goblin") + ".");
            session.TryAcceptQuest("bandits_of_hillfort", out _);
            if (!session.TryTurnInQuest("bandits_of_hillfort", out _))
                failures.Add("Bandits of Hillfort did not complete.");
            if (!session.Data.badges.Contains("The Millbrook Guide") || !session.Data.badges.Contains("Bandits of Hillfort")
                || !session.Data.badges.Contains("River's Bounty") || !session.Data.badges.Contains("Highpeak Vein"))
                failures.Add("The trip did not fill the achievement badges.");

            notes.Add("towns Millbrook Oakshade Riverwatch Hillfort; guide axe+relic; shrimp 8; copper 10; goblins 3");
        }

        static void RunMap(ContentDatabase content, List<string> failures, List<string> notes)
        {
            WorldHexMap map = WorldHexMap.Active != null
                ? WorldHexMap.Active
                : AssetDatabase.LoadAssetAtPath<WorldHexMap>("Assets/Resources/WorldHexMap.asset");
            if (map == null || map.GetLayer("present") == null || map.GetLayer("past") == null || map.GetLayer("feywild") == null)
            {
                failures.Add("World hex map is missing Present, Past, or Feywild.");
                return;
            }

            HexLayerData present = map.GetLayer("present");
            if (present.biomeIndex == null || present.biomeIndex.Length != HexCoord.Columns * HexCoord.Rows)
            {
                MapArtSetup.Build();
                map = WorldHexMap.Active != null
                    ? WorldHexMap.Active
                    : AssetDatabase.LoadAssetAtPath<WorldHexMap>("Assets/Resources/WorldHexMap.asset");
                present = map != null ? map.GetLayer("present") : null;
            }

            if (present == null || present.biomeIndex == null || present.biomeIndex.Length != HexCoord.Columns * HexCoord.Rows)
            {
                failures.Add("Present grid should be " + HexCoord.Columns + " by " + HexCoord.Rows + ".");
                return;
            }
            if (present.texture == null || present.texture.wrapMode != TextureWrapMode.Repeat)
                failures.Add("Present map texture should wrap.");

            int grass = 0;
            int blocked = 0;
            if (HexCoord.Columns < 400 || HexCoord.Rows < 200)
                failures.Add("Zoomed-out hexes should be at least 20 times smaller than the old 20 by 10 grid.");
            for (int i = 0; i < present.biomeIndex.Length; i++)
            {
                if (map.BiomeAt(present, i % HexCoord.Columns, i / HexCoord.Columns) == "grasslands")
                    grass++;
                if (present.locks[i] != BiomeLedger.LockNone)
                    blocked++;
            }

            if (grass < 1)
                failures.Add("Present map sampled no grasslands.");
            if (!BiomeLedger.CanEnter(BiomeLedger.LockNone) || BiomeLedger.CanEnter(BiomeLedger.LockVoid)
                || BiomeLedger.CanEnter(BiomeLedger.LockSealed) || BiomeLedger.CanEnter(BiomeLedger.LockImpassable))
                failures.Add("Void, sealed, and impassable hexes must refuse entry.");

            LocationDefinition millbrook = content.GetLocation("millbrook");
            LocationDefinition oakshade = content.GetLocation("oakshade");
            LocationDefinition riverwatch = content.GetLocation("riverwatch");
            LocationDefinition hillfort = content.GetLocation("hillfort");
            if (millbrook == null || !millbrook.placedOnMap || map.BiomeAt(present, millbrook.hexColumn, millbrook.hexRow) != "grasslands")
                failures.Add("Millbrook should sit on a grasslands hex.");
            if (oakshade == null || map.BiomeAt(present, oakshade.hexColumn, oakshade.hexRow) != "temperate_forests")
                failures.Add("Oakshade should sit on a temperate forest hex.");
            if (riverwatch == null || !riverwatch.placedOnMap || !IsRiverTown(map, present, riverwatch))
                failures.Add("Riverwatch should sit on riverlands or a river bank.");
            if (hillfort == null || map.BiomeAt(present, hillfort.hexColumn, hillfort.hexRow) != "hills")
                failures.Add("Hillfort should sit on a hills hex.");

            if (millbrook != null && present.texture != null)
            {
                Vector2 center = HexCoord.Center(millbrook.hexColumn, millbrook.hexRow, present.texture.width, present.texture.height);
                HexCoord.Nearest(center.x, center.y, present.texture.width, present.texture.height, out int column, out int row);
                if (column != millbrook.hexColumn || row != millbrook.hexRow)
                    failures.Add("Hex lookup did not return the clicked cell.");
            }

            if (HexCoord.Mod(-1, HexCoord.Columns) != HexCoord.Columns - 1)
                failures.Add("Hex columns should wrap from the left edge to the right edge.");

            EventSystem existing = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            var root = new GameObject("MapTest");
            try
            {
                var hud = root.AddComponent<HudController>();
                GameSession session = NewSession(content);
                hud.Show(session);
                Transform canvas = root.transform.Find("HudCanvas");
                Transform world = canvas != null ? FindDeep(canvas, "WorldMap") : null;
                MapBoard board = world != null ? world.GetComponent<MapBoard>() : null;
                if (board == null)
                {
                    failures.Add("The map page has no pannable map.");
                    return;
                }

                board.ShowLayer("past");
                if (board.LayerId != "past")
                    failures.Add("Past layer did not open.");
                board.ShowLayer("feywild");
                if (board.LayerId != "feywild")
                    failures.Add("Feywild layer did not open.");
                board.ShowLayer("present");
                board.ActivateMarker("millbrook");
                if (session.Data.currentLocationId != "millbrook")
                    failures.Add("Clicking the Millbrook marker did not travel there.");
                if (!TextContains(FindDeep(canvas, "MapPlaceholder"), "Grasslands"))
                    failures.Add("The hex readout did not name the Grasslands.");
                if (!TextContains(FindDeep(canvas, "MapPlaceholder"), "Open. No lock."))
                    failures.Add("An open hex should say it has no lock.");
                if (session.Data.mapLayerId != "present" || session.Data.hexColumn != millbrook.hexColumn || session.Data.hexRow != millbrook.hexRow)
                    failures.Add("A new character should spawn on Millbrook's Present hex.");
                int[] columns = new int[6];
                int[] rows = new int[6];
                HexCoord.NeighborColumns(millbrook.hexColumn, millbrook.hexRow, columns);
                HexCoord.NeighborRows(millbrook.hexColumn, millbrook.hexRow, rows);
                int stepColumn = -1;
                int stepRow = -1;
                for (int i = 0; i < 6; i++)
                {
                    if (BiomeLedger.CanEnter(map.LockAt(present, columns[i], rows[i])))
                    {
                        stepColumn = columns[i];
                        stepRow = rows[i];
                        break;
                    }
                }

                if (stepColumn < 0 || !session.TravelToHex(stepColumn, stepRow))
                    failures.Add("Could not travel to a neighboring hex.");
                else if (session.Data.hexColumn != stepColumn || session.Data.hexRow != stepRow)
                    failures.Add("Travel did not move the player hex.");
                int stayedColumn = session.Data.hexColumn;
                int stayedRow = session.Data.hexRow;
                bool farHex = stayedColumn != 0 || stayedRow != 0;
                if (farHex && !HexCoord.IsNeighbor(stayedColumn, stayedRow, 0, 0) && session.TravelToHex(0, 0))
                    failures.Add("Travel across the map should take more than one step.");
                if (session.Data.hexColumn != stayedColumn || session.Data.hexRow != stayedRow)
                    failures.Add("A refused trip should leave the player in place.");
                if (session.ExploreHere() < 1)
                    failures.Add("Exploring a hex found nothing.");
                if (session.Data.hexFinds == null || session.Data.hexFinds.Count < 1)
                    failures.Add("Hex finds were not remembered.");
                hud.Show(session);
                if (FindButton(canvas, "SkillHex_Woodcutting") == null && FindButton(canvas, "SkillHex_Foraging") == null
                    && FindButton(canvas, "SkillHex_Survival") == null)
                    failures.Add("The hex tooltip did not list a skill.");
                if (FindButton(canvas, "Past") != null || FindButton(canvas, "Future") != null
                    || FindButton(canvas, "Ocean") != null || FindButton(canvas, "Realms") != null)
                    failures.Add("The map should not have buttons for other maps.");
                if (board.LayerId != session.Data.mapLayerId)
                    failures.Add("The map on screen should be the map you are on.");
                if (board.GridHexCount < 10 || board.GridLinePixels < 10000)
                    failures.Add("The hex grid was not drawn on the map.");
                board.WriteShownPng(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "hex-grid-preview.png"));
                Transform townIcon = FindDeep(canvas, "Marker_millbrook");
                if (townIcon != null && townIcon.GetComponent<Button>() != null)
                    failures.Add("A settlement icon should not be the click target. Click the hex.");
                string blockedText = board.DescribeHex(0, 0);
                if (map.LockAt(present, 0, 0) != BiomeLedger.LockNone && blockedText.IndexOf("cannot enter", System.StringComparison.OrdinalIgnoreCase) < 0)
                    failures.Add("A blocked hex did not say it cannot be entered.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                if (existing == null)
                {
                    EventSystem created = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
                    if (created != null)
                        UnityEngine.Object.DestroyImmediate(created.gameObject);
                }
            }

            notes.Add("map " + HexCoord.Columns + "x" + HexCoord.Rows + " grass=" + grass + " blocked=" + blocked + "; " + map.placementNotes);
            notes.Add("hex travel and explore");
            notes.Add("map on screen is the map you are on");
            notes.Add("hex grid is drawn on the map");
        }

        static bool IsRiverTown(WorldHexMap map, HexLayerData layer, LocationDefinition town)
        {
            string biome = map.BiomeAt(layer, town.hexColumn, town.hexRow);
            if (biome == "riverlands" || biome == "rivers")
                return true;
            int[] columns = new int[6];
            int[] rows = new int[6];
            HexCoord.NeighborColumns(town.hexColumn, town.hexRow, columns);
            HexCoord.NeighborRows(town.hexColumn, town.hexRow, rows);
            for (int i = 0; i < 6; i++)
            {
                string neighbor = map.BiomeAt(layer, columns[i], rows[i]);
                if (neighbor == "rivers" || neighbor == "riverlands")
                    return true;
            }

            return false;
        }

        static void RunHud(ContentDatabase content, List<string> failures, List<string> notes)
        {
            EventSystem existing = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            var root = new GameObject("HudTest");
            try
            {
                var hud = root.AddComponent<HudController>();
                hud.Build(content);
                Transform canvas = root.transform.Find("HudCanvas");
                if (canvas == null)
                {
                    failures.Add("HUD canvas was not created.");
                    return;
                }

                Require(canvas, "BottomBar", failures);
                Require(canvas, "InventoryPanel", failures);
                Require(canvas, "SkillList", failures);
                Require(canvas, "MapPlaceholder", failures);
                Require(canvas, "LeftNav", failures);
                Require(canvas, "TopBar", failures);
                Require(canvas, "ChatButton", failures);
                if (!TextContains(FindDeep(canvas, "TopBar"), "Idle Eras"))
                    failures.Add("Top bar did not show the game title.");
                if (!TextContains(FindDeep(canvas, "BottomBar"), "XP/hour"))
                    failures.Add("Bottom bar did not show XP/hour.");
                if (!TextContains(FindDeep(canvas, "MapPlaceholder"), "Present"))
                    failures.Add("Map placeholder did not name the current map.");
                if (!TextContains(FindDeep(canvas, "SkillList"), "Woodcutting"))
                    failures.Add("Skill list did not show Woodcutting.");
                Button expand = FindButton(canvas, "Expand map");
                Transform sidebar = FindDeep(canvas, "RightSidebar");
                if (expand == null || sidebar == null)
                    failures.Add("Map expand control is missing.");
                else
                {
                    expand.onClick.Invoke();
                    if (sidebar.gameObject.activeSelf)
                        failures.Add("Expand map did not hide the right sidebar.");
                    expand.onClick.Invoke();
                    if (!sidebar.gameObject.activeSelf)
                        failures.Add("Show panels did not restore the right sidebar.");
                }

                Button guidebook = FindButton(canvas, "Guidebook");
                if (guidebook == null)
                    failures.Add("Left nav is missing Guidebook.");
                else
                {
                    guidebook.onClick.Invoke();
                    if (!TextContains(FindDeep(canvas, "GuidebookPage"), "Woodcutting"))
                        failures.Add("Guidebook did not list Woodcutting.");
                }

                int buttons = canvas.GetComponentsInChildren<Button>(true).Length;
                if (buttons < 10)
                    failures.Add("HUD expected action buttons, found " + buttons + ".");
                notes.Add("hud layout and " + buttons + " buttons");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                if (existing == null)
                {
                    EventSystem created = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
                    if (created != null)
                        UnityEngine.Object.DestroyImmediate(created.gameObject);
                }
            }
        }

        static void RunPanels(ContentDatabase content, List<string> failures, List<string> notes)
        {
            GameSession session = NewSession(content);
            session.Data.playerHp = 4;
            session.Data.SetItemQuantity(session.Data.inventory, "food_shrimp", 2);
            session.Data.SetItemQuantity(session.Data.inventory, "tool_bronze_axe", 1);
            session.Data.SetItemQuantity(session.Data.deathPile, "feathers", 3);
            session.Data.deathPileExpiresUtc = DateTime.UtcNow.AddHours(2).ToString("o");
            session.StartAction("tree_normal");
            session.FastForward(3);

            EventSystem existing = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            var root = new GameObject("PanelTest");
            try
            {
                var hud = root.AddComponent<HudController>();
                hud.Show(session);
                Transform canvas = root.transform.Find("HudCanvas");
                if (canvas == null)
                {
                    failures.Add("Panel HUD was not created.");
                    return;
                }

                if (!TextContains(FindDeep(canvas, "SkillList"), "mastery"))
                    failures.Add("Skill list did not show mastery.");
                if (!TextContains(FindDeep(canvas, "SkillList"), "25/30"))
                    failures.Add("Skill list did not show XP toward the next level.");
                if (!TextContains(FindDeep(canvas, "BottomBar"), "mastery"))
                    failures.Add("Action bar did not show mastery.");
                if (!TextContains(FindDeep(canvas, "InventoryPanel"), "Dropped Feathers"))
                    failures.Add("Death pile did not list the dropped item.");
                if (!TextContains(FindDeep(canvas, "TopBar"), "Combat"))
                    failures.Add("Top bar did not show combat level.");

                ItemContext food = FindDeep(canvas, "Item_food_shrimp").GetComponent<ItemContext>();
                if (food == null)
                {
                    failures.Add("Food row is missing.");
                    return;
                }

                food.Examine();
                if (!TextContains(FindDeep(canvas, "MessagePopup"), "Restores"))
                    failures.Add("Examine did not show the food description.");
                food.OpenMenu();
                Button eat = FindButton(canvas, "Eat_food_shrimp");
                if (eat == null)
                {
                    failures.Add("Right-click menu is missing Eat.");
                    return;
                }

                eat.onClick.Invoke();
                if (session.Data.playerHp != 7)
                    failures.Add("Eat expected HP 7, got " + session.Data.playerHp + ".");
                if (session.Data.GetItemQuantity(session.Data.inventory, "food_shrimp") != 1)
                    failures.Add("Eat did not consume one cooked shrimp.");

                ItemContext axe = FindDeep(canvas, "Item_tool_bronze_axe").GetComponent<ItemContext>();
                if (axe == null)
                {
                    failures.Add("Axe row is missing.");
                    return;
                }

                axe.OpenMenu();
                Button equip = FindButton(canvas, "Equip_tool_bronze_axe");
                if (equip == null)
                {
                    failures.Add("Right-click menu is missing Equip.");
                    return;
                }

                equip.onClick.Invoke();
                if (Equipped(session.Data, SkillIds.Woodcutting) != "tool_bronze_axe")
                    failures.Add("Equip did not put the axe on the Woodcutting gearset.");
                hud.Show(session);
                if (!TextContains(FindDeep(canvas, "EquipmentPanel"), "Bronze axe"))
                    failures.Add("Equipment panel did not show the axe.");

                session.EnterLocation("millbrook", out _);
                session.Bank("food_shrimp", 1);
                hud.Show(session);
                ItemContext banked = FindDeep(canvas, "Bank_food_shrimp").GetComponent<ItemContext>();
                if (banked == null)
                {
                    failures.Add("Bank row is missing.");
                    return;
                }

                banked.OpenMenu();
                Button withdraw = FindButton(canvas, "Withdraw_food_shrimp");
                if (withdraw == null)
                    failures.Add("Right-click menu is missing Withdraw.");
                else
                    withdraw.onClick.Invoke();
                if (session.Data.GetItemQuantity(session.Data.inventory, "food_shrimp") != 1)
                    failures.Add("Withdraw did not return the cooked shrimp.");
                if (session.Data.GetItemQuantity(session.Data.bank, "food_shrimp") != 0)
                    failures.Add("Withdraw left the cooked shrimp in the bank.");
                Button logs = FindButton(canvas, "Logs");
                if (logs != null)
                    logs.onClick.Invoke();
                if (!TextContains(FindDeep(canvas, "LogsPage"), "Ate Cooked shrimp"))
                    failures.Add("Logs did not keep the eat message.");
                notes.Add("ui.md layout examine eat equip withdraw");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                if (existing == null)
                {
                    EventSystem created = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
                    if (created != null)
                        UnityEngine.Object.DestroyImmediate(created.gameObject);
                }
            }
        }

        static void OpenHexSkill(Transform canvas, string skillId)
        {
            Button skill = FindButton(canvas, "SkillHex_" + skillId);
            if (skill != null)
                skill.onClick.Invoke();
        }

        static Button FindButton(Transform root, string objectName)
        {
            if (root == null)
                return null;
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].gameObject.name == objectName)
                    return buttons[i];
            }

            return null;
        }

        static void EnsureEstateScene(List<string> failures, List<string> notes)
        {
            const string path = "Assets/Scenes/Estate.unity";
            if (!File.Exists(path))
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 5f;
                camera.transform.position = new Vector3(0f, 0f, -10f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.18f, 0.22f, 0.16f);
                cameraObject.AddComponent<AudioListener>();
                Type extra = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
                if (extra != null)
                    cameraObject.AddComponent(extra);

                var room = new GameObject("Estate");
                room.AddComponent<EstateRoom>();
                EditorSceneManager.SaveScene(scene, path);
                EditorSceneManager.CloseScene(scene, true);
            }

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path != path)
                    continue;
                scenes[i] = new EditorBuildSettingsScene(path, true);
                found = true;
            }

            if (!found)
                scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            Scene opened = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            bool ortho = false;
            bool hasRoom = false;
            foreach (GameObject go in opened.GetRootGameObjects())
            {
                Camera camera = go.GetComponent<Camera>();
                if (camera != null && camera.orthographic)
                    ortho = true;
                if (go.GetComponent<EstateRoom>() != null)
                    hasRoom = true;
            }

            EditorSceneManager.CloseScene(opened, true);
            if (!ortho)
                failures.Add("Estate camera is not orthographic.");
            if (!hasRoom)
                failures.Add("Estate scene has no EstateRoom.");

            SceneAsset menu = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
            if (menu != null)
                EditorSceneManager.playModeStartScene = menu;
            notes.Add("estate scene orthographic=" + ortho);
        }

        static GameSession StockSmith(ContentDatabase content)
        {
            GameSession session = NewSession(content);
            session.Data.SetItemQuantity(session.Data.inventory, "copper_ore", 100);
            session.Data.SetItemQuantity(session.Data.inventory, "tin_ore", 100);
            session.Data.SetItemQuantity(session.Data.inventory, "log_normal", 40);
            session.Data.SetItemQuantity(session.Data.inventory, "bar_bronze", 10);
            return session;
        }

        static GameSession NewSession(ContentDatabase content)
        {
            return new GameSession(PlayerData.CreateNew(), content, new System.Random(1));
        }

        static double MasteryXp(PlayerData data, string skillId, string actionId)
        {
            SkillProgress skill = data.GetSkill(skillId);
            if (skill == null || skill.mastery == null)
                return 0;
            for (int i = 0; i < skill.mastery.Count; i++)
            {
                if (skill.mastery[i].actionId == actionId)
                    return skill.mastery[i].xp;
            }

            return 0;
        }

        static string Equipped(PlayerData data, string skillId)
        {
            GearsetSave gear = data.GetGearset(skillId);
            if (gear == null || gear.slots == null)
                return "";
            for (int i = 0; i < gear.slots.Count; i++)
            {
                if (gear.slots[i].slotId == GameSession.ToolSlotId)
                    return gear.slots[i].itemId ?? "";
            }

            return "";
        }

        static void Require(Transform canvas, string name, List<string> failures)
        {
            if (FindDeep(canvas, name) == null)
                failures.Add("HUD is missing " + name + ".");
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root == null)
                return null;
            if (root.name == name)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null)
                    return found;
            }

            return null;
        }

        static bool TextContains(Transform root, string value)
        {
            if (root == null)
                return false;
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].text != null && texts[i].text.Contains(value))
                    return true;
            }

            return false;
        }

        static string TempSavePath(string fileName)
        {
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs");
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, fileName);
        }

        static string ReadProjectFile(string relative)
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, relative);
            return File.Exists(path) ? File.ReadAllText(path) : "";
        }

        static void WriteReport(List<string> failures, List<string> notes)
        {
            var builder = new StringBuilder();
            builder.AppendLine(failures.Count == 0 ? "PASS" : "FAIL");
            for (int i = 0; i < notes.Count; i++)
                builder.AppendLine(notes[i]);
            for (int i = 0; i < failures.Count; i++)
                builder.AppendLine("FAIL: " + failures[i]);

            string path = TempSavePath("sprint-simulation-result.txt");
            File.WriteAllText(path, builder.ToString());
            Debug.Log(failures.Count == 0
                ? "Idle Eras sprint simulation: PASS"
                : "Idle Eras sprint simulation: FAIL\n" + builder);
        }
    }
}
