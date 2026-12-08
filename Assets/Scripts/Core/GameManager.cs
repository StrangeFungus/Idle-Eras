using System;
using IdleEras.Combat;
using IdleEras.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        public GameSession Session { get; private set; }

        [SerializeField] HudController hudPrefab;

        float saveTimer;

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
            DeathRules.ExpireIfNeeded(Data, DateTime.UtcNow);
            Session = new GameSession(Data, ContentDatabase.LoadRuntime(), new System.Random());
            Session.ApplyPendingOffline();

            if (GetComponentInChildren<HudController>(true) == null)
            {
                if (hudPrefab != null)
                    Instantiate(hudPrefab, transform);
                else
                    gameObject.AddComponent<HudController>();
            }

            SaveSystem.Save(Data);
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void Start()
        {
            ApplyStationFromScene(SceneManager.GetActiveScene().name);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyStationFromScene(scene.name);
        }

        void ApplyStationFromScene(string sceneName)
        {
            if (Data == null)
                return;

            Data.stationMode = sceneName == "Estate" ? 1 : 0;
        }

        void Update()
        {
            if (Session == null)
                return;

            Session.Tick(Time.deltaTime);
            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer < 15f)
                return;

            saveTimer = 0f;
            StampAndSave();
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
