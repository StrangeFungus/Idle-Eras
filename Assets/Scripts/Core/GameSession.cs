using System;
using System.Collections.Generic;
using IdleEras.Combat;
using IdleEras.Estate;
using IdleEras.Items;
using IdleEras.Quests;
using IdleEras.Skills;
using IdleEras.World;

namespace IdleEras.Core
{
    /// <summary>
    /// Runs gathering, processing, and the melee stub. Inventory and bank are unlimited in this sprint.
    /// Inputs are spent when a cycle finishes. Offline seconds fast-forward the active action or fight.
    /// </summary>
    public class GameSession
    {
        public const string ToolSlotId = "tool";
        public const double PotatoGrowSeconds = 600d;

        public PlayerData Data { get; }
        public ContentDatabase Content { get; }
        public Random Rng { get; }
        public string Status { get; private set; } = "Idle";
        public readonly List<string> Messages = new List<string>();

        public void Remember(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;

            Status = message;
            if (Messages.Count > 0 && Messages[Messages.Count - 1] == message)
                return;

            Messages.Add(message);
            if (Messages.Count > 40)
                Messages.RemoveAt(0);
        }

        public GameSession(PlayerData data, ContentDatabase content, Random rng)
        {
            Data = data ?? PlayerData.CreateNew();
            Content = content ?? new ContentDatabase();
            Rng = rng ?? new Random();
            SaveSystem.Repair(Data);
        }

        public bool StartAction(string actionId)
        {
            ActionDefinition action = Content.GetAction(actionId);
            if (action == null)
            {
                Remember("Unknown action.");
                return false;
            }

            SkillProgress skill = Data.GetSkill(action.skillId);
            int level = skill != null ? skill.level : 1;
            if (level < action.levelRequirement)
            {
                Remember("Need " + action.skillId + " level " + action.levelRequirement + ".");
                return false;
            }

            if (!HasInputs(action))
            {
                Remember("Missing inputs for " + action.displayName + ".");
                return false;
            }

            if (action.estateOnly && Data.stationMode != 1)
            {
                Remember(action.displayName + " is done at your estate.");
                return false;
            }

            if (action.clearsPlot && !PlotReady())
            {
                Remember(string.IsNullOrEmpty(Data.plotCropId)
                    ? "The allotment is empty."
                    : "The potato is still growing.");
                return false;
            }

            Data.activeMonsterId = "";
            Data.monsterHp = 0;
            Data.activeActionId = action.id;
            Data.actionProgressSeconds = 0;
            Status = action.displayName;
            return true;
        }

        public bool PlantCrop(string cropId)
        {
            if (Data.stationMode != 1)
            {
                Remember("Planting is done at your estate.");
                return false;
            }

            if (cropId != "potato")
            {
                Remember("That crop is not in the starter allotment.");
                return false;
            }

            if (!string.IsNullOrEmpty(Data.plotCropId))
            {
                Remember("The allotment is already planted.");
                return false;
            }

            if (Data.GetItemQuantity(Data.inventory, "potato_seed") < 1)
            {
                Remember("You need a potato seed.");
                return false;
            }

            int seeds = Data.GetItemQuantity(Data.inventory, "potato_seed");
            Data.SetItemQuantity(Data.inventory, "potato_seed", seeds - 1);
            Data.plotCropId = "potato";
            Data.plotReadyUtc = DateTime.UtcNow.AddSeconds(PotatoGrowSeconds).ToString("o");
            Remember("Planted a potato. It is ready in 10 minutes.");
            return true;
        }

        public bool PlotReady()
        {
            if (Data.plotCropId != "potato" || string.IsNullOrEmpty(Data.plotReadyUtc))
                return false;
            if (!DateTime.TryParse(Data.plotReadyUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime ready))
                return false;
            return DateTime.UtcNow >= ready.ToUniversalTime();
        }

        public string PlotStatus()
        {
            if (string.IsNullOrEmpty(Data.plotCropId))
                return "Allotment is empty. A potato seed grows for 10 minutes.";
            return PlotReady() ? "The potato is ready to harvest." : "A potato is growing on the allotment.";
        }

        public bool StartCombat(string monsterId)
        {
            MonsterDefinition monster = Content.GetMonster(monsterId);
            if (monster == null)
            {
                Remember("Unknown monster.");
                return false;
            }

            Data.activeActionId = "";
            Data.actionProgressSeconds = 0;
            Data.activeMonsterId = monster.id;
            Data.monsterHp = monster.hitpoints;
            if (Data.playerHp <= 0)
                Data.playerHp = CombatRules.MaxHp(Data);
            Status = "Fighting " + monster.displayName;
            return true;
        }

        public void Stop()
        {
            Data.activeActionId = "";
            Data.activeMonsterId = "";
            Data.monsterHp = 0;
            Data.actionProgressSeconds = 0;
            Status = "Idle";
        }

        public void Tick(double deltaSeconds)
        {
            if (deltaSeconds > 0)
                FastForward(deltaSeconds);
        }

        public void ApplyPendingOffline()
        {
            if (Data.pendingOfflineSeconds <= 0)
                return;

            double seconds = Data.pendingOfflineSeconds;
            Data.pendingOfflineSeconds = 0;
            FastForward(seconds);
        }

