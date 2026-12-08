namespace IdleEras.Skills
{
    /// <summary>
    /// Higher-level actions start slower until mastery 10.
    /// Working default: 1.5x time at mastery 1, fading to 1x at mastery 10.
    /// Level 1 actions leave the penalty flag off.
    /// </summary>
    public static class MasterySpeed
    {
        public const int PenaltyClearsAtLevel = 10;
        public const double StartMultiplier = 1.5;

        public static double Multiplier(ActionDefinition action, int masteryLevel)
        {
            if (action == null || !action.speedPenaltyUntilMastery)
                return 1d;

            if (masteryLevel >= PenaltyClearsAtLevel)
                return 1d;

            if (masteryLevel <= 1)
                return StartMultiplier;

            double t = (masteryLevel - 1d) / (PenaltyClearsAtLevel - 1d);
            return StartMultiplier - (StartMultiplier - 1d) * t;
        }
    }
}
