using System;
using UnityEngine;

namespace IdleEras.Core
{
    /// <summary>
    /// Bootstraps the game from the main menu scene and persists across scene loads.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public PlayerData Data { get; private set; }
        public TimeManager Clock { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Clock = GetComponent<TimeManager>();
            if (Clock == null)
                Clock = gameObject.AddComponent<TimeManager>();

            Data = SaveSystem.Load() ?? PlayerData.CreateNew();
            Clock.Apply(Data);
            SaveSystem.Save(Data);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                StampAndSave();
        }

        void OnApplicationQuit()
        {
            StampAndSave();
        }

        void StampAndSave()
        {
            if (Data == null)
                return;

            Data.offlineTimestampUtc = DateTime.UtcNow.ToString("o");
            SaveSystem.Save(Data);
        }
    }
}
