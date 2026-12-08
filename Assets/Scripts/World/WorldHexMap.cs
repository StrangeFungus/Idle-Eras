using System.Collections.Generic;
using UnityEngine;

namespace IdleEras.World
{
    [System.Serializable]
    public class HexLayerData
    {
        public string id;
        public string displayName;
        public Texture2D texture;
        public byte[] biomeIndex = new byte[0];
        public byte[] locks = new byte[0];
    }

    /// <summary>
    /// Sampled hexes for every keyed map. Built by Idle Eras/Build World Map.
    /// </summary>
    [CreateAssetMenu(fileName = "WorldHexMap", menuName = "Idle Eras/World Hex Map")]
    public class WorldHexMap : ScriptableObject
    {
        public static WorldHexMap Active;

        public BiomeRecord[] biomes = new BiomeRecord[0];
        public List<HexLayerData> layers = new List<HexLayerData>();
        [TextArea(2, 6)]
        public string placementNotes = "";

        public HexLayerData GetLayer(string id)
        {
            if (layers == null)
                return null;
            for (int i = 0; i < layers.Count; i++)
            {
                if (layers[i].id == id)
                    return layers[i];
            }

            return null;
        }

        public string BiomeAt(HexLayerData layer, int column, int row)
        {
            if (layer == null || layer.biomeIndex == null || biomes == null)
                return "";
            int index = HexCoord.Index(column, row);
            if (index < 0 || index >= layer.biomeIndex.Length)
                return "";
            int biome = layer.biomeIndex[index];
            if (biome < 0 || biome >= biomes.Length || biomes[biome] == null)
                return "";
            return biomes[biome].id;
        }

        public byte LockAt(HexLayerData layer, int column, int row)
        {
            if (layer == null || layer.locks == null)
                return BiomeLedger.LockNone;
            int index = HexCoord.Index(column, row);
            if (index < 0 || index >= layer.locks.Length)
                return BiomeLedger.LockNone;
            return layer.locks[index];
        }
    }
}
