using System.Collections.Generic;
using System.IO;
using System.Text;
using IdleEras.World;
using UnityEditor;
using UnityEngine;

namespace IdleEras.Editor
{
    /// <summary>
    /// Copies the keyed design maps into the project and samples the 400×200 hex grid from each.
    /// </summary>
    public static class MapArtSetup
    {
        const string ArtFolder = "Assets/Art/Maps";
        const string AssetPath = "Assets/Resources/WorldHexMap.asset";

        struct LayerSource
        {
            public string id;
            public string displayName;
            public string file;
        }

        static readonly LayerSource[] Sources =
        {
            new LayerSource { id = "present", displayName = "Present", file = "present_design_map_keyed.jpg" },
            new LayerSource { id = "past", displayName = "Past", file = "past_design_map_keyed.jpg" },
            new LayerSource { id = "future", displayName = "Future", file = "future_design_map_keyed.jpg" },
            new LayerSource { id = "ocean", displayName = "Ocean", file = "ocean_zones_map_keyed.jpg" },
            new LayerSource { id = "feywild", displayName = "Feywild", file = "feywild_map_keyed.jpg" },
            new LayerSource { id = "shadow", displayName = "Shadow Realm", file = "shadow_realm_map_keyed.jpg" },
            new LayerSource { id = "astral", displayName = "Astral Plane", file = "astral_plane_map_keyed.jpg" },
            new LayerSource { id = "infernal", displayName = "Infernal Wastes", file = "infernal_wastes_map_keyed.jpg" },
            new LayerSource { id = "elemental_earth", displayName = "Elemental Earth", file = "elemental_earth_map_keyed.jpg" },
            new LayerSource { id = "elemental_fire", displayName = "Elemental Fire", file = "elemental_fire_map_keyed.jpg" },
            new LayerSource { id = "elemental_water", displayName = "Elemental Water", file = "elemental_water_map_keyed.jpg" },
            new LayerSource { id = "elemental_air", displayName = "Elemental Air", file = "elemental_air_map_keyed.jpg" },
            new LayerSource { id = "cursed", displayName = "Cursed Lands", file = "cursed_lands_map_keyed.jpg" }
        };

        [MenuItem("Idle Eras/Build World Map")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art"))
                AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder(ArtFolder))
                AssetDatabase.CreateFolder("Assets/Art", "Maps");
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            string designFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Design", "maps"));
            BiomeRecord[] biomes = BiomeLedger.CreateRecords();
            var map = AssetDatabase.LoadAssetAtPath<WorldHexMap>(AssetPath);
            if (map == null)
            {
                map = ScriptableObject.CreateInstance<WorldHexMap>();
                AssetDatabase.CreateAsset(map, AssetPath);
            }

            map.biomes = biomes;
            map.layers = new List<HexLayerData>();
            var notes = new StringBuilder();

            for (int i = 0; i < Sources.Length; i++)
            {
                string source = Path.Combine(designFolder, Sources[i].file);
                string dest = ArtFolder + "/" + Sources[i].file;
                Texture2D texture = ImportTexture(source, dest);
                HexLayerData layer = Sample(Sources[i].id, Sources[i].displayName, texture, biomes);
                map.layers.Add(layer);
                if (Sources[i].id == "present")
                    notes.Append(CountLine(layer, biomes));
            }

            PlaceSettlements(map, notes);
            map.placementNotes = notes.ToString();
            WorldHexMap.Active = map;
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssets();
        }

