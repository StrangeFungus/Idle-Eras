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
            if (data == null)
                return;

            string path = SavePath;
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(path, JsonUtility.ToJson(data, true));
            FlushWebGl();
        }

        public static PlayerData Load()
        {
            string path = SavePath;
            if (!File.Exists(path))
                return null;

            string json = File.ReadAllText(path);
            PlayerData data = JsonUtility.FromJson<PlayerData>(json);
            if (data == null)
                return null;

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

            data.RefreshLevels();
            return data;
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
