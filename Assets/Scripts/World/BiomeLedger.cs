using System.Collections.Generic;
using UnityEngine;

namespace IdleEras.World
{
    /// <summary>
    /// Colors from Design/world/biome_color_key.md. Matching uses nearest color because the keyed JPEG is not pixel-exact.
    /// </summary>
    public static class BiomeLedger
    {
        public const byte LockNone = 0;
        public const byte LockVoid = 1;
        public const byte LockSealed = 2;
        public const byte LockImpassable = 3;

        public static BiomeRecord[] CreateRecords()
        {
            var list = new List<BiomeRecord>
            {
                Land("grasslands", "Grasslands / Plains", 124, 179, 66, "safe", "Softwood, herbs, small game, and villages."),
                Land("riverlands", "Riverlands / Floodplains", 139, 195, 74, "safe", "Fish, crops, riverside herbs, and trading posts."),
                Land("temperate_forests", "Temperate Forests", 46, 125, 50, "watch", "Hardwood, nests, and the occasional bandit camp."),
                Land("hills", "Hills & Foothills", 156, 204, 101, "watch", "Early ore, stone, and bandit camps."),
                Land("rocky_coasts", "Rocky Coasts & Cliffs", 120, 144, 156, "watch", "Minerals, bird nests, and cliff paths."),
                Land("islands", "Island Archipelagos", 102, 187, 106, "safe", "Coastal fish, wrecks, and small ports."),
                Land("savanna", "Savanna / Steppe", 192, 202, 51, "watch", "Large game, scattered trees, and herding camps."),
                Land("swamps", "Swamps / Marshes", 85, 139, 47, "high", "Bog herbs, bog iron, and hidden camps."),
                Land("mangrove", "Mangrove Coasts", 51, 105, 30, "watch", "Unique wood, fish, and stilt villages."),
                Land("boreal", "Coniferous / Boreal Forests", 27, 94, 32, "watch", "Cold woods, resin, and logging camps."),
                Land("jungles", "Jungles / Rainforests", 0, 77, 64, "high", "Exotic woods, rare herbs, and dangerous wildlife."),
                Land("mountains", "Mountains & Highlands", 109, 76, 65, "high", "Ores, gems, and mining towns."),
                Land("alpine", "Alpine Meadows", 174, 213, 129, "watch", "High herbs, rare flowers, and seasonal camps."),
                Land("deserts", "Deserts", 215, 204, 200, "high", "Salts, oasis crops, and scarce water."),
                Land("badlands", "Badlands / Canyons", 161, 136, 127, "high", "Minerals, ruins, and hard travel."),
                Land("tundra", "Tundra / Arctic", 236, 239, 241, "high", "Sparse game and cold-weather camps."),
                Land("volcanic", "Surface Volcanic Fields", 191, 54, 12, "high", "Ash, obsidian, and vent fields."),
                Land("snow", "Snow / Ice Caps", 255, 255, 255, "high", "Ice, peaks, and little cover."),
                Water("shallow", "Shallow / Reefs", 79, 195, 247, "safe", "Reefs, shellfish, and coastal fishing."),
                Water("rivers", "Rivers / Lakes", 41, 182, 246, "safe", "Fresh water, river fish, and ferry points."),
                Water("open_ocean", "Open Ocean", 2, 119, 189, "safe", "Open water. Sailing comes later."),
                Water("deep_ocean", "Deep Ocean", 1, 87, 155, "high", "Deep water. Not a place to stop yet."),
                Water("kelp", "Kelp Forests", 0, 131, 143, "watch", "Kelp, fish, and tangled channels."),
                Water("ice_shelf", "Ice Shelf / Polar", 179, 229, 252, "high", "Pack ice and polar water."),
                Special("void", "Void", 0, 0, 0, LockVoid, "There is no hex here."),
                Special("sealed", "Sealed", 33, 33, 33, LockSealed, "Sealed until a quest, event, or key opens it."),
                Special("impassable", "Impassable", 66, 66, 66, LockImpassable, "A cliff, boulder field, or collapsed path blocks the way.")
            };
            return list.ToArray();
        }

        public static BiomeRecord Nearest(BiomeRecord[] records, Color32 color)
        {
            BiomeRecord best = records[0];
            int bestDistance = int.MaxValue;
            for (int i = 0; i < records.Length; i++)
            {
                int dr = color.r - records[i].red;
                int dg = color.g - records[i].green;
                int db = color.b - records[i].blue;
                int distance = dr * dr + dg * dg + db * db;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = records[i];
                }
            }

            return best;
        }

        public static BiomeRecord Find(BiomeRecord[] records, string id)
        {
            if (records == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < records.Length; i++)
            {
                if (records[i].id == id)
                    return records[i];
            }

            return null;
        }

        public static bool CanEnter(byte lockKind)
        {
            return lockKind == LockNone;
        }

        static BiomeRecord Land(string id, string name, byte r, byte g, byte b, string risk, string activities)
        {
            return new BiomeRecord { id = id, displayName = name, red = r, green = g, blue = b, risk = risk, activities = activities, lockKind = LockNone };
        }

        static BiomeRecord Water(string id, string name, byte r, byte g, byte b, string risk, string activities)
        {
            return new BiomeRecord { id = id, displayName = name, red = r, green = g, blue = b, risk = risk, activities = activities, lockKind = LockNone, water = true };
        }

        static BiomeRecord Special(string id, string name, byte r, byte g, byte b, byte lockKind, string activities)
        {
            return new BiomeRecord { id = id, displayName = name, red = r, green = g, blue = b, risk = "safe", activities = activities, lockKind = lockKind };
        }
    }

    [System.Serializable]
    public class BiomeRecord
    {
        public string id;
        public string displayName;
        public byte red;
        public byte green;
        public byte blue;
        public string risk;
        public string activities;
        public byte lockKind;
        public bool water;
    }
}
