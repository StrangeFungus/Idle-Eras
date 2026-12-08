using System;

namespace IdleEras.Core
{
    /// <summary>
    /// XP required to reach a level, from data_standards.md.
    /// Level 1 is 0. Later levels use floor(L^3 / 4 + 2L^2 + 10L).
    /// The sample table in that doc does not match the formula exactly; the formula is what the doc says to implement.
    /// </summary>
    public static class SkillCurve
    {
        public const int SkillLevelCap = 200;
        public const double MasteryDifficulty = 1.33;

        public static double XpToReachLevel(int level)
        {
            if (level <= 1)
                return 0;

            double value = (level * (double)level * level) / 4d + 2d * level * level + 10d * level;
            return Math.Floor(value);
        }

        public static int SkillLevelFromXp(double xp)
        {
            return LevelFromXp(xp, SkillLevelCap, false);
        }

        /// <summary>
        /// Mastery uses the skill curve and then takes 1.33 times as much XP to reach each level.
        /// </summary>
        public static double MasteryXpToReachLevel(int level)
        {
            if (level <= 1)
                return 0;
            return Math.Floor(XpToReachLevel(level) * MasteryDifficulty);
        }

        /// <summary>
        /// Mastery has no design cap. The loop stops at 5000 only so bad data cannot run forever.
        /// </summary>
        public static int MasteryLevelFromXp(double xp)
        {
            return LevelFromXp(xp, 5000, true);
        }

        static int LevelFromXp(double xp, int maxLevel, bool mastery)
        {
            if (xp <= 0 || double.IsNaN(xp) || double.IsInfinity(xp))
                return 1;

            int level = 1;
            while (level < maxLevel && (mastery ? MasteryXpToReachLevel(level + 1) : XpToReachLevel(level + 1)) <= xp)
                level++;

            return level;
        }
    }
}
