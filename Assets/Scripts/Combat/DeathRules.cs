using System;
using System.Collections.Generic;
using System.Globalization;
using IdleEras.Core;
using IdleEras.Items;

namespace IdleEras.Combat
{
    /// <summary>
    /// Gearsets, bank, and estate storage stay. Inventory keeps the 6 most valuable
    /// individual items (a stack can be split). Dropped items last 3 hours in this stub, then are lost in solo.
    /// </summary>
    public static class DeathRules
    {
        public const int KeptItemCount = 6;
        public const double RecoveryHours = 3d;

        public static void Apply(PlayerData data, ContentDatabase content, DateTime utcNow)
        {
            if (data == null)
                return;

            if (data.inventory == null)
                data.inventory = new List<ItemStack>();
            if (data.deathPile == null)
                data.deathPile = new List<ItemStack>();

            var ranked = new List<ItemStack>(data.inventory);
            ranked.Sort((a, b) =>
            {
                int valueA = UnitValue(content, a);
                int valueB = UnitValue(content, b);
                int byValue = valueB.CompareTo(valueA);
                if (byValue != 0)
                    return byValue;
                return string.CompareOrdinal(a.itemId, b.itemId);
            });

            var kept = new List<ItemStack>();
            var dropped = new List<ItemStack>();
            int slots = KeptItemCount;
            for (int i = 0; i < ranked.Count; i++)
            {
                ItemStack stack = ranked[i];
                if (stack == null || stack.quantity <= 0 || string.IsNullOrEmpty(stack.itemId))
                    continue;

                int keep = slots > 0 ? Math.Min(stack.quantity, slots) : 0;
                int drop = stack.quantity - keep;
                if (keep > 0)
                {
                    kept.Add(Copy(stack, keep));
                    slots -= keep;
                }

                if (drop > 0)
                    dropped.Add(Copy(stack, drop));
            }

            data.inventory = kept;
            data.deathPile = dropped;
            data.deathPileExpiresUtc = dropped.Count > 0
                ? utcNow.AddHours(RecoveryHours).ToString("o")
                : "";
            data.deathLocationId = dropped.Count > 0 ? data.currentLocationId ?? "" : "";
            data.playerHp = CombatRules.MaxHp(data);
            data.activeMonsterId = "";
            data.monsterHp = 0;
            data.activeActionId = "";
            data.actionProgressSeconds = 0;
        }

        public static bool ExpireIfNeeded(PlayerData data, DateTime utcNow)
        {
            if (data == null || data.deathPile == null || data.deathPile.Count == 0)
                return false;

            if (!TryReadExpiry(data, out DateTime expiry) || utcNow < expiry)
                return false;

            data.deathPile.Clear();
            data.deathPileExpiresUtc = "";
            data.deathLocationId = "";
            return true;
        }

        public static bool TryRecover(PlayerData data, DateTime utcNow)
        {
            if (data == null || data.deathPile == null || data.deathPile.Count == 0)
                return false;

            if (TryReadExpiry(data, out DateTime expiry) && utcNow >= expiry)
                return false;

            if (data.inventory == null)
                data.inventory = new List<ItemStack>();

            for (int i = 0; i < data.deathPile.Count; i++)
            {
                ItemStack stack = data.deathPile[i];
                if (stack == null || stack.quantity <= 0)
                    continue;
                data.AddStack(data.inventory, stack.itemId, stack.quantity, stack.quality, stack.refinement, stack.refineFailures, stack.damaged, stack.socketItemId, stack.locked);
            }

            data.deathPile.Clear();
            data.deathPileExpiresUtc = "";
            data.deathLocationId = "";
            return true;
        }

        static int UnitValue(ContentDatabase content, ItemStack stack)
        {
            if (stack == null || content == null)
                return 0;
            return (int)Math.Round(content.ItemValue(stack.itemId) * QualityRules.ValueMultiplier(stack.quality));
        }

        static ItemStack Copy(ItemStack stack, int quantity)
        {
            return new ItemStack
            {
                itemId = stack.itemId,
                quantity = quantity,
                quality = stack.quality,
                refinement = stack.refinement,
                refineFailures = stack.refineFailures,
                damaged = stack.damaged,
                socketItemId = stack.socketItemId ?? "",
                locked = stack.locked
            };
        }

        static bool TryReadExpiry(PlayerData data, out DateTime expiry)
        {
            return DateTime.TryParse(data.deathPileExpiresUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out expiry);
        }
    }
}
