using UnityEngine;

namespace IdleEras.World
{
    /// <summary>
    /// A settlement or camp the player can open from the map.
    /// The art stays biomes only. This is the clickable place.
    /// </summary>
    [CreateAssetMenu(fileName = "Location", menuName = "Idle Eras/Location")]
    public class LocationDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public string biome;
        [TextArea(2, 4)]
        public string summary;
        public string[] actionIds = new string[0];
        public string[] monsterIds = new string[0];
        [Header("Map")]
        public string mapLayerId = "present";
        public bool placedOnMap;
        public int hexColumn;
        public int hexRow;
        public string markerLetter = "";
        [Tooltip("A bank counter in this settlement. Camps and wilderness do not have one.")]
        public bool hasBank;
    }
}
