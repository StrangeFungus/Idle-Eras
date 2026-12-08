using System;
using System.Collections.Generic;

namespace IdleEras.Core
{
    [Serializable]
    public class SkillProgress
    {
        public string skillId;
        public double xp;
        public int level = 1;
        public List<MasteryProgress> mastery = new List<MasteryProgress>();
    }

    [Serializable]
    public class HexFind
    {
        public string layerId = "present";
        public int column;
        public int row;
        public string kind = "node";
        public string skillId = "";
        public string name = "";
        public string actionId = "";
    }

    [Serializable]
    public class MasteryProgress
    {
        public string actionId;
        public double xp;
        public int level = 1;
    }

    [Serializable]
    public class KillRecord
    {
        public string monsterId;
        public int count;
    }

    [Serializable]
    public class ItemStack
    {
        public string itemId;
        public int quantity;
        public int quality = (int)IdleEras.Items.ItemQuality.Normal;
        public int refinement;
        public int refineFailures;
        public bool damaged;
        public string socketItemId = "";
        public bool locked;
    }

    [Serializable]
    public class GearSlotSave
    {
        public string slotId;
        public string itemId;
        public int quality = (int)IdleEras.Items.ItemQuality.Normal;
        public int refinement;
        public int refineFailures;
        public bool damaged;
        public string socketItemId = "";
    }

    /// <summary>
    /// One gearset per skill. The active set is chosen by the skill being performed.
    /// There is no player-selected gearset switch.
    /// </summary>
    [Serializable]
    public class GearsetSave
    {
        public string skillId;
        public List<GearSlotSave> slots = new List<GearSlotSave>();
    }

    [Serializable]
    public class PlayerData
    {
        public int saveVersion = 2;
        public string playerName = "Player";
        public string recoveryCreatureKind = "Chicken";
        public string recoveryCreatureName = "Pip";
        public string recoveryCreatureTitle = "Nest Keeper";
        public string testMarker = "";
        public string offlineTimestampUtc = "";
        public double pendingOfflineSeconds;
        public int activeMacroSlots = 1;
        public int macroBlockLimit = 10;
        public List<SkillProgress> skills = new List<SkillProgress>();
        public List<ItemStack> inventory = new List<ItemStack>();
        public List<ItemStack> bank = new List<ItemStack>();
        public List<ItemStack> estateStorage = new List<ItemStack>();
        public List<GearsetSave> gearsets = new List<GearsetSave>();
        public List<string> discoveredLocations = new List<string>();
        public List<string> questProgress = new List<string>();
        public List<string> titles = new List<string>();
        public List<string> badges = new List<string>();
        public List<string> supporterCosmetics = new List<string>();

        public string currentLocationId = "";
        public List<KillRecord> kills = new List<KillRecord>();
        public string activeActionId = "";
        public double actionProgressSeconds;
        public int stationMode;
        public string activeMonsterId = "";
        public int playerHp = -1;
        public int monsterHp;
        public int estateFurnaceLevel;
        public int attackPotionRounds;
        public int attackPotionDamage;
        public List<ItemStack> deathPile = new List<ItemStack>();
        public string deathPileExpiresUtc = "";
        public string deathLocationId = "";
        public string plotCropId = "";
        public string plotReadyUtc = "";
        public int hexColumn = -1;
        public int hexRow = -1;
        public string mapLayerId = "present";
        public List<HexFind> hexFinds = new List<HexFind>();

        public static PlayerData CreateNew()
        {
            var data = new PlayerData();
            data.offlineTimestampUtc = DateTime.UtcNow.ToString("o");
            for (int i = 0; i < SkillIds.All.Length; i++)
            {
                string skillId = SkillIds.All[i];
                data.skills.Add(new SkillProgress { skillId = skillId, xp = 0, level = 1 });
                data.gearsets.Add(new GearsetSave { skillId = skillId });
            }

            return data;
        }

        public void RefreshLevels()
        {
            for (int i = 0; i < skills.Count; i++)
            {
                SkillProgress skill = skills[i];
                skill.level = SkillCurve.SkillLevelFromXp(skill.xp);
                if (skill.mastery == null)
                    skill.mastery = new List<MasteryProgress>();

                for (int m = 0; m < skill.mastery.Count; m++)
                    skill.mastery[m].level = SkillCurve.MasteryLevelFromXp(skill.mastery[m].xp);
            }
        }

        public SkillProgress GetSkill(string skillId)
        {
            for (int i = 0; i < skills.Count; i++)
            {
                if (skills[i].skillId == skillId)
                    return skills[i];
            }

            return null;
        }

        public void SetSkillXp(string skillId, double xp)
        {
            SkillProgress skill = GetSkill(skillId);
            if (skill == null)
            {
                skill = new SkillProgress { skillId = skillId };
                skills.Add(skill);
            }

            skill.xp = xp;
            skill.level = SkillCurve.SkillLevelFromXp(xp);
        }

        public GearsetSave GetGearset(string skillId)
        {
            for (int i = 0; i < gearsets.Count; i++)
            {
                if (gearsets[i].skillId == skillId)
                    return gearsets[i];
            }

            return null;
        }

        public void SetItemQuantity(List<ItemStack> container, string itemId, int quantity)
        {
            if (container == null)
                return;

            for (int i = 0; i < container.Count; i++)
            {
                ItemStack stack = container[i];
                if (stack == null || stack.itemId != itemId || stack.quality != (int)IdleEras.Items.ItemQuality.Normal || stack.refinement != 0)
                    continue;

                if (quantity <= 0)
                    container.RemoveAt(i);
                else
                    stack.quantity = quantity;
                return;
            }

            if (quantity > 0)
                container.Add(new ItemStack { itemId = itemId, quantity = quantity });
        }

        public void AddStack(List<ItemStack> container, string itemId, int quantity, int quality, int refinement)
        {
            AddStack(container, itemId, quantity, quality, refinement, 0, false);
        }

        public void AddStack(List<ItemStack> container, string itemId, int quantity, int quality, int refinement, int refineFailures, bool damaged, string socketItemId = "", bool locked = false)
        {
            if (container == null || quantity <= 0 || string.IsNullOrEmpty(itemId))
                return;

            if (socketItemId == null)
                socketItemId = "";

            for (int i = 0; i < container.Count; i++)
            {
                ItemStack stack = container[i];
                if (stack == null || stack.itemId != itemId || stack.quality != quality || stack.refinement != refinement)
                    continue;
                if (stack.refineFailures != refineFailures || stack.damaged != damaged || stack.locked != locked)
                    continue;
                if ((stack.socketItemId ?? "") != socketItemId)
                    continue;

                stack.quantity += quantity;
                return;
            }

            container.Add(new ItemStack
            {
                itemId = itemId,
                quantity = quantity,
                quality = quality,
                refinement = refinement,
                refineFailures = refineFailures,
                damaged = damaged,
                socketItemId = socketItemId,
                locked = locked
            });
        }

        public int GetItemQuantity(List<ItemStack> container, string itemId)
        {
            if (container == null)
                return 0;

            int total = 0;
            for (int i = 0; i < container.Count; i++)
            {
                if (container[i] != null && container[i].itemId == itemId)
                    total += container[i].quantity;
            }

            return total;
        }
    }
}
