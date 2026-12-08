using UnityEngine;

namespace IdleEras.Items
{
    public enum ItemCategory
    {
        Resource,
        Tool,
        Food,
        Equipment,
        Currency,
        Secondary,
        Other,
        Potion,
        Relic
    }

    /// <summary>
    /// Locked quality order from refinement.md.
    /// </summary>
    public enum ItemQuality
    {
        Poor,
        Normal,
        Fine,
        Good,
        Superior,
        Excellent,
        Masterwork,
        Perfect
    }

    public enum UpgradeSlotKind
    {
        Relic,
        Talisman
    }

    /// <summary>
    /// Template for an item. Instance quality, refinement, and a custom name are stored on the player's stacks later.
    /// Upgrade slots replace modular tool parts. Starter items can leave the slot list empty.
    /// </summary>
    [CreateAssetMenu(fileName = "Item", menuName = "Idle Eras/Item Definition")]
    public class ItemDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea(2, 4)]
        public string examineText;
        public ItemCategory category = ItemCategory.Resource;
        public ItemQuality defaultQuality = ItemQuality.Normal;
        [Tooltip("How many Relic or Talisman sockets this item has. Starter tools use 1. Resources use 0.")]
        public int upgradeSlotCount;
        [Tooltip("Socket types this item can hold. This is not a list of modular parts.")]
        public UpgradeSlotKind[] upgradeSlotKinds = new UpgradeSlotKind[0];
        public bool tradeable = true;
        public string sourceSkillId;
        public string sourceBiome;
        [Tooltip("Coin value used when death keeps the most valuable items. Tunable.")]
        public int baseValue;
        [Tooltip("Hitpoints restored when eaten. 0 if this is not food.")]
        public int healAmount;
        [Tooltip("Gathering speed added while this tool is equipped. 0.05 means 5 percent.")]
        public float toolSpeedBonus;
        public int startingRefinement;
        public bool canBeNamed;
        public string enchantmentId;
        [Tooltip("This item can be placed in one upgrade slot. It is a relic or talisman, not a tool part.")]
        public bool isSocketItem;
        [Tooltip("Melee damage added while this potion's effect is active.")]
        public int drinkDamageBonus;
        [Tooltip("How many of your swings the drink lasts.")]
        public int drinkRounds;
    }
}
