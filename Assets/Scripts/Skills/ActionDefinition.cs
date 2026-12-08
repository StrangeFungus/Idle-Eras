using System;
using System.Collections.Generic;
using IdleEras.Items;
using UnityEngine;

namespace IdleEras.Skills
{
    public enum DropTier
    {
        Common,
        Uncommon,
        Rare,
        VeryRare,
        Legendary
    }

    [Serializable]
    public class ItemAmount
    {
        public ItemDefinition item;
        public int quantity = 1;
    }

    [Serializable]
    public class SecondaryDrop
    {
        public ItemDefinition item;
        public int quantity = 1;
        public DropTier tier = DropTier.Common;
        [Range(0f, 100f)]
        public float chancePercent = 20f;
        [Tooltip("Design note for this roll, such as a quality upgrade that is not a separate item.")]
        public string note;
    }

    /// <summary>
    /// One gather, process, or repeatable action. Secondary chances use the tiers in data_standards.md.
    /// </summary>
    [CreateAssetMenu(fileName = "Action", menuName = "Idle Eras/Action Definition")]
    public class ActionDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public string skillId;
        public int levelRequirement = 1;
        public float baseTimeSeconds = 3f;
        public float baseXp;
        public float masteryXp;
        public List<ItemAmount> inputs = new List<ItemAmount>();
        public List<ItemAmount> primaryOutputs = new List<ItemAmount>();
        public List<SecondaryDrop> secondaryDrops = new List<SecondaryDrop>();
        public bool speedPenaltyUntilMastery;
        public bool estateOnly;
        public bool clearsPlot;
        public List<string> biomeTags = new List<string>();
        public List<string> eraTags = new List<string>();

        public float MasteryXpPerAction => masteryXp > 0f ? masteryXp : baseXp;

        public static bool ChanceIsInsideTier(DropTier tier, float chancePercent)
        {
            switch (tier)
            {
                case DropTier.Common: return chancePercent >= 15f && chancePercent <= 25f;
                case DropTier.Uncommon: return chancePercent >= 5f && chancePercent <= 12f;
                case DropTier.Rare: return chancePercent >= 1f && chancePercent <= 4f;
                case DropTier.VeryRare: return chancePercent >= 0.1f && chancePercent <= 0.5f;
                case DropTier.Legendary: return chancePercent >= 0.01f && chancePercent <= 0.05f;
                default: return false;
            }
        }
    }
}
