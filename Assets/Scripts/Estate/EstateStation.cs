using IdleEras.Core;

namespace IdleEras.Estate
{
    /// <summary>
    /// One furnace/anvil. Estate blacksmithing is faster than a world station.
    /// Upgrades cost logs and bronze bars only (no gold) and scale linearly.
    /// </summary>
    public static class EstateStation
    {
        public const int MaxLevel = 10;
        public const double BonusPerLevel = 0.10;
        public const string LogItemId = "log_normal";
        public const string BarItemId = "bar_bronze";

        public static double SpeedDivisor(int furnaceLevel)
        {
            if (furnaceLevel <= 0)
                return 1d;
            return 1d + BonusPerLevel * furnaceLevel;
        }

        public static int LogCost(int currentLevel)
        {
            return 10 * (currentLevel + 1);
        }

        public static int BarCost(int currentLevel)
        {
            return 2 * (currentLevel + 1);
        }

        public static bool TryUpgrade(PlayerData data, out string error)
        {
            error = "";
            if (data == null)
            {
                error = "No save.";
                return false;
            }

            if (data.estateFurnaceLevel >= MaxLevel)
            {
                error = "Furnace is at the sprint cap.";
                return false;
            }

            int logs = LogCost(data.estateFurnaceLevel);
            int bars = BarCost(data.estateFurnaceLevel);
            int haveLogs = data.GetItemQuantity(data.inventory, LogItemId);
            int haveBars = data.GetItemQuantity(data.inventory, BarItemId);
            if (haveLogs < logs || haveBars < bars)
            {
                error = "Need " + logs + " Logs and " + bars + " Bronze bars in the inventory.";
                return false;
            }

            data.SetItemQuantity(data.inventory, LogItemId, haveLogs - logs);
            data.SetItemQuantity(data.inventory, BarItemId, haveBars - bars);
            data.estateFurnaceLevel++;

            SkillProgress construction = data.GetSkill(SkillIds.Construction);
            double xp = (construction != null ? construction.xp : 0d) + 25d * data.estateFurnaceLevel;
            data.SetSkillXp(SkillIds.Construction, xp);
            error = "Furnace is now level " + data.estateFurnaceLevel + ".";
            return true;
        }
    }
}
