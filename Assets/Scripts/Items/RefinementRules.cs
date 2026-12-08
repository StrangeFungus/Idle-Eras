using IdleEras.Items;

namespace IdleEras.Items
{
    /// <summary>
    /// Post-craft improvement for tools and equipment. Rates are a logged fill.
    /// Success starts at 75 percent and falls by 10 points per +N, and never goes below 5.
    /// Three failures damage the item. Repair clears the damage and keeps the current +N.
    /// </summary>
    public static class RefinementRules
    {
        public const int FailuresBeforeDamage = 3;
        public const string BronzeBarId = "bar_bronze";
        public const string LogId = "log_normal";

        public static bool CanRefine(ItemCategory category)
        {
            return category == ItemCategory.Tool || category == ItemCategory.Equipment;
        }

        public static string MaterialId(string itemId)
        {
            if (!string.IsNullOrEmpty(itemId) && itemId.IndexOf("bronze", System.StringComparison.Ordinal) >= 0)
                return BronzeBarId;
            return LogId;
        }

        public static int MaterialCost(int refinement)
        {
            if (refinement < 0)
                refinement = 0;
            return 1 + refinement;
        }

        public static int SuccessPercent(int refinement)
        {
            int chance = 75 - refinement * 10;
            if (chance < 5)
                chance = 5;
            return chance;
        }
    }
}
