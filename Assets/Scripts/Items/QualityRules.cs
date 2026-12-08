using System;

namespace IdleEras.Items
{
    /// <summary>
    /// Quality is rolled when a tool or piece of equipment is crafted.
    /// Resources, food, and bars stay Normal. These weights are a logged fill, not a locked table.
    /// </summary>
    public static class QualityRules
    {
        public static bool RollsOnCraft(ItemCategory category)
        {
            return category == ItemCategory.Tool || category == ItemCategory.Equipment;
        }

        public static ItemQuality Roll(Random rng, int masteryLevel)
        {
            int bonus = Math.Max(0, masteryLevel - 1) / 5;
            int roll = (rng != null ? rng.Next(100) : 0) + bonus;
            if (roll >= 104)
                return ItemQuality.Perfect;
            if (roll >= 100)
                return ItemQuality.Masterwork;
            if (roll >= 99)
                return ItemQuality.Excellent;
            if (roll >= 97)
                return ItemQuality.Superior;
            if (roll >= 92)
                return ItemQuality.Good;
            if (roll >= 82)
                return ItemQuality.Fine;
            if (roll >= 60)
                return ItemQuality.Normal;
            return ItemQuality.Poor;
        }

        public static float SpeedMultiplier(int quality)
        {
            switch (Clamp(quality))
            {
                case ItemQuality.Poor: return 0.9f;
                case ItemQuality.Fine: return 1.05f;
                case ItemQuality.Good: return 1.1f;
                case ItemQuality.Superior: return 1.15f;
                case ItemQuality.Excellent: return 1.2f;
                case ItemQuality.Masterwork: return 1.25f;
                case ItemQuality.Perfect: return 1.3f;
                default: return 1f;
            }
        }

        public static float ValueMultiplier(int quality)
        {
            switch (Clamp(quality))
            {
                case ItemQuality.Poor: return 0.8f;
                case ItemQuality.Fine: return 1.25f;
                case ItemQuality.Good: return 1.5f;
                case ItemQuality.Superior: return 1.8f;
                case ItemQuality.Excellent: return 2.2f;
                case ItemQuality.Masterwork: return 2.8f;
                case ItemQuality.Perfect: return 3.5f;
                default: return 1f;
            }
        }

        public static string DisplayName(string displayName, int quality, int refinement)
        {
            string name = displayName ?? "";
            ItemQuality tier = Clamp(quality);
            if (tier != ItemQuality.Normal)
                name += " (" + tier + ")";
            if (refinement > 0)
                name += " +" + refinement;
            return name;
        }

        public static ItemQuality Clamp(int quality)
        {
            if (quality < (int)ItemQuality.Poor)
                return ItemQuality.Normal;
            if (quality > (int)ItemQuality.Perfect)
                return ItemQuality.Perfect;
            return (ItemQuality)quality;
        }
    }
}