        static Texture2D ImportTexture(string source, string dest)
        {
            if (!File.Exists(source))
                throw new FileNotFoundException("Keyed map was not found.", source);

            string fullDest = Path.Combine(Directory.GetParent(Application.dataPath).FullName, dest);
            bool copy = !File.Exists(fullDest) || File.GetLastWriteTimeUtc(source) > File.GetLastWriteTimeUtc(fullDest);
            if (copy)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(fullDest));
                File.Copy(source, fullDest, true);
                AssetDatabase.ImportAsset(dest);
            }

            var importer = AssetImporter.GetAtPath(dest) as TextureImporter;
            if (importer == null)
                throw new IOException("Could not import " + dest);

            bool dirty = false;
            if (!importer.isReadable || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.wrapMode != TextureWrapMode.Repeat || importer.npotScale != TextureImporterNPOTScale.None
                || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.isReadable = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
                dirty = true;
            }

            if (!dirty && copy)
                AssetDatabase.ImportAsset(dest);

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
            if (texture == null)
                throw new IOException("Texture failed to load: " + dest);
            return texture;
        }

        static HexLayerData Sample(string id, string displayName, Texture2D texture, BiomeRecord[] biomes)
        {
            Color32[] pixels = texture.GetPixels32();
            int width = texture.width;
            int height = texture.height;
            int count = HexCoord.Columns * HexCoord.Rows;
            var layer = new HexLayerData
            {
                id = id,
                displayName = displayName,
                texture = texture,
                biomeIndex = new byte[count],
                locks = new byte[count]
            };

            float columnSpacing = width / (float)HexCoord.Columns;
            float rowSpacing = height / (float)HexCoord.Rows;
            float reach = Mathf.Min(columnSpacing, rowSpacing) * 0.28f;
            int rivers = IndexOf(biomes, "rivers");
            int riverlands = IndexOf(biomes, "riverlands");
            var votes = new int[biomes.Length];

            for (int row = 0; row < HexCoord.Rows; row++)
            {
                for (int column = 0; column < HexCoord.Columns; column++)
                {
                    for (int v = 0; v < votes.Length; v++)
                        votes[v] = 0;
                    Vector2 center = HexCoord.Center(column, row, width, height);
                    Vote(pixels, width, height, biomes, votes, center.x, center.y);
                    Vote(pixels, width, height, biomes, votes, center.x + reach, center.y);
                    Vote(pixels, width, height, biomes, votes, center.x - reach, center.y);
                    Vote(pixels, width, height, biomes, votes, center.x, center.y + reach);
                    Vote(pixels, width, height, biomes, votes, center.x, center.y - reach);
                    int winner = 0;
                    int best = -1;
                    for (int v = 0; v < votes.Length; v++)
                    {
                        if (votes[v] > best)
                        {
                            best = votes[v];
                            winner = v;
                        }
                    }

                    winner = KeepThinWater(votes, biomes, winner, rivers);
                    winner = KeepThinWater(votes, biomes, winner, riverlands);

                    int index = HexCoord.Index(column, row);
                    layer.biomeIndex[index] = (byte)winner;
                    layer.locks[index] = biomes[winner] != null ? biomes[winner].lockKind : BiomeLedger.LockNone;
                }
            }

            return layer;
        }

        static int KeepThinWater(int[] votes, BiomeRecord[] biomes, int winner, int thin)
        {
            if (thin < 0 || votes[thin] < 2 || winner == thin)
                return winner;
            BiomeRecord current = biomes[winner];
            if (current != null && current.water)
                return winner;
            return thin;
        }

        static void Vote(Color32[] pixels, int width, int height, BiomeRecord[] biomes, int[] votes, float x, float yFromTop)
        {
            int px = HexCoord.Mod(Mathf.RoundToInt(x), width);
            int py = height - 1 - HexCoord.Mod(Mathf.RoundToInt(yFromTop), height);
            Color32 color = pixels[py * width + px];
            BiomeRecord record = BiomeLedger.Nearest(biomes, color);
            int index = IndexOf(biomes, record != null ? record.id : "");
            if (index >= 0)
                votes[index]++;
        }

        static int IndexOf(BiomeRecord[] biomes, string id)
        {
            for (int i = 0; i < biomes.Length; i++)
            {
                if (biomes[i] != null && biomes[i].id == id)
                    return i;
            }

            return -1;
        }

        static string CountLine(HexLayerData layer, BiomeRecord[] biomes)
        {
            int grass = IndexOf(biomes, "grasslands");
            int ocean = IndexOf(biomes, "open_ocean");
            int deep = IndexOf(biomes, "deep_ocean");
            int forest = IndexOf(biomes, "temperate_forests");
            int hills = IndexOf(biomes, "hills");
            int grassCount = 0;
            int oceanCount = 0;
            int forestCount = 0;
            int hillCount = 0;
            int blocked = 0;
            for (int i = 0; i < layer.biomeIndex.Length; i++)
            {
                int biome = layer.biomeIndex[i];
                if (biome == grass)
                    grassCount++;
                if (biome == ocean || biome == deep)
                    oceanCount++;
                if (biome == forest)
                    forestCount++;
                if (biome == hills)
                    hillCount++;
                if (layer.locks[i] != BiomeLedger.LockNone)
                    blocked++;
            }

            return "present hexes grass=" + grassCount + " ocean=" + oceanCount + " forest=" + forestCount + " hills=" + hillCount + " blocked=" + blocked + ". ";
        }

        static void PlaceSettlements(WorldHexMap map, StringBuilder notes)
        {
            HexLayerData present = map.GetLayer("present");
            Place("millbrook", present, map, notes, true, "grasslands");
            Place("oakshade", present, map, notes, false, "temperate_forests");
            Place("riverwatch", present, map, notes, false, "riverlands", "rivers");
            Place("hillfort", present, map, notes, false, "hills");
        }

        static void Place(string locationId, HexLayerData layer, WorldHexMap map, StringBuilder notes, bool nearWater, string biomeId, string besideBiome = "")
        {
            string path = "Assets/Data/Locations/" + locationId + ".asset";
            LocationDefinition location = AssetDatabase.LoadAssetAtPath<LocationDefinition>(path);
            if (location == null || layer == null)
            {
                notes.Append(locationId).Append(" missing. ");
                return;
            }

            int found = nearWater ? FindNearWater(layer, map, biomeId) : FindEnterable(map, layer, biomeId);
            if (found < 0 && !string.IsNullOrEmpty(besideBiome))
                found = FindBeside(layer, map, besideBiome);
            if (found < 0)
                found = FindEnterable(map, layer, biomeId);
            if (found < 0)
            {
                notes.Append(locationId).Append(" had no ").Append(biomeId).Append(" hex. ");
                return;
            }

            location.mapLayerId = "present";
            location.placedOnMap = true;
            location.hexColumn = found % HexCoord.Columns;
            location.hexRow = found / HexCoord.Columns;
            location.markerLetter = MarkerLetter(locationId);
            EditorUtility.SetDirty(location);
            notes.Append(location.displayName).Append(" at ").Append(location.hexColumn).Append(",").Append(location.hexRow).Append(". ");
        }

        static string MarkerLetter(string locationId)
        {
            if (locationId == "millbrook")
                return "M";
            if (locationId == "oakshade")
                return "O";
            if (locationId == "riverwatch")
                return "R";
            if (locationId == "hillfort")
                return "H";
            return "?";
        }

        static int FindEnterable(WorldHexMap map, HexLayerData layer, string biomeId)
        {
            int wanted = IndexOf(map.biomes, biomeId);
            for (int i = 0; i < layer.biomeIndex.Length; i++)
            {
                if (wanted >= 0 && layer.biomeIndex[i] == wanted && layer.locks[i] == BiomeLedger.LockNone)
                    return i;
            }

            return -1;
        }

        static int FindNearWater(HexLayerData layer, WorldHexMap map, string biomeId)
        {
            int best = -1;
            int bestWater = 0;
            int[] columns = new int[6];
            int[] rows = new int[6];
            for (int row = 0; row < HexCoord.Rows; row++)
            {
                for (int column = 0; column < HexCoord.Columns; column++)
                {
                    int index = HexCoord.Index(column, row);
                    if (map.BiomeAt(layer, column, row) != biomeId || layer.locks[index] != BiomeLedger.LockNone)
                        continue;
                    HexCoord.NeighborColumns(column, row, columns);
                    HexCoord.NeighborRows(column, row, rows);
                    int water = 0;
                    for (int n = 0; n < 6; n++)
                    {
                        BiomeRecord record = BiomeLedger.Find(map.biomes, map.BiomeAt(layer, columns[n], rows[n]));
                        if (record != null && record.water)
                            water++;
                    }

                    if (water > bestWater)
                    {
                        bestWater = water;
                        best = index;
                    }
                }
            }

            return bestWater > 0 ? best : -1;
        }

        static int FindBeside(HexLayerData layer, WorldHexMap map, string neighborBiome)
        {
            int[] columns = new int[6];
            int[] rows = new int[6];
            int best = -1;
            int bestHits = 0;
            for (int row = 0; row < HexCoord.Rows; row++)
            {
                for (int column = 0; column < HexCoord.Columns; column++)
                {
                    int index = HexCoord.Index(column, row);
                    if (layer.locks[index] != BiomeLedger.LockNone)
                        continue;
                    BiomeRecord self = BiomeLedger.Find(map.biomes, map.BiomeAt(layer, column, row));
                    if (self == null || self.water || self.lockKind != BiomeLedger.LockNone)
                        continue;
                    HexCoord.NeighborColumns(column, row, columns);
                    HexCoord.NeighborRows(column, row, rows);
                    int hits = 0;
                    for (int n = 0; n < 6; n++)
                    {
                        if (map.BiomeAt(layer, columns[n], rows[n]) == neighborBiome)
                            hits++;
                    }

                    if (hits > bestHits)
                    {
                        bestHits = hits;
                        best = index;
                    }
                }
            }

            return bestHits > 0 ? best : -1;
        }
    }
}
