using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace IdleEras.Core
{
    /// <summary>
    /// JSON save in Application.persistentDataPath so the same path works in the editor,
    /// Windows Standalone, and WebGL (IndexedDB). WebGL writes are flushed after each save.
    /// </summary>
    public static class SaveSystem
    {
        public const string FileName = "idle_eras_save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static void Save(PlayerData data)
        {
            Save(data, SavePath);
        }

        public static void Save(PlayerData data, string path)
        {
            if (data == null || string.IsNullOrEmpty(path))
                return;

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(path, JsonUtility.ToJson(data, true));
            if (path == SavePath)
                FlushWebGl();
        }

        public static PlayerData Load()
        {
            return Load(SavePath);
        }

        public static PlayerData Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            string json = File.ReadAllText(path);
            PlayerData data = JsonUtility.FromJson<PlayerData>(json);
            if (data == null)
                return null;

            Repair(data);
            return data;
        }

        public static void Repair(PlayerData data)
        {
            if (data.skills == null)
                data.skills = new System.Collections.Generic.List<SkillProgress>();
            if (data.inventory == null)
                data.inventory = new System.Collections.Generic.List<ItemStack>();
            if (data.bank == null)
                data.bank = new System.Collections.Generic.List<ItemStack>();
            if (data.estateStorage == null)
                data.estateStorage = new System.Collections.Generic.List<ItemStack>();
            if (data.gearsets == null)
                data.gearsets = new System.Collections.Generic.List<GearsetSave>();
            if (data.deathPile == null)
                data.deathPile = new System.Collections.Generic.List<ItemStack>();
            if (data.discoveredLocations == null)
                data.discoveredLocations = new System.Collections.Generic.List<string>();
            if (data.kills == null)
                data.kills = new System.Collections.Generic.List<KillRecord>();
            if (data.questProgress == null)
                data.questProgress = new System.Collections.Generic.List<string>();
            if (data.titles == null)
                data.titles = new System.Collections.Generic.List<string>();
            if (data.badges == null)
                data.badges = new System.Collections.Generic.List<string>();
            if (data.supporterCosmetics == null)
                data.supporterCosmetics = new System.Collections.Generic.List<string>();

            for (int i = 0; i < data.gearsets.Count; i++)
            {
                if (data.gearsets[i].slots == null)
                    data.gearsets[i].slots = new System.Collections.Generic.List<GearSlotSave>();
            }

            if (data.saveVersion < 2)
            {
                NormalizeLegacyQuality(data.inventory);
                NormalizeLegacyQuality(data.bank);
                NormalizeLegacyQuality(data.estateStorage);
                NormalizeLegacyQuality(data.deathPile);
                for (int i = 0; i < data.gearsets.Count; i++)
                {
                    System.Collections.Generic.List<GearSlotSave> slots = data.gearsets[i].slots;
                    for (int s = 0; s < slots.Count; s++)
                        slots[s].quality = (int)IdleEras.Items.ItemQuality.Normal;
                }

                data.saveVersion = 2;
            }

            data.RefreshLevels();
        }

        static void NormalizeLegacyQuality(System.Collections.Generic.List<ItemStack> stacks)
        {
            if (stacks == null)
                return;

            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i] != null)
                    stacks[i].quality = (int)IdleEras.Items.ItemQuality.Normal;
            }
        }

        static void FlushWebGl()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            IdleEras_SyncFS();
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void IdleEras_SyncFS();
#endif
    }
}
