using IdleEras.Core;
using IdleEras.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IdleEras.Editor
{
    /// <summary>
    /// Saves the HUD as a prefab and puts that prefab in the scenes.
    /// Running it again does not rebuild a prefab that is already there.
    /// </summary>
    public static class HudSceneSetup
    {
        const string RowPath = "Assets/Prefabs/UI/HudRow.prefab";
        const string HudPath = "Assets/Prefabs/UI/GameHud.prefab";

        [MenuItem("Idle Eras/Create HUD Prefab")]
        public static void CreateFromMenu()
        {
            EnsureFolders();
            HudRow row = EnsureRowPrefab();
            HudController hud = EnsureHudPrefab(row);
            PlaceInScene("Assets/Scenes/MainMenu.unity", hud);
            PlaceInScene("Assets/Scenes/Estate.unity", hud);
            AssetDatabase.SaveAssets();
        }

        public static void EnsureInScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            EnsureFolders();
            HudRow row = AssetDatabase.LoadAssetAtPath<HudRow>(RowPath);
            if (row == null)
                row = EnsureRowPrefab();

            string onDisk = System.IO.File.Exists(HudPath) ? System.IO.File.ReadAllText(HudPath) : "";
            HudController hud = onDisk.Contains("m_Name: HudShellReady")
                ? AssetDatabase.LoadAssetAtPath<HudController>(HudPath)
                : null;
            if (hud == null)
                hud = EnsureHudPrefab(row);

            PlaceInScene("Assets/Scenes/MainMenu.unity", hud);
            if (System.IO.File.Exists("Assets/Scenes/Estate.unity"))
                PlaceInScene("Assets/Scenes/Estate.unity", hud);
            AssetDatabase.SaveAssets();
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
                AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        }

        static HudRow EnsureRowPrefab()
        {
            HudRow existing = AssetDatabase.LoadAssetAtPath<HudRow>(RowPath);
            if (existing != null)
                return existing;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var rowObject = new GameObject("HudRow");
            var image = rowObject.AddComponent<Image>();
            image.color = new Color(0.2f, 0.28f, 0.22f, 1f);
            var button = rowObject.AddComponent<Button>();
            button.targetGraphic = image;
            var layout = rowObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 26f;
            layout.minHeight = 26f;

            var labelObject = new GameObject("Label");
            labelObject.transform.SetParent(rowObject.transform, false);
            var labelRect = labelObject.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 2f);
            labelRect.offsetMax = new Vector2(-4f, -2f);
            var label = labelObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = 14;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;

            var row = rowObject.AddComponent<HudRow>();
            var serialized = new SerializedObject(row);
            serialized.FindProperty("labelText").objectReferenceValue = label;
            serialized.FindProperty("rowButton").objectReferenceValue = button;
            serialized.FindProperty("layoutElement").objectReferenceValue = layout;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var saved = PrefabUtility.SaveAsPrefabAsset(rowObject, RowPath).GetComponent<HudRow>();
            Object.DestroyImmediate(rowObject);
            return saved;
        }

        static HudController EnsureHudPrefab(HudRow row)
        {
            if (!System.IO.File.Exists(HudPath))
            {
                HudController.DeferBuild = true;
                HudController.SkipEventSystem = true;
                var temp = new GameObject("GameHud");
                try
                {
                    temp.AddComponent<HudController>();
                    PrefabUtility.SaveAsPrefabAsset(temp, HudPath);
                }
                finally
                {
                    HudController.DeferBuild = false;
                    HudController.SkipEventSystem = false;
                    Object.DestroyImmediate(temp);
                }
            }

            HudController.DeferBuild = true;
            GameObject contents = PrefabUtility.LoadPrefabContents(HudPath);
            try
            {
                var hud = contents.GetComponent<HudController>();
                HudController.DeferBuild = false;
                if (contents.GetComponentInChildren<Canvas>(true) == null)
                {
                    HudController.SkipEventSystem = true;
                    try
                    {
                        hud.Build(null);
                    }
                    finally
                    {
                        HudController.SkipEventSystem = false;
                    }
                }

                foreach (Transform child in contents.GetComponentsInChildren<Transform>(true))
                    child.gameObject.hideFlags = HideFlags.None;

                ClearGeneratedRows(contents.transform);
                if (Find(contents.transform, "HudShellReady") == null)
                {
                    var marker = new GameObject("HudShellReady");
                    marker.transform.SetParent(contents.transform, false);
                }

                if (contents.GetComponentInChildren<EventSystem>(true) == null)
                {
                    var events = new GameObject("EventSystem");
                    events.transform.SetParent(contents.transform, false);
                    events.AddComponent<EventSystem>();
                    events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                }

                Stamp(contents, row);
                PrefabUtility.SaveAsPrefabAsset(contents, HudPath);
            }
            finally
            {
                HudController.DeferBuild = false;
                PrefabUtility.UnloadPrefabContents(contents);
            }

            AssetDatabase.ImportAsset(HudPath);
            string written = System.IO.File.ReadAllText(HudPath);
            if (!written.Contains("m_Name: HudCanvas") || !written.Contains("m_Name: HudShellReady"))
                throw new System.InvalidOperationException("GameHud file has no canvas. File length " + written.Length + ".");

            HudController saved = AssetDatabase.LoadAssetAtPath<HudController>(HudPath);
            if (!ShellReady(saved))
                throw new System.InvalidOperationException("GameHud prefab was saved without its canvas reference.");
            return saved;
        }

        static bool ShellReady(HudController hud)
        {
            if (hud == null)
                return false;
            var serialized = new SerializedObject(hud);
            return serialized.FindProperty("hudCanvas").objectReferenceValue != null
                && serialized.FindProperty("identityText").objectReferenceValue != null
                && serialized.FindProperty("actionContent").objectReferenceValue != null;
        }

        static void Stamp(GameObject root, HudRow row)
        {
            var hud = root.GetComponent<HudController>();
            var serialized = new SerializedObject(hud);
            Set(serialized, "listRowPrefab", row);
            Set(serialized, "hudCanvas", Find<Canvas>(root.transform, "HudCanvas"));
            Set(serialized, "identityText", Find<Text>(root.transform, "Idle Eras"));
            Set(serialized, "messageText", FindUnder<Text>(root.transform, "MessagePopup", "Message"));
            Set(serialized, "statusText", FindUnder<Text>(root.transform, "BottomBar", "Status"));
            Set(serialized, "mapText", FindUnder<Text>(root.transform, "MapPlaceholder", "Map"));
            Set(serialized, "estateText", FindUnder<Text>(root.transform, "EstatePage", "Estate"));
            Set(serialized, "macroText", FindUnder<Text>(root.transform, "MacrosPage", "Macros"));
            Set(serialized, "expandLabel", FindUnder<Text>(root.transform, "Expand map", "Expand map"));
            Set(serialized, "skillContent", ContentOf(root.transform, "SkillList"));
            Set(serialized, "inventoryContent", ContentOf(root.transform, "InventoryPanel"));
            Set(serialized, "equipmentContent", ContentOf(root.transform, "EquipmentPanel"));
            Set(serialized, "actionContent", ContentOf(root.transform, "ActionScroll"));
            Set(serialized, "logsContent", ContentOf(root.transform, "LogScroll"));
            Set(serialized, "guideContent", ContentOf(root.transform, "GuideScroll"));
            Set(serialized, "menuContent", ContentOf(root.transform, "MenuScroll"));
            Set(serialized, "center", Find<RectTransform>(root.transform, "CenterView"));
            Set(serialized, "rightSidebar", Find(root.transform, "RightSidebar")?.gameObject);
            Set(serialized, "mapPage", Find(root.transform, "MapPlaceholder")?.gameObject);
            Set(serialized, "logsPage", Find(root.transform, "LogsPage")?.gameObject);
            Set(serialized, "questsPage", Find(root.transform, "QuestsPage")?.gameObject);
            Set(serialized, "achievementsPage", Find(root.transform, "AchievementsPage")?.gameObject);
            Set(serialized, "guidebookPage", Find(root.transform, "GuidebookPage")?.gameObject);
            Set(serialized, "macrosPage", Find(root.transform, "MacrosPage")?.gameObject);
            Set(serialized, "estatePage", Find(root.transform, "EstatePage")?.gameObject);
            Set(serialized, "contextMenu", Find(root.transform, "ContextMenu")?.gameObject);
            Set(serialized, "chatPanel", Find(root.transform, "ChatPanel")?.gameObject);
            Set(serialized, "guideSearch", Find<InputField>(root.transform, "GuideSearch"));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(SerializedObject serialized, string propertyName, Object value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new System.InvalidOperationException("Missing HUD field " + propertyName);
            if (value == null)
                throw new System.InvalidOperationException("HUD field " + propertyName + " has nothing to assign.");
            property.objectReferenceValue = value;
        }

        static void ClearGeneratedRows(Transform root)
        {
            string[] scrolls = { "SkillList", "InventoryPanel", "EquipmentPanel", "ActionScroll", "LogScroll", "GuideScroll", "MenuScroll" };
            for (int i = 0; i < scrolls.Length; i++)
            {
                Transform content = ContentOf(root, scrolls[i]);
                if (content == null)
                    continue;
                for (int c = content.childCount - 1; c >= 0; c--)
                    Object.DestroyImmediate(content.GetChild(c).gameObject);
            }
        }

        static Transform ContentOf(Transform root, string scrollName)
        {
            Transform scroll = Find(root, scrollName);
            if (scroll == null)
                return null;
            return scroll.Find("Viewport/Content");
        }

        static T Find<T>(Transform root, string objectName) where T : Component
        {
            T[] items = root.GetComponentsInChildren<T>(true);
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].gameObject.name == objectName)
                    return items[i];
            }

            return null;
        }

        static T FindUnder<T>(Transform root, string parentName, string objectName) where T : Component
        {
            Transform parent = Find(root, parentName);
            if (parent == null)
                return null;
            return Find<T>(parent, objectName);
        }

        static Transform Find(Transform root, string objectName)
        {
            if (root.name == objectName)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = Find(root.GetChild(i), objectName);
                if (found != null)
                    return found;
            }

            return null;
        }

        static void PlaceInScene(string scenePath, HudController prefab)
        {
            if (prefab == null || !System.IO.File.Exists(scenePath))
                return;

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            GameManager manager = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                manager = root.GetComponent<GameManager>();
                if (manager != null)
                    break;
            }

            if (manager != null)
            {
                if (manager.GetComponentInChildren<HudController>(true) == null)
                {
                    var instance = (HudController)PrefabUtility.InstantiatePrefab(prefab, scene);
                    instance.transform.SetParent(manager.transform, false);
                }

                var serialized = new SerializedObject(manager);
                serialized.FindProperty("hudPrefab").objectReferenceValue = prefab;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.SaveScene(scene);
            }

            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
