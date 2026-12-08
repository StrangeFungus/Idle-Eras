using UnityEngine;

namespace IdleEras.Quests
{
    /// <summary>
    /// One quest the player can accept and turn in. Add more assets under Assets/Data/Quests.
    /// </summary>
    [CreateAssetMenu(fileName = "Quest", menuName = "Idle Eras/Quest")]
    public class QuestDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea(2, 4)]
        public string summary;
        public string requiredItemId;
        public int requiredCount = 1;
        [Tooltip("When set, the quest is a visit instead of an item delivery.")]
        public string requiredLocationId;
        [Tooltip("When kills are above zero, the quest is to defeat this monster.")]
        public string requiredMonsterId;
        public int requiredKills;
        public string rewardSkillId;
        public double rewardXp;
        public string rewardItemId;
        public int rewardItemCount;
        public string bonusItemId;
        public int bonusItemCount;
    }
}