        public void FastForward(double seconds)
        {
            if (seconds <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                return;

            int guard = 0;
            while (seconds > 1e-8 && guard++ < 1000000)
            {
                if (!string.IsNullOrEmpty(Data.activeMonsterId))
                {
                    MonsterDefinition monster = Content.GetMonster(Data.activeMonsterId);
                    if (monster == null)
                    {
                        Data.activeMonsterId = "";
                        return;
                    }

                    double interval = monster.attackIntervalSeconds > 0f ? monster.attackIntervalSeconds : 3d;
                    if (!Advance(ref seconds, interval))
                        return;

                    if (!ResolveCombatRound(monster))
                        return;
                }
                else if (!string.IsNullOrEmpty(Data.activeActionId))
                {
                    ActionDefinition action = Content.GetAction(Data.activeActionId);
                    if (action == null)
                    {
                        Stop();
                        return;
                    }

                    if (!Advance(ref seconds, EffectiveTime(action)))
                        return;

                    if (!CompleteAction(action))
                        return;
                }
                else
                {
                    return;
                }
            }
        }

        bool Advance(ref double seconds, double duration)
        {
            if (duration < 0.05d)
                duration = 0.05d;

            double need = duration - Data.actionProgressSeconds;
            if (need <= 1e-8)
                need = duration;

            if (seconds + 1e-9 < need)
            {
                Data.actionProgressSeconds += seconds;
                seconds = 0;
                return false;
            }

            seconds -= need;
            Data.actionProgressSeconds = 0;
            return true;
        }

        public double EffectiveTime(ActionDefinition action)
        {
            if (action == null)
                return 3d;

            double time = action.baseTimeSeconds;
            time *= MasterySpeed.Multiplier(action, MasteryLevel(action));

            double tool = 1d + ToolBonus(action.skillId);
            if (tool < 0.01d)
                tool = 0.01d;
            time /= tool;

            if (Data.stationMode == 1 && action.skillId == SkillIds.Blacksmithing)
                time /= EstateStation.SpeedDivisor(Data.estateFurnaceLevel);

            if (time < 0.05d)
                time = 0.05d;
            return time;
        }

        public double XpPerHour()
        {
            if (!string.IsNullOrEmpty(Data.activeActionId))
            {
                ActionDefinition action = Content.GetAction(Data.activeActionId);
                if (action == null)
                    return 0;
                double time = EffectiveTime(action);
                return time <= 0 ? 0 : 3600d / time * action.baseXp;
            }

            if (!string.IsNullOrEmpty(Data.activeMonsterId))
            {
                MonsterDefinition monster = Content.GetMonster(Data.activeMonsterId);
                if (monster == null)
                    return 0;
                double interval = monster.attackIntervalSeconds > 0f ? monster.attackIntervalSeconds : 3d;
                int damage = CombatRules.PlayerDamage(Data);
                double rounds = Math.Max(1d, Math.Ceiling(monster.hitpoints / (double)damage));
                return 3600d / (interval * rounds) * monster.meleeXp;
            }

            return 0;
        }

        public int MasteryLevel(ActionDefinition action)
        {
            if (action == null)
                return 1;

            SkillProgress skill = Data.GetSkill(action.skillId);
            if (skill == null || skill.mastery == null)
                return 1;

            for (int i = 0; i < skill.mastery.Count; i++)
            {
                if (skill.mastery[i].actionId == action.id)
                    return skill.mastery[i].level < 1 ? 1 : skill.mastery[i].level;
            }

            return 1;
        }

        public double ToolBonus(string skillId)
        {
            GearsetSave gear = Data.GetGearset(skillId);
            if (gear == null || gear.slots == null)
                return 0;

            double bonus = 0;
            for (int i = 0; i < gear.slots.Count; i++)
            {
                ItemDefinition item = Content.GetItem(gear.slots[i].itemId);
                if (item != null)
                    bonus += item.toolSpeedBonus * QualityRules.SpeedMultiplier(gear.slots[i].quality);
                if (!string.IsNullOrEmpty(gear.slots[i].socketItemId))
                {
                    ItemDefinition relic = Content.GetItem(gear.slots[i].socketItemId);
                    if (relic != null)
                        bonus += relic.toolSpeedBonus;
                }
            }

            return bonus;
        }

        public string EquippedItemId(string skillId)
        {
            GearsetSave gear = Data.GetGearset(skillId);
            if (gear == null || gear.slots == null)
                return "";

            for (int i = 0; i < gear.slots.Count; i++)
            {
                if (gear.slots[i].slotId == ToolSlotId)
                    return gear.slots[i].itemId ?? "";
            }

            return "";
        }

        bool CompleteAction(ActionDefinition action)
        {
            if (!HasInputs(action))
            {
                Data.activeActionId = "";
                Remember("Stopped. Missing inputs for " + action.displayName + ".");
                return false;
            }

            ConsumeInputs(action);
            GrantSkillXp(action.skillId, action.baseXp);
            GrantMastery(action.skillId, action.id, action.MasteryXpPerAction);
            GrantOutputs(action);
            if (action.secondaryDrops != null)
            {
                for (int i = 0; i < action.secondaryDrops.Count; i++)
                    Roll(action.secondaryDrops[i]);
            }

            if (action.clearsPlot)
            {
                Data.plotCropId = "";
                Data.plotReadyUtc = "";
                Data.activeActionId = "";
                Status = "Idle";
                Remember("Harvested the allotment.");
                return false;
            }

            Status = action.displayName;
            if (!HasInputs(action))
            {
                Data.activeActionId = "";
                Remember("Finished " + action.displayName + ".");
                return false;
            }

            return true;
        }

        bool ResolveCombatRound(MonsterDefinition monster)
        {
            if (Data.attackPotionRounds <= 0)
                TryAutoDrink();

            int damage = CombatRules.PlayerDamage(Data);
            if (Data.attackPotionRounds > 0)
                Data.attackPotionRounds--;
            int playerChance = CombatRules.HitChance(CombatRules.SkillLevel(Data, SkillIds.Melee), monster.defence);
            if (Rng.Next(100) < playerChance)
                Data.monsterHp -= damage;
            if (Data.monsterHp <= 0)
            {
                GrantSkillXp(SkillIds.Melee, monster.meleeXp);
                GrantSkillXp(SkillIds.Hitpoints, monster.meleeXp);
                if (monster.drops != null)
                {
                    for (int i = 0; i < monster.drops.Count; i++)
                        Roll(monster.drops[i]);
                }

                Data.activeMonsterId = "";
                Data.monsterHp = 0;
                RecordKill(monster.id);
                Remember("Defeated " + monster.displayName + ".");
                return false;
            }

            AutoEat(monster);
            int monsterChance = CombatRules.HitChance(monster.attack, CombatRules.SkillLevel(Data, SkillIds.Defence));
            if (Rng.Next(100) < monsterChance)
                Data.playerHp -= monster.attack;
            if (Data.playerHp <= 0)
            {
                DeathRules.Apply(Data, Content, DateTime.UtcNow);
                string keeper = string.IsNullOrEmpty(Data.recoveryCreatureName) ? "Your recovery creature" : Data.recoveryCreatureName;
                Remember(keeper + " is watching the dropped items for 3 hours.");
                return false;
            }

            Status = "Fighting " + monster.displayName + " (" + Data.monsterHp + " HP)";
            return true;
        }

        void AutoEat(MonsterDefinition monster)
        {
            int maxHp = CombatRules.MaxHp(Data);
            int half = maxHp / 2;
            int threshold = monster.attack > half ? monster.attack : half;
            int guard = 0;
            while (Data.playerHp <= threshold && guard++ < 40)
            {
                ItemDefinition food = BestFood();
                if (food == null || !ConsumeFood(food.id))
                    break;
            }
        }

        public bool EatFromInventory(string itemId)
        {
            ItemDefinition item = Content.GetItem(itemId);
            if (item == null || item.healAmount <= 0)
                return false;

            int maxHp = CombatRules.MaxHp(Data);
            if (Data.playerHp <= 0)
                Data.playerHp = maxHp;
            if (Data.playerHp >= maxHp)
            {
                Remember("Already at full health.");
                return false;
            }

            if (!ConsumeFood(itemId))
                return false;

            Remember("Ate " + item.displayName + ".");
            return true;
        }

        bool ConsumeFood(string itemId)
        {
            ItemDefinition item = Content.GetItem(itemId);
            int qty = Data.GetItemQuantity(Data.inventory, itemId);
            if (item == null || item.healAmount <= 0 || qty <= 0)
                return false;

            Data.SetItemQuantity(Data.inventory, itemId, qty - 1);
            int maxHp = CombatRules.MaxHp(Data);
            Data.playerHp += item.healAmount;
            if (Data.playerHp > maxHp)
                Data.playerHp = maxHp;
            return true;
        }

        ItemDefinition BestFood()
        {
            ItemDefinition best = null;
            if (Data.inventory == null)
                return null;

            for (int i = 0; i < Data.inventory.Count; i++)
            {
                ItemStack stack = Data.inventory[i];
                if (stack == null || stack.quantity <= 0)
                    continue;

                ItemDefinition item = Content.GetItem(stack.itemId);
                if (item == null || item.healAmount <= 0)
                    continue;

                if (best == null || item.healAmount > best.healAmount ||
                    (item.healAmount == best.healAmount && string.CompareOrdinal(item.id, best.id) < 0))
                    best = item;
            }

            return best;
        }

        bool HasInputs(ActionDefinition action)
        {
            if (action.inputs == null)
                return true;

            for (int i = 0; i < action.inputs.Count; i++)
            {
                ItemAmount input = action.inputs[i];
                if (input == null || input.item == null)
                    continue;
                int need = input.quantity > 0 ? input.quantity : 1;
                if (Data.GetItemQuantity(Data.inventory, input.item.id) < need)
                    return false;
            }

            return true;
        }

        void ConsumeInputs(ActionDefinition action)
        {
            if (action.inputs == null)
                return;

            for (int i = 0; i < action.inputs.Count; i++)
            {
                ItemAmount input = action.inputs[i];
                if (input == null || input.item == null)
                    continue;
                int need = input.quantity > 0 ? input.quantity : 1;
                int have = Data.GetItemQuantity(Data.inventory, input.item.id);
                Data.SetItemQuantity(Data.inventory, input.item.id, have - need);
            }
        }

        void GrantOutputs(ActionDefinition action)
        {
            if (action == null || action.primaryOutputs == null)
                return;

            int mastery = MasteryLevel(action);
            for (int i = 0; i < action.primaryOutputs.Count; i++)
            {
                ItemAmount output = action.primaryOutputs[i];
                if (output == null || output.item == null)
                    continue;
                int qty = output.quantity > 0 ? output.quantity : 1;
                if (!QualityRules.RollsOnCraft(output.item.category))
                {
                    AddInventory(output.item.id, qty);
                    continue;
                }

                for (int n = 0; n < qty; n++)
                {
                    int quality = (int)QualityRules.Roll(Rng, mastery);
                    Data.AddStack(Data.inventory, output.item.id, 1, quality, 0);
                }
            }
        }

        void Roll(SecondaryDrop drop)
        {
            if (drop == null || drop.item == null || drop.chancePercent <= 0f)
                return;
            if (Rng.NextDouble() * 100d >= drop.chancePercent)
                return;

            int qty = drop.quantity > 0 ? drop.quantity : 1;
            AddInventory(drop.item.id, qty);
        }

        void AddInventory(string itemId, int quantity)
        {
            int have = Data.GetItemQuantity(Data.inventory, itemId);
            Data.SetItemQuantity(Data.inventory, itemId, have + quantity);
        }

        void GrantSkillXp(string skillId, double amount)
        {
            if (amount <= 0 || string.IsNullOrEmpty(skillId))
                return;

            SkillProgress skill = Data.GetSkill(skillId);
            double xp = (skill != null ? skill.xp : 0d) + amount;
            Data.SetSkillXp(skillId, xp);
        }

        void GrantMastery(string skillId, string actionId, double amount)
        {
            if (amount <= 0)
                return;

            SkillProgress skill = Data.GetSkill(skillId);
            if (skill == null)
            {
                Data.SetSkillXp(skillId, 0);
                skill = Data.GetSkill(skillId);
            }

            if (skill.mastery == null)
                skill.mastery = new List<MasteryProgress>();

            MasteryProgress mastery = null;
            for (int i = 0; i < skill.mastery.Count; i++)
            {
                if (skill.mastery[i].actionId == actionId)
                {
                    mastery = skill.mastery[i];
                    break;
                }
            }

            if (mastery == null)
            {
                mastery = new MasteryProgress { actionId = actionId };
                skill.mastery.Add(mastery);
            }

            mastery.xp += amount;
            mastery.level = SkillCurve.MasteryLevelFromXp(mastery.xp);
        }

        public bool EquipFromInventory(string itemId)
        {
            return EquipFromInventory(itemId, -1);
        }

        public bool EquipFromInventory(string itemId, int quality)
        {
            ItemDefinition item = Content.GetItem(itemId);
            if (item == null || string.IsNullOrEmpty(item.sourceSkillId))
                return false;

            int qty = Data.GetItemQuantity(Data.inventory, itemId);
            if (qty <= 0)
                return false;

            GearsetSave gear = Data.GetGearset(item.sourceSkillId);
            if (gear == null)
                return false;
            if (gear.slots == null)
                gear.slots = new List<GearSlotSave>();

            GearSlotSave slot = null;
            for (int i = 0; i < gear.slots.Count; i++)
            {
                if (gear.slots[i].slotId == ToolSlotId)
                {
                    slot = gear.slots[i];
                    break;
                }
            }

            ItemStack stack = TakeOne(Data.inventory, itemId, quality);
            if (stack == null)
                return false;

            if (slot != null && !string.IsNullOrEmpty(slot.itemId)
                && (slot.itemId != stack.itemId || slot.quality != stack.quality || slot.refinement != stack.refinement))
            {
                Data.AddStack(Data.inventory, slot.itemId, 1, slot.quality, slot.refinement, slot.refineFailures, slot.damaged, slot.socketItemId, false);
            }

            if (slot == null)
            {
                slot = new GearSlotSave { slotId = ToolSlotId };
                gear.slots.Add(slot);
            }

            slot.itemId = stack.itemId;
            slot.quality = stack.quality;
            slot.refinement = stack.refinement;
            slot.refineFailures = stack.refineFailures;
            slot.damaged = stack.damaged;
            slot.socketItemId = stack.socketItemId ?? "";
            Remember("Equipped " + QualityRules.DisplayName(item.displayName, stack.quality, stack.refinement) + ".");
            return true;
        }

        static ItemStack TakeOne(List<ItemStack> container, string itemId, int quality)
        {
            if (container == null)
                return null;

            int index = -1;
            for (int i = 0; i < container.Count; i++)
            {
                ItemStack candidate = container[i];
                if (candidate == null || candidate.itemId != itemId || candidate.quantity <= 0)
                    continue;
                if (quality >= 0 && candidate.quality != quality)
                    continue;
                index = i;
                break;
            }

            if (index < 0 && quality >= 0)
                return TakeOne(container, itemId, -1);
            if (index < 0)
                return null;

            ItemStack stack = container[index];
            var taken = new ItemStack
            {
                itemId = stack.itemId,
                quantity = 1,
                quality = stack.quality,
                refinement = stack.refinement,
                refineFailures = stack.refineFailures,
                damaged = stack.damaged,
                socketItemId = stack.socketItemId ?? "",
                locked = stack.locked
            };
            stack.quantity -= 1;
            if (stack.quantity <= 0)
                container.RemoveAt(index);
            return taken;
        }

        public int BankAll()
        {
            if (Data.inventory == null)
                return 0;

            int moved = 0;
            for (int i = 0; i < Data.inventory.Count; i++)
            {
                ItemStack stack = Data.inventory[i];
                if (stack == null || stack.quantity <= 0 || stack.locked)
                    continue;
                Data.AddStack(Data.bank, stack.itemId, stack.quantity, stack.quality, stack.refinement, stack.refineFailures, stack.damaged, stack.socketItemId, false);
                moved += stack.quantity;
                Data.inventory.RemoveAt(i);
                i--;
            }
            Remember("Banked " + moved + " items.");
            return moved;
        }

        public bool Bank(string itemId, int quantity)
        {
            return Transfer(Data.inventory, Data.bank, itemId, quantity, true);
        }

        public bool Withdraw(string itemId, int quantity)
        {
            return Transfer(Data.bank, Data.inventory, itemId, quantity);
        }

        bool Transfer(List<ItemStack> from, List<ItemStack> to, string itemId, int quantity, bool skipLocked = false)
        {
            if (from == null)
                return false;

            int have = 0;
            for (int i = 0; i < from.Count; i++)
            {
                if (from[i] == null || from[i].itemId != itemId)
                    continue;
                if (skipLocked && from[i].locked)
                    continue;
                have += from[i].quantity;
            }

            if (quantity > have)
                quantity = have;
            if (quantity <= 0)
                return false;

            int left = quantity;
            for (int i = from.Count - 1; i >= 0 && left > 0; i--)
            {
                ItemStack stack = from[i];
                if (stack == null || stack.itemId != itemId || stack.quantity <= 0)
                    continue;
                if (skipLocked && stack.locked)
                    continue;

                int take = Math.Min(stack.quantity, left);
                if (to != null)
                    Data.AddStack(to, stack.itemId, take, stack.quality, stack.refinement, stack.refineFailures, stack.damaged, stack.socketItemId, false);
                stack.quantity -= take;
                left -= take;
                if (stack.quantity <= 0)
                    from.RemoveAt(i);
            }

            return true;
        }

        public bool TryRefine(string itemId, int quality, out string message)
        {
            message = "";
            ItemStack stack = FindStack(Data.inventory, itemId, quality);
            ItemDefinition item = Content.GetItem(itemId);
            if (stack == null || item == null || !RefinementRules.CanRefine(item.category))
            {
                message = "That cannot be refined.";
                return false;
            }

            if (stack.damaged)
            {
                message = "Repair it before refining again.";
                Remember(message);
                return false;
            }

            string material = RefinementRules.MaterialId(itemId);
            int cost = RefinementRules.MaterialCost(stack.refinement);
            if (Data.GetItemQuantity(Data.inventory, material) < cost)
            {
                ItemDefinition mat = Content.GetItem(material);
                message = "Need " + cost + " " + (mat != null ? mat.displayName : material) + ".";
                Remember(message);
                return false;
            }

            Transfer(Data.inventory, null, material, cost);
            int chance = RefinementRules.SuccessPercent(stack.refinement);
            bool success = Rng.Next(100) < chance;
            if (success)
            {
                stack.refinement += 1;
                message = QualityRules.DisplayName(item.displayName, stack.quality, stack.refinement) + " refined.";
            }
            else
            {
                if (stack.refinement > 0)
                    stack.refinement -= 1;
                stack.refineFailures += 1;
                if (stack.refineFailures >= RefinementRules.FailuresBeforeDamage)
                    stack.damaged = true;
                message = stack.damaged
                    ? item.displayName + " is damaged and needs repair."
                    : "Refinement failed.";
            }

            Remember(message);
            return success;
        }

        public bool TryRepair(string itemId, int quality, out string message)
        {
            message = "";
            ItemStack stack = FindStack(Data.inventory, itemId, quality);
            ItemDefinition item = Content.GetItem(itemId);
            if (stack == null || item == null)
            {
                message = "Nothing to repair.";
                return false;
            }

            if (!stack.damaged)
            {
                message = "It is not damaged.";
                Remember(message);
                return false;
            }

            string material = RefinementRules.MaterialId(itemId);
            if (Data.GetItemQuantity(Data.inventory, material) < 1)
            {
                message = "Repair needs 1 " + material + ".";
                Remember(message);
                return false;
            }

            Transfer(Data.inventory, null, material, 1);
            stack.damaged = false;
            stack.refineFailures = 0;
            message = "Repaired " + QualityRules.DisplayName(item.displayName, stack.quality, stack.refinement) + ".";
            Remember(message);
            return true;
        }

        public bool DropStack(string itemId, int quality)
        {
            if (Data.inventory == null)
                return false;

            for (int i = 0; i < Data.inventory.Count; i++)
            {
                ItemStack stack = Data.inventory[i];
                if (stack == null || stack.itemId != itemId || stack.quantity <= 0)
                    continue;
                if (quality >= 0 && stack.quality != quality)
                    continue;
                if (stack.locked)
                {
                    Remember("That item is locked.");
                    return false;
                }

                ItemDefinition item = Content.GetItem(itemId);
                string name = item != null
                    ? QualityRules.DisplayName(item.displayName, stack.quality, stack.refinement)
                    : itemId;
                Data.inventory.RemoveAt(i);
                Remember("Dropped " + name + ".");
                return true;
            }

            return false;
        }

        public bool QuestAccepted(string questId)
        {
            return HasQuestFlag(questId) || QuestDone(questId);
        }

        public bool EnterLocation(string locationId, out string message)
        {
            message = "";
            LocationDefinition place = Content.GetLocation(locationId);
            if (place == null)
            {
                message = "Unknown settlement.";
                return false;
            }

            Data.currentLocationId = place.id;
            if (place.placedOnMap)
            {
                Data.hexColumn = place.hexColumn;
                Data.hexRow = place.hexRow;
                if (!string.IsNullOrEmpty(place.mapLayerId))
                    Data.mapLayerId = place.mapLayerId;
            }
            if (Data.discoveredLocations == null)
                Data.discoveredLocations = new List<string>();
            if (!Data.discoveredLocations.Contains(place.id))
                Data.discoveredLocations.Add(place.id);
            message = "You arrive at " + place.displayName + ".";
            Remember(message);
            return true;
        }

        public void LeaveLocation()
        {
            Data.currentLocationId = "";
            Remember("You look back over the map.");
        }

        public void EnsureMapSpawn()
        {
            if (string.IsNullOrEmpty(Data.mapLayerId))
                Data.mapLayerId = "present";
            if (Data.hexColumn >= 0 && Data.hexRow >= 0)
                return;

            LocationDefinition home = Content != null ? Content.GetLocation("millbrook") : null;
            if (home != null && home.placedOnMap)
            {
                Data.hexColumn = home.hexColumn;
                Data.hexRow = home.hexRow;
                if (!string.IsNullOrEmpty(home.mapLayerId))
                    Data.mapLayerId = home.mapLayerId;
                return;
            }

            Data.hexColumn = 5;
            Data.hexRow = 5;
            Data.mapLayerId = "present";
        }

        public bool TravelToHex(int column, int row)
        {
            EnsureMapSpawn();
            if (!HexCoord.IsNeighbor(Data.hexColumn, Data.hexRow, column, row))
            {
                Remember("You can travel one hex at a time.");
                return false;
            }

            WorldHexMap map = ActiveMap();
            HexLayerData layer = map != null ? map.GetLayer(Data.mapLayerId) : null;
            if (layer != null && !BiomeLedger.CanEnter(map.LockAt(layer, column, row)))
            {
                Remember("You cannot enter that hex.");
                return false;
            }

            Data.hexColumn = HexCoord.Mod(column, HexCoord.Columns);
            Data.hexRow = HexCoord.Mod(row, HexCoord.Rows);
            LocationDefinition place = SettlementAt(Data.hexColumn, Data.hexRow);
            if (place != null)
                EnterLocation(place.id, out _);
            else
                LeaveLocation();
            Remember("Traveled to the next hex.");
            return true;
        }

        public int ExploreHere()
        {
            EnsureMapSpawn();
            if (Data.hexFinds == null)
                Data.hexFinds = new List<HexFind>();

            WorldHexMap map = ActiveMap();
            string layerId = string.IsNullOrEmpty(Data.mapLayerId) ? "present" : Data.mapLayerId;
            HexLayerData layer = map != null ? map.GetLayer(layerId) : null;
            string biomeId = layer != null && map != null ? map.BiomeAt(layer, Data.hexColumn, Data.hexRow) : "";
            BiomeRecord record = map != null ? BiomeLedger.Find(map.biomes, biomeId) : null;
            int added = 0;
            if (Content != null)
            {
                for (int i = 0; i < Content.Actions.Count; i++)
                {
                    ActionDefinition action = Content.Actions[i];
                    if (action == null || !ActionMatchesBiome(action, biomeId, record))
                        continue;
                    if (HasFind(layerId, Data.hexColumn, Data.hexRow, action.id))
                        continue;
                    Data.hexFinds.Add(new HexFind
                    {
                        layerId = layerId,
                        column = Data.hexColumn,
                        row = Data.hexRow,
                        kind = "node",
                        skillId = action.skillId,
                        name = action.displayName,
                        actionId = action.id
                    });
                    added++;
                }
            }

            LocationDefinition settlement = SettlementAt(Data.hexColumn, Data.hexRow);
            if (settlement != null && !HasFind(layerId, Data.hexColumn, Data.hexRow, settlement.id))
            {
                Data.hexFinds.Add(new HexFind
                {
                    layerId = layerId,
                    column = Data.hexColumn,
                    row = Data.hexRow,
                    kind = "poi",
                    skillId = "",
                    name = settlement.displayName,
                    actionId = settlement.id
                });
                added++;
            }

            if (!HasKind(layerId, Data.hexColumn, Data.hexRow, "event"))
            {
                Data.hexFinds.Add(new HexFind
                {
                    layerId = layerId,
                    column = Data.hexColumn,
                    row = Data.hexRow,
                    kind = "event",
                    skillId = SkillIds.Survival,
                    name = EventName(record),
                    actionId = ""
                });
                added++;
            }

            Remember(added > 0 ? "You found something in this hex." : "Nothing new turns up.");
            return added;
        }

        public bool HasFind(string layerId, int column, int row, string actionId)
        {
            if (Data.hexFinds == null || string.IsNullOrEmpty(actionId))
                return false;
            for (int i = 0; i < Data.hexFinds.Count; i++)
            {
                HexFind find = Data.hexFinds[i];
                if (find != null && find.layerId == layerId && find.column == column && find.row == row && find.actionId == actionId)
                    return true;
            }

            return false;
        }

        static WorldHexMap ActiveMap()
        {
            if (WorldHexMap.Active != null)
                return WorldHexMap.Active;
            WorldHexMap loaded = UnityEngine.Resources.Load<WorldHexMap>("WorldHexMap");
            if (loaded != null)
                WorldHexMap.Active = loaded;
            return loaded;
        }

        LocationDefinition SettlementAt(int column, int row)
        {
            if (Content == null)
                return null;
            for (int i = 0; i < Content.Locations.Count; i++)
            {
                LocationDefinition place = Content.Locations[i];
                if (place != null && place.placedOnMap && place.hexColumn == column && place.hexRow == row
                    && (string.IsNullOrEmpty(place.mapLayerId) || place.mapLayerId == Data.mapLayerId))
                    return place;
            }

            return null;
        }

        bool HasKind(string layerId, int column, int row, string kind)
        {
            if (Data.hexFinds == null)
                return false;
            for (int i = 0; i < Data.hexFinds.Count; i++)
            {
                HexFind find = Data.hexFinds[i];
                if (find != null && find.layerId == layerId && find.column == column && find.row == row && find.kind == kind)
                    return true;
            }

            return false;
        }

        static bool ActionMatchesBiome(ActionDefinition action, string biomeId, BiomeRecord record)
        {
            if (action.biomeTags == null || action.biomeTags.Count == 0)
                return false;
            string display = record != null ? record.displayName : "";
            for (int i = 0; i < action.biomeTags.Count; i++)
            {
                string tag = action.biomeTags[i] ?? "";
                if (tag.Length == 0)
                    continue;
                if (string.Equals(tag, display, System.StringComparison.OrdinalIgnoreCase))
                    return true;
                if (display.StartsWith(tag, System.StringComparison.OrdinalIgnoreCase))
                    return true;
                string normalized = tag.ToLowerInvariant().Replace(" ", "_").Replace("&", "and");
                if (normalized == biomeId)
                    return true;
            }

            return false;
        }

        static string EventName(BiomeRecord record)
        {
            string risk = record != null ? record.risk : "safe";
            if (risk == "high")
                return "Dangerous weather";
            if (risk == "watch")
                return "Signs of passage";
            return "Quiet clearing";
        }

        public int KillCount(string monsterId)
        {
            if (Data.kills == null || string.IsNullOrEmpty(monsterId))
                return 0;
            for (int i = 0; i < Data.kills.Count; i++)
            {
                if (Data.kills[i].monsterId == monsterId)
                    return Data.kills[i].count;
            }

            return 0;
        }

        void RecordKill(string monsterId)
        {
            if (string.IsNullOrEmpty(monsterId))
                return;
            if (Data.kills == null)
                Data.kills = new List<KillRecord>();
            for (int i = 0; i < Data.kills.Count; i++)
            {
                if (Data.kills[i].monsterId == monsterId)
                {
                    Data.kills[i].count++;
                    return;
                }
            }

            Data.kills.Add(new KillRecord { monsterId = monsterId, count = 1 });
        }

        public string QuestNeed(QuestDefinition quest)
        {
            if (quest == null)
                return "";
            if (quest.requiredKills > 0)
            {
                MonsterDefinition monster = Content.GetMonster(quest.requiredMonsterId);
                string name = monster != null ? monster.displayName : quest.requiredMonsterId;
                return "Defeat " + KillCount(quest.requiredMonsterId) + "/" + quest.requiredKills + " " + name;
            }

            if (!string.IsNullOrEmpty(quest.requiredItemId))
            {
                ItemDefinition item = Content.GetItem(quest.requiredItemId);
                string name = item != null ? item.displayName : quest.requiredItemId;
                int need = quest.requiredCount > 0 ? quest.requiredCount : 1;
                return "Bring " + need + " " + name;
            }

            if (!string.IsNullOrEmpty(quest.requiredLocationId))
            {
                LocationDefinition place = Content.GetLocation(quest.requiredLocationId);
                string name = place != null ? place.displayName : quest.requiredLocationId;
                return "Visit " + name;
            }

            return quest.summary;
        }

        public bool QuestDone(string questId)
        {
            return HasQuestFlag(questId + ":done");
        }

        public bool TryAcceptQuest(string questId, out string message)
        {
            message = "";
            QuestDefinition quest = Content.GetQuest(questId);
            if (quest == null)
            {
                message = "Unknown quest.";
                return false;
            }

            if (QuestDone(questId))
            {
                message = quest.displayName + " is already complete.";
                return false;
            }

            if (QuestAccepted(questId))
            {
                message = quest.displayName + " is already accepted.";
                return false;
            }

            if (Data.questProgress == null)
                Data.questProgress = new List<string>();
            Data.questProgress.Add(questId);
            message = "Accepted " + quest.displayName + ".";
            Remember(message);
            return true;
        }

        public bool TryTurnInQuest(string questId, out string message)
        {
            message = "";
            QuestDefinition quest = Content.GetQuest(questId);
            if (quest == null || !QuestAccepted(questId) || QuestDone(questId))
            {
                message = "That quest cannot be turned in.";
                Remember(message);
                return false;
            }

            if (quest.requiredKills > 0)
            {
                if (KillCount(quest.requiredMonsterId) < quest.requiredKills)
                {
                    message = QuestNeed(quest) + ".";
                    Remember(message);
                    return false;
                }
            }
            else if (!string.IsNullOrEmpty(quest.requiredItemId))
            {
                int need = quest.requiredCount > 0 ? quest.requiredCount : 1;
                if (Data.GetItemQuantity(Data.inventory, quest.requiredItemId) < need)
                {
                    message = "Need " + need + " " + quest.requiredItemId + ".";
                    Remember(message);
                    return false;
                }

                Transfer(Data.inventory, null, quest.requiredItemId, need);
            }
            else if (!string.IsNullOrEmpty(quest.requiredLocationId))
            {
                if (Data.discoveredLocations == null || !Data.discoveredLocations.Contains(quest.requiredLocationId))
                {
                    message = "Visit that settlement first.";
                    Remember(message);
                    return false;
                }
            }

            if (quest.rewardXp > 0)
                GrantSkillXp(quest.rewardSkillId, quest.rewardXp);
            if (!string.IsNullOrEmpty(quest.rewardItemId) && quest.rewardItemCount > 0)
                Data.AddStack(Data.inventory, quest.rewardItemId, quest.rewardItemCount, (int)ItemQuality.Normal, 0);
            if (!string.IsNullOrEmpty(quest.bonusItemId) && quest.bonusItemCount > 0)
                Data.AddStack(Data.inventory, quest.bonusItemId, quest.bonusItemCount, (int)ItemQuality.Normal, 0);

            Data.questProgress.Remove(questId);
            Data.questProgress.Add(questId + ":done");
            if (Data.badges == null)
                Data.badges = new List<string>();
            if (!Data.badges.Contains(quest.displayName))
                Data.badges.Add(quest.displayName);
            message = "Completed " + quest.displayName + ".";
            Remember(message);
            return true;
        }

        bool HasQuestFlag(string flag)
        {
            if (Data.questProgress == null || string.IsNullOrEmpty(flag))
                return false;
            for (int i = 0; i < Data.questProgress.Count; i++)
            {
                if (Data.questProgress[i] == flag)
                    return true;
            }

            return false;
        }

        public bool TrySocket(string toolId, int quality, string relicId, out string message)
        {
            message = "";
            ItemStack tool = FindStack(Data.inventory, toolId, quality);
            ItemDefinition toolItem = Content.GetItem(toolId);
            ItemDefinition relic = Content.GetItem(relicId);
            if (tool == null || toolItem == null || toolItem.upgradeSlotCount <= 0)
            {
                message = "That has no upgrade slot.";
                Remember(message);
                return false;
            }

            if (relic == null || !relic.isSocketItem)
            {
                message = "That is not a relic or talisman.";
                Remember(message);
                return false;
            }

            if (!string.IsNullOrEmpty(tool.socketItemId))
            {
                message = "The upgrade slot is full.";
                Remember(message);
                return false;
            }

            if (Data.GetItemQuantity(Data.inventory, relicId) <= 0)
            {
                message = "You do not have that relic.";
                return false;
            }

            Transfer(Data.inventory, null, relicId, 1);
            tool = FindStack(Data.inventory, toolId, quality);
            if (tool == null)
            {
                Data.AddStack(Data.inventory, relicId, 1, (int)ItemQuality.Normal, 0);
                message = "The tool was not there.";
                return false;
            }

            tool.socketItemId = relicId;
            message = "Socketed " + relic.displayName + ".";
            Remember(message);
            return true;
        }

        public bool TryRemoveSocket(string toolId, int quality, out string message)
        {
            message = "";
            ItemStack tool = FindStack(Data.inventory, toolId, quality);
            if (tool == null || string.IsNullOrEmpty(tool.socketItemId))
            {
                message = "That slot is empty.";
                Remember(message);
                return false;
            }

            string relicId = tool.socketItemId;
            tool.socketItemId = "";
            Data.AddStack(Data.inventory, relicId, 1, (int)ItemQuality.Normal, 0);
            ItemDefinition relic = Content.GetItem(relicId);
            message = "Removed " + (relic != null ? relic.displayName : relicId) + ".";
            Remember(message);
            return true;
        }

        public bool DrinkFromInventory(string itemId)
        {
            if (Data.inventory == null)
                return false;

            for (int i = 0; i < Data.inventory.Count; i++)
            {
                ItemStack stack = Data.inventory[i];
                if (stack == null || stack.itemId != itemId || stack.quantity <= 0)
                    continue;
                ItemDefinition item = Content.GetItem(itemId);
                if (item == null || item.drinkDamageBonus <= 0)
                    return false;

                stack.quantity -= 1;
                if (stack.quantity <= 0)
                    Data.inventory.RemoveAt(i);
                Data.attackPotionDamage = item.drinkDamageBonus;
                Data.attackPotionRounds = item.drinkRounds > 0 ? item.drinkRounds : 5;
                Remember("Drank " + item.displayName + ".");
                return true;
            }

            return false;
        }

        void TryAutoDrink()
        {
            if (Data.inventory == null)
                return;

            for (int i = 0; i < Data.inventory.Count; i++)
            {
                ItemStack stack = Data.inventory[i];
                if (stack == null || stack.quantity <= 0)
                    continue;
                ItemDefinition item = Content.GetItem(stack.itemId);
                if (item == null || item.drinkDamageBonus <= 0)
                    continue;
                DrinkFromInventory(stack.itemId);
                return;
            }
        }

        public bool SetLocked(string itemId, int quality, bool locked)
        {
            ItemStack stack = FindStack(Data.inventory, itemId, quality);
            if (stack == null)
                return false;
            stack.locked = locked;
            Remember((locked ? "Locked " : "Unlocked ") + itemId + ".");
            return true;
        }

        static ItemStack FindStack(List<ItemStack> container, string itemId, int quality)
        {
            if (container == null)
                return null;
            for (int i = 0; i < container.Count; i++)
            {
                ItemStack stack = container[i];
                if (stack == null || stack.itemId != itemId || stack.quantity <= 0)
                    continue;
                if (quality >= 0 && stack.quality != quality)
                    continue;
                return stack;
            }

            return null;
        }

        public bool TryUpgradeFurnace(out string error)
        {
            bool upgraded = EstateStation.TryUpgrade(Data, out error);
            if (upgraded)
                Remember(error);
            return upgraded;
        }
    }
}
