using System.Collections.Generic;
using IdleEras.Skills;
using UnityEngine;

namespace IdleEras.Combat
{
    /// <summary>
    /// One monster. Drop rows use the same tier chances as gathering actions.
    /// Combat level can be a range (goblins are 2–8). combatLevel is the single number used by the fight stub.
    /// </summary>
    [CreateAssetMenu(fileName = "Monster", menuName = "Idle Eras/Monster Definition")]
    public class MonsterDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public int combatLevel = 1;
        public int combatLevelMin = 1;
        public int combatLevelMax = 1;
        public int hitpoints = 5;
        public int attack = 1;
        public int defence = 1;
        public float attackIntervalSeconds = 3f;
        public float meleeXp = 10f;
        public string biomeNote;
        public List<SecondaryDrop> drops = new List<SecondaryDrop>();
    }
}
