using System.Collections.Generic;
using IdleEras.Combat;
using IdleEras.Items;
using IdleEras.Quests;
using IdleEras.Skills;
using IdleEras.World;
using UnityEngine;

namespace IdleEras.Core
{
    /// <summary>
    /// Runtime index of starter ScriptableObjects. Lives in a Resources folder so play mode can find it.
    /// </summary>
    [CreateAssetMenu(fileName = "StarterCatalog", menuName = "Idle Eras/Content Catalog")]
    public class ContentCatalog : ScriptableObject
    {
        public List<ItemDefinition> items = new List<ItemDefinition>();
        public List<ActionDefinition> actions = new List<ActionDefinition>();
        public List<MonsterDefinition> monsters = new List<MonsterDefinition>();
        public List<QuestDefinition> quests = new List<QuestDefinition>();
        public List<LocationDefinition> locations = new List<LocationDefinition>();
    }
}
