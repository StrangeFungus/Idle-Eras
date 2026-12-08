using IdleEras.Core;

namespace IdleEras.Combat
{
    /// <summary>
    /// First-sprint melee numbers. The design has no starter HP or damage formula yet.
    /// Level 1 is 10 HP and 2 damage, so a goblin (12 HP, attack 4) is a short fight that needs food.
    /// </summary>
    public static class CombatRules
    {
        public static int MaxHp(PlayerData data)
        {
            int level = 1;
            if (data != null)
            {
                SkillProgress skill = data.GetSkill(SkillIds.Hitpoints);
                if (skill != null)
                    level = skill.level;
            }

            return 10 + (level - 1) * 3;
        }

        public static int PlayerDamage(PlayerData data)
        {
            int level = 1;
            if (data != null)
            {
                SkillProgress skill = data.GetSkill(SkillIds.Melee);
                if (skill != null)
                    level = skill.level;
            }

            int damage = 2 + (level - 1);
            if (data != null && data.attackPotionRounds > 0)
                damage += data.attackPotionDamage;
            return damage < 1 ? 1 : damage;
        }

        /// <summary>
        /// Logged fill. 80 percent, plus 8 points per level of advantage, clamped to 25–95.
        /// A hit is never certain.
        /// </summary>
        public static int HitChance(int attackerLevel, int defenderLevel)
        {
            int chance = 80 + (attackerLevel - defenderLevel) * 8;
            if (chance < 25)
                chance = 25;
            if (chance > 95)
                chance = 95;
            return chance;
        }

        public static int SkillLevel(PlayerData data, string skillId)
        {
            if (data == null)
                return 1;
            SkillProgress skill = data.GetSkill(skillId);
            if (skill == null || skill.level < 1)
                return 1;
            return skill.level;
        }
    }
}
