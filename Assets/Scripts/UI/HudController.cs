using System.Text;
using IdleEras.Combat;
using IdleEras.Core;
using IdleEras.Items;
using IdleEras.Quests;
using IdleEras.Skills;
using IdleEras.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IdleEras.UI
{
    /// <summary>
    /// Layout from Design/systems/ui.md. The shell lives on Assets/Prefabs/UI/GameHud.prefab.
    /// so panels, colors, and anchors can be edited in the scene. Lists reuse HudRow.prefab.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        const float TopHeight = 48f;
        const float MessageHeight = 26f;
        const float BottomHeight = 100f;
        const float LeftWidth = 188f;
        const float RightWidth = 360f;

        Font font; // assigned in Build from LegacyRuntime.ttf

        [Header("Shell")]
        [SerializeField] Canvas hudCanvas;
        [SerializeField] HudRow listRowPrefab;

        [Header("Text")]
        [SerializeField] Text identityText;
        [SerializeField] Text messageText;
        [SerializeField] Text statusText;
        [SerializeField] Text mapText;
        [SerializeField] Text estateText;
        [SerializeField] Text macroText;
        [SerializeField] Text expandLabel;

        [Header("Lists")]
        [SerializeField] Transform skillContent;
        [SerializeField] Transform inventoryContent;
        [SerializeField] Transform equipmentContent;
        [SerializeField] Transform actionContent;
        [SerializeField] Transform logsContent;
        [SerializeField] Transform guideContent;
        [SerializeField] Transform menuContent;

        [Header("Pages")]
        [SerializeField] RectTransform center;
        [SerializeField] GameObject rightSidebar;
        [SerializeField] GameObject mapPage;
        [SerializeField] GameObject logsPage;
        [SerializeField] GameObject questsPage;
        [SerializeField] GameObject achievementsPage;
        [SerializeField] GameObject guidebookPage;
        [SerializeField] GameObject macrosPage;
        [SerializeField] GameObject estatePage;
        [SerializeField] GameObject contextMenu;
        [SerializeField] GameObject chatPanel;
        [SerializeField] InputField guideSearch;
        ContentDatabase contentDatabase;
        GameSession bound;
        string page = "Map";
        string pendingDropId = "";
        int pendingDropQuality = -2;
        string guideQuery = "";
        string mapDetail = "";
        string guideSkill = "";
        string mapSkill = "";
        int inspectedColumn = -1;
        int inspectedRow = -1;
        MapBoard mapBoard;
        Image healthFill;
        Text skillTip;
        string signature = "";
        bool rightHidden;
        bool built;

        public static bool SkipEventSystem;
        public static bool DeferBuild;

        public void SetListRowPrefab(HudRow row)
        {
            listRowPrefab = row;
        }

        void Awake()
        {
            if (DeferBuild)
                return;

            if (hudCanvas != null)
            {
                built = true;
                if (font == null)
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (contentDatabase == null)
                    contentDatabase = ContentDatabase.LoadRuntime();
                BindStaticControls();
                EnsureMap();
                if (actionContent != null)
                    Clear(actionContent);
                BuildActions(contentDatabase, ActionParent());
                ApplyFrame();
                ShowPage(string.IsNullOrEmpty(page) ? "Map" : page);
                Refresh(true);
                return;
            }

            Build(null);
        }

        void Update()
        {
            if (!built)
                return;
            Refresh(false);
        }

        public void Build(ContentDatabase content)
        {
            if (built)
            {
                if (content != null)
                    contentDatabase = content;
                EnsureMap();
                if (ActionParent() != null && ActionParent().childCount == 0)
                    BuildActions(contentDatabase, ActionParent());
                Refresh(true);
                return;
            }

            built = true;
            contentDatabase = content ?? ContentDatabase.LoadRuntime();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            if (!SkipEventSystem && FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem");
                events.AddComponent<EventSystem>();
                events.AddComponent<InputSystemUIInputModule>();
            }

            var canvasGo = new GameObject("HudCanvas");
            canvasGo.transform.SetParent(transform, false);
            hudCanvas = canvasGo.AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            canvasGo.AddComponent<GraphicRaycaster>();
            RectTransform root = canvasGo.GetComponent<RectTransform>();

            RectTransform top = Panel("TopBar", root, new Color(0.08f, 0.1f, 0.08f, 0.96f));
            AnchorBar(top, true, TopHeight);
            var topRow = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            topRow.padding = new RectOffset(10, 10, 6, 4);
            topRow.childAlignment = TextAnchor.MiddleLeft;
            topRow.childControlWidth = true;
            topRow.childControlHeight = true;
            topRow.childForceExpandWidth = true;
            topRow.childForceExpandHeight = true;
            identityText = Label(top, "Idle Eras", 15, TextAnchor.MiddleLeft);
            identityText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            RectTransform message = Panel("MessagePopup", root, new Color(0.12f, 0.16f, 0.12f, 0.92f));
            message.anchorMin = new Vector2(0f, 1f);
            message.anchorMax = new Vector2(1f, 1f);
            message.pivot = new Vector2(0.5f, 1f);
            message.sizeDelta = new Vector2(0f, MessageHeight);
            message.anchoredPosition = new Vector2(0f, -TopHeight);
            messageText = Label(message, "Message", 14, TextAnchor.MiddleCenter);
            Stretch(messageText.rectTransform, 12f, 12f, 2f, 2f);
            messageText.text = "";

            RectTransform left = Panel("LeftNav", root, new Color(0.1f, 0.12f, 0.1f, 0.96f));
            var leftColumn = left.gameObject.AddComponent<VerticalLayoutGroup>();
            leftColumn.padding = new RectOffset(8, 8, 8, 8);
            leftColumn.spacing = 4f;
            leftColumn.childControlWidth = true;
            leftColumn.childControlHeight = true;
            leftColumn.childForceExpandWidth = true;
            leftColumn.childForceExpandHeight = false;
            NavButton(left, "Map", () => OpenMap());
            NavButton(left, "Logs", () => ShowPage("Logs"));
            NavButton(left, "Quests", () => ShowPage("Quests"));
            NavButton(left, "Achievements", () => ShowPage("Achievements"));
            NavButton(left, "Guidebook", () => ShowPage("Guidebook"));
            NavButton(left, "Macros", () => ShowPage("Macros"));
            NavButton(left, "Estate", () => OpenEstate());

            rightSidebar = Panel("RightSidebar", root, new Color(0.11f, 0.13f, 0.11f, 0.96f)).gameObject;
            var rightColumn = rightSidebar.AddComponent<VerticalLayoutGroup>();
            rightColumn.padding = new RectOffset(8, 8, 8, 8);
            rightColumn.spacing = 4f;
            rightColumn.childControlWidth = true;
            rightColumn.childControlHeight = true;
            rightColumn.childForceExpandWidth = true;
            rightColumn.childForceExpandHeight = false;
            var inventoryHeader = new GameObject("InventoryHeader");
            inventoryHeader.transform.SetParent(rightSidebar.transform, false);
            var headerRow = inventoryHeader.AddComponent<HorizontalLayoutGroup>();
            headerRow.spacing = 4f;
            headerRow.childAlignment = TextAnchor.MiddleLeft;
            headerRow.childControlWidth = true;
            headerRow.childControlHeight = true;
            headerRow.childForceExpandHeight = true;
            headerRow.childForceExpandWidth = false;
            inventoryHeader.AddComponent<LayoutElement>().preferredHeight = 30f;
            Text inventoryTitle = Label(inventoryHeader.transform, "Inventory", 14, TextAnchor.MiddleLeft);
            inventoryTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            BarButton(inventoryHeader.transform, "Bank all", () => ActiveSession()?.BankAll(), 78f);
            BarButton(inventoryHeader.transform, "Recover", Recover, 78f);
            inventoryContent = Scroll(rightSidebar.transform, "InventoryPanel");
            Flex(inventoryContent, 1.1f, 80f);
            RowLabel(rightSidebar.transform, "Equipment");
            equipmentContent = Scroll(rightSidebar.transform, "EquipmentPanel");
            Flex(equipmentContent, 0.55f, 64f);
            RowLabel(rightSidebar.transform, "Skills");
            skillContent = Scroll(rightSidebar.transform, "SkillList");
            Flex(skillContent, 1.2f, 100f);

            center = Panel("CenterView", root, new Color(0.14f, 0.2f, 0.16f, 1f));
            mapPage = FillPage("MapPlaceholder", center, new Color(0.16f, 0.32f, 0.22f, 1f));
            var mapColumn = mapPage.AddComponent<VerticalLayoutGroup>();
            mapColumn.padding = new RectOffset(0, 0, 0, 0);
            mapColumn.spacing = 0f;
            mapColumn.childControlWidth = true;
            mapColumn.childControlHeight = true;
            mapColumn.childForceExpandWidth = true;
            mapColumn.childForceExpandHeight = true;
            mapText = Label(mapPage.transform, "Map", 12, TextAnchor.UpperLeft);
            var mapLabel = mapText.gameObject.AddComponent<LayoutElement>();
            mapLabel.preferredHeight = 0f;
            mapLabel.minHeight = 0f;
            mapLabel.flexibleHeight = 0f;
            mapText.gameObject.SetActive(false);
            actionContent = Scroll(mapPage.transform, "ActionScroll");
            Flex(actionContent, 1f, 120f);

            logsPage = FillPage("LogsPage", center, new Color(0.12f, 0.14f, 0.12f, 1f));
            logsContent = Scroll(logsPage.transform, "LogScroll");
            Stretch(logsContent.parent.parent.GetComponent<RectTransform>(), 8f, 8f, 8f, 8f);

            questsPage = FillPage("QuestsPage", center, new Color(0.14f, 0.16f, 0.14f, 1f));
            Text quests = Label(questsPage.transform, "Quests", 18, TextAnchor.UpperLeft);
            Stretch(quests.rectTransform, 16f, 16f, 16f, 16f);
            quests.text = "Quests\nNo quests yet.";

            achievementsPage = FillPage("AchievementsPage", center, new Color(0.14f, 0.16f, 0.14f, 1f));
            Text achievements = Label(achievementsPage.transform, "Achievements", 18, TextAnchor.UpperLeft);
            Stretch(achievements.rectTransform, 16f, 16f, 16f, 16f);
            achievements.text = "Achievements\nNo achievements yet.";

            guidebookPage = FillPage("GuidebookPage", center, new Color(0.13f, 0.15f, 0.13f, 1f));
            var guideColumn = guidebookPage.AddComponent<VerticalLayoutGroup>();
            guideColumn.padding = new RectOffset(10, 10, 10, 10);
            guideColumn.spacing = 6f;
            guideColumn.childControlWidth = true;
            guideColumn.childControlHeight = true;
            guideColumn.childForceExpandWidth = true;
            guideColumn.childForceExpandHeight = false;
            RowLabel(guidebookPage.transform, "Guidebook");
            var searchGo = new GameObject("GuideSearch");
            searchGo.transform.SetParent(guidebookPage.transform, false);
            searchGo.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.08f, 1f);
            guideSearch = searchGo.AddComponent<InputField>();
            var search = guideSearch;
            searchGo.AddComponent<LayoutElement>().preferredHeight = 28f;
            Text searchText = Label(searchGo.transform, "", 14, TextAnchor.MiddleLeft);
            Stretch(searchText.rectTransform, 6f, 6f, 2f, 2f);
            search.textComponent = searchText;
            search.onValueChanged.AddListener(value =>
            {
                guideQuery = value ?? "";
                RebuildGuide();
            });
            guideContent = Scroll(guidebookPage.transform, "GuideScroll");
            Flex(guideContent, 1f, 80f);

            macrosPage = FillPage("MacrosPage", center, new Color(0.13f, 0.15f, 0.13f, 1f));
            macroText = Label(macrosPage.transform, "Macros", 18, TextAnchor.UpperLeft);
            Stretch(macroText.rectTransform, 16f, 16f, 16f, 16f);

            estatePage = FillPage("EstatePage", center, new Color(0.18f, 0.22f, 0.16f, 1f));
            var estateColumn = estatePage.AddComponent<VerticalLayoutGroup>();
            estateColumn.padding = new RectOffset(16, 16, 16, 16);
            estateColumn.spacing = 8f;
            estateColumn.childControlWidth = true;
            estateColumn.childControlHeight = true;
            estateColumn.childForceExpandWidth = true;
            estateColumn.childForceExpandHeight = false;
            estateText = Label(estatePage.transform, "Estate", 18, TextAnchor.UpperLeft);
            estateText.gameObject.AddComponent<LayoutElement>().preferredHeight = 120f;
            BarButton(estatePage.transform, "Upgrade furnace", UpgradeFurnace, 180f);

            RectTransform bottom = Panel("BottomBar", root, new Color(0.08f, 0.1f, 0.08f, 0.97f));
            AnchorBar(bottom, false, BottomHeight);
            statusText = Label(bottom, "Status", 16, TextAnchor.UpperLeft);
            Stretch(statusText.rectTransform, 12f, 96f, 8f, 8f);

            var chatButton = new GameObject("ChatButton");
            chatButton.transform.SetParent(root, false);
            var chatRect = chatButton.AddComponent<RectTransform>();
            chatRect.anchorMin = new Vector2(1f, 0f);
            chatRect.anchorMax = new Vector2(1f, 0f);
            chatRect.pivot = new Vector2(1f, 0f);
            chatRect.anchoredPosition = new Vector2(-10f, BottomHeight + 8f);
            chatRect.sizeDelta = new Vector2(72f, 32f);
            chatButton.AddComponent<Image>().color = new Color(0.22f, 0.28f, 0.34f, 1f);
            var chatClick = chatButton.AddComponent<Button>();
            chatClick.targetGraphic = chatButton.GetComponent<Image>();
            chatClick.onClick.AddListener(ToggleChat);
            Text chatLabel = Label(chatButton.transform, "Chat", 13, TextAnchor.MiddleCenter);
            Stretch(chatLabel.rectTransform, 4f, 4f, 2f, 2f);
            chatLabel.text = "Chat";

            chatPanel = Panel("ChatPanel", root, new Color(0.1f, 0.12f, 0.16f, 0.96f)).gameObject;
            var chatPanelRect = chatPanel.GetComponent<RectTransform>();
            chatPanelRect.anchorMin = new Vector2(1f, 0f);
            chatPanelRect.anchorMax = new Vector2(1f, 0f);
            chatPanelRect.pivot = new Vector2(1f, 0f);
            chatPanelRect.anchoredPosition = new Vector2(-10f, BottomHeight + 44f);
            chatPanelRect.sizeDelta = new Vector2(280f, 220f);
            Text chatBody = Label(chatPanel.transform, "Chat", 14, TextAnchor.UpperLeft);
            Stretch(chatBody.rectTransform, 10f, 10f, 10f, 10f);
            chatBody.text = "Server\nParty\nClan\nPrivate\nFriends\n\nNot connected.";
            chatPanel.SetActive(false);

            contextMenu = Panel("ContextMenu", root, new Color(0.16f, 0.18f, 0.16f, 0.98f)).gameObject;
            var menuRect = contextMenu.GetComponent<RectTransform>();
            menuRect.anchorMin = new Vector2(1f, 0.5f);
            menuRect.anchorMax = new Vector2(1f, 0.5f);
            menuRect.pivot = new Vector2(1f, 0.5f);
            menuRect.anchoredPosition = new Vector2(-RightWidth - 8f, 0f);
            menuRect.sizeDelta = new Vector2(210f, 280f);
            menuContent = Scroll(contextMenu.transform, "MenuScroll");
            Stretch(menuContent.parent.parent.GetComponent<RectTransform>(), 6f, 6f, 6f, 6f);
            contextMenu.SetActive(false);

            EnsureMap();
            BuildActions(contentDatabase, ActionParent());
            RebuildGuide();
            ApplyFrame();
            BindStaticControls();
            ShowPage("Map");
            Refresh(true);
        }

        void BindStaticControls()
        {
            EnsureEstateWork();
            Wire("Map", OpenMap);
            Wire("Logs", () => ShowPage("Logs"));
            Wire("Quests", () => ShowPage("Quests"));
            Wire("Achievements", () => ShowPage("Achievements"));
            Wire("Guidebook", () => ShowPage("Guidebook"));
            Wire("Macros", () => ShowPage("Macros"));
            Wire("Estate", OpenEstate);
            Wire("Bank all", () => ActiveSession()?.BankAll());
            Wire("Recover", Recover);
            Wire("Expand map", ToggleRightSidebar);
            Wire("Upgrade furnace", UpgradeFurnace);
            Wire("Plant potato", () => ActiveSession()?.PlantCrop("potato"));
            Wire("Harvest potato", () => ActiveSession()?.StartAction("farm_potato"));
            Wire("Tend chickens", () => ActiveSession()?.StartAction("tend_chickens"));
            Wire("ChatButton", ToggleChat);

            if (guideSearch == null)
            {
                InputField[] fields = GetComponentsInChildren<InputField>(true);
                for (int i = 0; i < fields.Length; i++)
                {
                    if (fields[i].gameObject.name == "GuideSearch")
                    {
                        guideSearch = fields[i];
                        break;
                    }
                }
            }

            if (guideSearch == null)
                return;

            guideSearch.onValueChanged.RemoveAllListeners();
            guideSearch.onValueChanged.AddListener(value =>
            {
                guideQuery = value ?? "";
                RebuildGuide();
            });
        }

        void Wire(string buttonName, UnityEngine.Events.UnityAction click)
        {
            Button button = FindHudButton(buttonName);
            if (button == null || click == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(click);
        }

        Button FindHudButton(string buttonName)
        {
            Button[] buttons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].gameObject.name == buttonName)
                    return buttons[i];
            }

            return null;
        }

        public void Show(GameSession session)
        {
            bound = session;
            if (!built)
                Build(session != null ? session.Content : null);
            else if (session != null)
                contentDatabase = session.Content;
            Refresh(true);
        }

        public void ExamineItem(string itemId)
        {
            ExamineItem(itemId, (int)ItemQuality.Normal);
        }

        public void ExamineItem(string itemId, int quality)
        {
            string text = ExamineText(itemId, quality);
            GameSession session = ActiveSession();
            if (session != null)
                session.Remember(text);
            if (messageText != null)
                messageText.text = text;
            if (page == "Logs")
                RebuildLogs(session);
        }

        public void OpenItemMenu(string itemId, bool inBank)
        {
            OpenItemMenu(itemId, inBank, (int)ItemQuality.Normal);
        }

        public void OpenItemMenu(string itemId, bool inBank, int quality)
        {
            if (menuContent == null)
                return;

            Clear(menuContent);
            contextMenu.SetActive(true);
            contextMenu.transform.SetAsLastSibling();
            ItemDefinition item = contentDatabase != null ? contentDatabase.GetItem(itemId) : null;
            string id = itemId;
            int tier = quality;
            RowButton(menuContent, "Examine", () => ExamineItem(id, tier), "Examine_" + id, 0f);
            if (!inBank && item != null && item.healAmount > 0)
                RowButton(menuContent, "Eat", () => ActiveSession()?.EatFromInventory(id), "Eat_" + id, 0f);
            if (!inBank && item != null && item.drinkDamageBonus > 0)
                RowButton(menuContent, "Drink", () => DrinkItem(id), "Drink_" + id, 0f);
            if (!inBank && CanEquip(item))
            {
                RowButton(menuContent, "Equip", () => ActiveSession()?.EquipFromInventory(id, tier), "Equip_" + id, 0f);
                RowButton(menuContent, "Refine", () => RefineItem(id, tier), "Refine_" + id, 0f);
                RowButton(menuContent, "Repair", () => RepairItem(id, tier), "Repair_" + id, 0f);
                RowButton(menuContent, "Socket", () => SocketItem(id, tier), "Socket_" + id, 0f);
                RowButton(menuContent, "Remove socket", () => RemoveSocket(id, tier), "Unsocket_" + id, 0f);
            }
            if (!inBank)
                RowButton(menuContent, "Lock", () => LockItem(id, tier, true), "Lock_" + id, 0f);
            if (!inBank)
                RowButton(menuContent, "Deposit", () => Deposit(id), "Deposit_" + id, 0f);
            else
            {
                int quantity = 0;
                GameSession session = ActiveSession();
                if (session != null)
                    quantity = session.Data.GetItemQuantity(session.Data.bank, id);
                int withdraw = quantity;
                RowButton(menuContent, "Withdraw", () => ActiveSession()?.Withdraw(id, withdraw), "Withdraw_" + id, 0f);
            }

            RowButton(menuContent, "Drop", () => AskDrop(id, tier), "Drop_" + id, 0f);
            RowButton(menuContent, "Close", CloseMenu, "CloseMenu", 0f);
        }

        void BuildActions(ContentDatabase database, Transform parent)
        {
            if (database == null || parent == null)
                return;

            if (database.Locations.Count == 0)
            {
                ListEveryAction(database, parent);
                return;
            }

            GameSession session = ActiveSession();
            RememberPlacedLocation(session);
            if (inspectedColumn >= 0)
            {
                LocationDefinition hexPlace = SettlementOnInspectedHex();
                AddSkillFinds(parent, session, inspectedColumn, inspectedRow, hexPlace);
                AddHexTravel(parent, session);
                RowButton(parent, "All settlements", ShowSettlements);
                return;
            }

            for (int i = 0; i < database.Locations.Count; i++)
            {
                LocationDefinition location = database.Locations[i];
                string id = location.id;
                RowButton(parent, location.displayName, () => OpenLocation(id));
            }
        }

        void RememberPlacedLocation(GameSession session)
        {
            if (inspectedColumn >= 0 || session == null || contentDatabase == null)
                return;
            LocationDefinition place = contentDatabase.GetLocation(session.Data.currentLocationId);
            if (place == null || !place.placedOnMap)
                return;
            inspectedColumn = place.hexColumn;
            inspectedRow = place.hexRow;
            if (mapBoard != null)
                mapBoard.Select(place.hexColumn, place.hexRow);
        }

        LocationDefinition SettlementOnInspectedHex()
        {
            if (contentDatabase == null || inspectedColumn < 0)
                return null;
            string layer = mapBoard != null ? mapBoard.LayerId : "present";
            for (int i = 0; i < contentDatabase.Locations.Count; i++)
            {
                LocationDefinition location = contentDatabase.Locations[i];
                if (location != null && location.placedOnMap && location.mapLayerId == layer
                    && location.hexColumn == inspectedColumn && location.hexRow == inspectedRow)
                    return location;
            }

            return null;
        }

        void AddHexTravel(Transform parent, GameSession session)
        {
            if (session == null || inspectedColumn < 0)
                return;
            session.EnsureMapSpawn();
            bool here = session.Data.hexColumn == inspectedColumn && session.Data.hexRow == inspectedRow
                && session.Data.mapLayerId == (mapBoard != null ? mapBoard.LayerId : session.Data.mapLayerId);
            if (here)
                RowButton(parent, "Explore", ExploreHex);
            else if (HexCoord.IsNeighbor(session.Data.hexColumn, session.Data.hexRow, inspectedColumn, inspectedRow))
                RowButton(parent, "Travel here", TravelToInspected);
        }

        void ExploreHex()
        {
            GameSession session = ActiveSession();
            if (session == null)
                return;
            session.ExploreHere();
            if (mapBoard != null)
                mapBoard.RefreshFinds(session);
            RebuildActionList();
        }

        void TravelToInspected()
        {
            GameSession session = ActiveSession();
            if (session == null)
                return;
            if (!session.TravelToHex(inspectedColumn, inspectedRow))
                return;
            if (mapBoard != null)
            {
                mapBoard.Select(session.Data.hexColumn, session.Data.hexRow);
                mapBoard.RefreshYou(session);
            }

            RebuildActionList();
        }

        void AddSkillFinds(Transform parent, GameSession session, int column, int row, LocationDefinition hexPlace)
        {
            if (contentDatabase == null || column < 0)
                return;
            var skills = new System.Collections.Generic.List<string>();
            CollectHexSkills(skills, session, column, row, hexPlace);
            for (int i = 0; i < skills.Count; i++)
            {
                string skillId = skills[i];
                string captured = skillId;
                RowButton(parent, skillId, () => ToggleMapSkill(captured), "SkillHex_" + skillId, 0f);
                if (mapSkill != skillId)
                    continue;
                int shown = ListSkillFinds(parent, session, column, row, skillId, hexPlace);
                if (shown == 0)
                    RowLabel(parent, "Nothing found yet.");
            }
        }

        int ListSkillFinds(Transform parent, GameSession session, int column, int row, string skillId, LocationDefinition hexPlace)
        {
            int shown = 0;
            var seen = new System.Collections.Generic.List<string>();
            if (session != null && session.Data.hexFinds != null)
            {
                string layer = mapBoard != null ? mapBoard.LayerId : session.Data.mapLayerId;
                for (int f = 0; f < session.Data.hexFinds.Count; f++)
                {
                    HexFind find = session.Data.hexFinds[f];
                    if (find == null || find.column != column || find.row != row || find.layerId != layer || find.skillId != skillId)
                        continue;
                    shown++;
                    if (!string.IsNullOrEmpty(find.actionId) && contentDatabase.GetAction(find.actionId) != null)
                    {
                        string actionId = find.actionId;
                        if (!seen.Contains(actionId))
                            seen.Add(actionId);
                        RowButton(parent, find.name, () => ActiveSession()?.StartAction(actionId));
                    }
                    else
                        RowLabel(parent, find.name);
                }
            }

            if (hexPlace != null && hexPlace.actionIds != null)
            {
                for (int i = 0; i < hexPlace.actionIds.Length; i++)
                {
                    ActionDefinition action = contentDatabase.GetAction(hexPlace.actionIds[i]);
                    if (action == null || action.skillId != skillId || seen.Contains(action.id))
                        continue;
                    seen.Add(action.id);
                    shown++;
                    string id = action.id;
                    string name = string.IsNullOrEmpty(action.displayName) ? id : action.displayName;
                    RowButton(parent, name, () => ActiveSession()?.StartAction(id));
                }
            }

            if (skillId == SkillIds.Melee && hexPlace != null && hexPlace.monsterIds != null)
            {
                for (int i = 0; i < hexPlace.monsterIds.Length; i++)
                {
                    MonsterDefinition monster = contentDatabase.GetMonster(hexPlace.monsterIds[i]);
                    if (monster == null)
                        continue;
                    shown++;
                    string id = monster.id;
                    RowButton(parent, "Fight " + monster.displayName, () => ActiveSession()?.StartCombat(id));
                }
            }

            return shown;
        }

        void CollectHexSkills(System.Collections.Generic.List<string> skills, GameSession session, int column, int row, LocationDefinition hexPlace)
        {
            if (hexPlace != null && hexPlace.actionIds != null)
            {
                for (int i = 0; i < hexPlace.actionIds.Length; i++)
                {
                    ActionDefinition action = contentDatabase.GetAction(hexPlace.actionIds[i]);
                    if (action != null && !string.IsNullOrEmpty(action.skillId) && !skills.Contains(action.skillId))
                        skills.Add(action.skillId);
                }
            }

            if (hexPlace != null && hexPlace.monsterIds != null && hexPlace.monsterIds.Length > 0 && !skills.Contains(SkillIds.Melee))
                skills.Add(SkillIds.Melee);

            if (session != null && session.Data.hexFinds != null)
            {
                string layer = mapBoard != null ? mapBoard.LayerId : session.Data.mapLayerId;
                for (int i = 0; i < session.Data.hexFinds.Count; i++)
                {
                    HexFind find = session.Data.hexFinds[i];
                    if (find == null || find.column != column || find.row != row || find.layerId != layer || string.IsNullOrEmpty(find.skillId))
                        continue;
                    if (!skills.Contains(find.skillId))
                        skills.Add(find.skillId);
                }
            }

            if (mapBoard == null || mapBoard.HexMap == null)
                return;
            WorldHexMap map = mapBoard.HexMap;
            HexLayerData layerData = map.GetLayer(mapBoard.LayerId);
            if (layerData == null)
                return;
            string biomeId = map.BiomeAt(layerData, column, row);
            BiomeRecord record = BiomeLedger.Find(map.biomes, biomeId);
            for (int i = 0; i < contentDatabase.Actions.Count; i++)
            {
                ActionDefinition action = contentDatabase.Actions[i];
                if (action == null || string.IsNullOrEmpty(action.skillId) || skills.Contains(action.skillId))
                    continue;
                if (action.biomeTags == null || action.estateOnly)
                    continue;
                bool match = false;
                for (int t = 0; t < action.biomeTags.Count; t++)
                {
                    string tag = action.biomeTags[t] ?? "";
                    if (record != null && (record.displayName == tag || record.displayName.StartsWith(tag)))
                        match = true;
                }

                if (match)
                    skills.Add(action.skillId);
            }
        }

        void ToggleMapSkill(string skillId)
        {
            mapSkill = mapSkill == skillId ? "" : skillId;
            RebuildActionList();
        }

        void ListEveryAction(ContentDatabase database, Transform parent)
        {
            for (int i = 0; i < database.Actions.Count; i++)
            {
                ActionDefinition action = database.Actions[i];
                string id = action.id;
                string name = string.IsNullOrEmpty(action.displayName) ? id : action.displayName;
                RowButton(parent, name, () => ActiveSession()?.StartAction(id));
            }

            for (int i = 0; i < database.Monsters.Count; i++)
            {
                MonsterDefinition monster = database.Monsters[i];
                string id = monster.id;
                RowButton(parent, "Fight " + monster.displayName, () => ActiveSession()?.StartCombat(id));
            }
        }

        void EnsureMap()
        {
            if (mapPage == null)
                return;
            Transform existing = mapPage.transform.Find("WorldMap");
            if (existing != null)
            {
                mapBoard = existing.GetComponent<MapBoard>();
                FitMapPage();
                HookExpandButton();
                return;
            }

            var go = new GameObject("WorldMap");
            go.transform.SetParent(mapPage.transform, false);
            var element = go.AddComponent<LayoutElement>();
            element.flexibleHeight = 3f;
            element.preferredHeight = 240f;
            element.minHeight = 160f;
            Transform actions = mapPage.transform.Find("ActionScroll");
            if (actions != null)
                go.transform.SetSiblingIndex(actions.GetSiblingIndex());
            mapBoard = go.AddComponent<MapBoard>();
            mapBoard.Build(this, contentDatabase);
            CollapseActionScroll();
            FitMapPage();
            HookExpandButton();
        }

        void FitMapPage()
        {
            if (mapText != null)
            {
                var element = mapText.GetComponent<LayoutElement>();
                if (element == null)
                    element = mapText.gameObject.AddComponent<LayoutElement>();
                element.preferredHeight = 0f;
                element.minHeight = 0f;
                element.flexibleHeight = 0f;
                mapText.gameObject.SetActive(false);
                mapText.text = "";
            }

            if (mapPage == null)
                return;
            var layout = mapPage.GetComponent<VerticalLayoutGroup>();
            if (layout != null)
                layout.childForceExpandHeight = true;
        }

        Transform ActionParent()
        {
            if (mapBoard != null && mapBoard.ActionRoot != null)
                return mapBoard.ActionRoot;
            return actionContent;
        }

        void HookExpandButton()
        {
            Button onMap = null;
            Button[] buttons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null || buttons[i].gameObject.name != "Expand map")
                    continue;
                if (buttons[i].transform.parent != null && buttons[i].transform.parent.name == "MapViewport")
                    onMap = buttons[i];
                else
                    DestroyImmediate(buttons[i].gameObject);
            }

            if (onMap == null)
                onMap = FindHudButton("Expand map");
            if (onMap == null)
                return;
            expandLabel = onMap.GetComponentInChildren<Text>();
            onMap.onClick.RemoveAllListeners();
            onMap.onClick.AddListener(ToggleRightSidebar);
        }

        void CollapseActionScroll()
        {
            if (mapPage == null)
                return;
            Transform scroll = mapPage.transform.Find("ActionScroll");
            if (scroll == null)
                return;
            var element = scroll.GetComponent<LayoutElement>();
            if (element == null)
                element = scroll.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 0f;
            element.minHeight = 0f;
            element.flexibleHeight = 0f;
            scroll.gameObject.SetActive(false);
        }

        public void InspectHex(int column, int row, string locationId)
        {
            inspectedColumn = column;
            inspectedRow = row;
            if (mapBoard != null)
                mapBoard.Select(column, row);
            RebuildActionList();
        }

        public void ArriveAt(string locationId)
        {
            GameSession session = ActiveSession();
            if (session != null)
                session.EnterLocation(locationId, out _);
            LocationDefinition place = contentDatabase != null ? contentDatabase.GetLocation(locationId) : null;
            if (place != null && place.placedOnMap)
            {
                inspectedColumn = place.hexColumn;
                inspectedRow = place.hexRow;
                if (mapBoard != null)
                    mapBoard.Select(place.hexColumn, place.hexRow);
            }

            RebuildActionList();
            if (mapText != null)
                mapText.text = MapLine(session);
        }

        public void EnterFromMap(string locationId, string detail)
        {
            mapDetail = detail ?? "";
            GameSession session = ActiveSession();
            if (session != null && !string.IsNullOrEmpty(locationId))
                session.EnterLocation(locationId, out _);
            RebuildActionList();
            if (mapText != null)
                mapText.text = MapLine(session);
        }

        public void ShowMapDetail(string detail)
        {
            mapDetail = detail ?? "";
            if (mapText != null)
                mapText.text = MapLine(ActiveSession());
        }

        public GameSession BoundSession()
        {
            return ActiveSession();
        }

        void OpenLocation(string locationId)
        {
            mapDetail = "";
            GameSession session = ActiveSession();
            if (session != null)
                session.EnterLocation(locationId, out _);
            LocationDefinition place = contentDatabase != null ? contentDatabase.GetLocation(locationId) : null;
            if (place != null && place.placedOnMap)
            {
                inspectedColumn = place.hexColumn;
                inspectedRow = place.hexRow;
                if (mapBoard != null)
                    mapBoard.Select(place.hexColumn, place.hexRow);
            }

            RebuildActionList();
            if (mapText != null)
                mapText.text = MapLine(ActiveSession());
        }

        void ShowSettlements()
        {
            mapDetail = "";
            inspectedColumn = -1;
            inspectedRow = -1;
            if (mapBoard != null)
                mapBoard.Select(-1, -1);
            GameSession session = ActiveSession();
            if (session != null)
                session.LeaveLocation();
            RebuildActionList();
            if (mapText != null)
                mapText.text = MapLine(ActiveSession());
        }

        void RebuildActionList()
        {
            Transform parent = ActionParent();
            if (parent == null || contentDatabase == null)
                return;
            Clear(parent);
            BuildActions(contentDatabase, parent);
            WriteMapInfo(ActiveSession());
            if (mapBoard != null)
                mapBoard.Relayout();
        }

        void WriteMapInfo(GameSession session)
        {
            if (mapBoard == null)
                return;
            RememberPlacedLocation(session);
            LocationDefinition place = SettlementOnInspectedHex();
            mapBoard.SetInfo(mapBoard.InfoBlock(inspectedColumn, inspectedRow, place));
            mapBoard.RefreshCorner(session);
            if (mapText != null)
                mapText.text = "";
        }

        void Refresh(bool force)
        {
            GameSession session = ActiveSession();
            string next = Signature(session);
            if (force || next != signature)
            {
                signature = next;
                CloseMenu();
                RebuildSkills(session);
                RebuildInventory(session);
                RebuildEquipment(session);
                if (page == "Logs")
                    RebuildLogs(session);
            }

            if (identityText != null)
                identityText.text = IdentityLine(session);
            if (statusText != null)
                statusText.text = StatusLine(session);
            if (mapText != null)
                mapText.text = "";
            WriteMapInfo(session);
            EnsureTopBar(session);
            ApplyServiceAccess(session);
            if (mapBoard != null)
                mapBoard.RefreshYou(session);
            if (estateText != null)
                estateText.text = EstateLine(session);
            if (macroText != null)
                macroText.text = MacroLine(session);
            if (messageText != null && session != null && session.Messages.Count > 0)
                messageText.text = session.Messages[session.Messages.Count - 1];
        }

        static string Signature(GameSession session)
        {
            if (session == null || session.Data == null)
                return "none";

            var builder = new StringBuilder();
            PlayerData data = session.Data;
            builder.Append(data.currentLocationId).Append('|');
            builder.Append(data.activeActionId).Append('|').Append(data.activeMonsterId).Append('|');
            builder.Append(data.stationMode).Append('|').Append(data.estateFurnaceLevel).Append('|');
            builder.Append(data.playerHp).Append('|').Append(session.Messages.Count).Append('|');
            AppendStacks(builder, data.inventory);
            AppendStacks(builder, data.bank);
            AppendStacks(builder, data.deathPile);
            if (data.skills != null)
            {
                for (int i = 0; i < data.skills.Count; i++)
                {
                    builder.Append(data.skills[i].level).Append(',');
                    if (data.skills[i].mastery == null)
                        continue;
                    for (int m = 0; m < data.skills[i].mastery.Count; m++)
                        builder.Append(data.skills[i].mastery[m].level).Append('.');
                }
            }

            if (data.gearsets != null)
            {
                for (int i = 0; i < data.gearsets.Count; i++)
                {
                    if (data.gearsets[i].slots == null)
                        continue;
                    for (int s = 0; s < data.gearsets[i].slots.Count; s++)
                        builder.Append(data.gearsets[i].slots[s].itemId).Append(',');
                }
            }

            return builder.ToString();
        }

        static void AppendStacks(StringBuilder builder, System.Collections.Generic.List<ItemStack> stacks)
        {
            if (stacks == null)
                return;
            for (int i = 0; i < stacks.Count; i++)
                builder.Append(stacks[i].itemId).Append(':').Append(stacks[i].quantity).Append(';');
            builder.Append('|');
        }

        void RebuildSkills(GameSession session)
        {
            Clear(skillContent);
            if (skillContent == null)
                return;
            var skillLayout = skillContent.GetComponent<VerticalLayoutGroup>();
            var skillFit = skillContent.GetComponent<ContentSizeFitter>();
            if (skillLayout != null)
                skillLayout.enabled = false;
            if (skillFit != null)
                skillFit.enabled = false;
            Transform gridHost = CreateGrid("SkillGrid", new Vector2(168f, 62f), 2);
            gridHost.SetParent(skillContent, false);
            if (skillTip == null)
            {
                var tipGo = new GameObject("SkillTooltip");
                tipGo.transform.SetParent(skillContent.parent, false);
                skillTip = tipGo.AddComponent<Text>();
                skillTip.font = font;
                skillTip.fontSize = 12;
                skillTip.color = new Color(0.85f, 0.9f, 0.8f, 1f);
                skillTip.alignment = TextAnchor.UpperLeft;
                skillTip.horizontalOverflow = HorizontalWrapMode.Wrap;
                var tipRect = skillTip.rectTransform;
                tipRect.anchorMin = new Vector2(0f, 1f);
                tipRect.anchorMax = new Vector2(1f, 1f);
                tipRect.pivot = new Vector2(0.5f, 0f);
                tipRect.sizeDelta = new Vector2(-8f, 32f);
                tipRect.anchoredPosition = new Vector2(0f, 2f);
            }

            for (int i = 0; i < SkillIds.All.Length; i++)
            {
                string skillId = SkillIds.All[i];
                int level = 1;
                SkillProgress skill = session != null ? session.Data.GetSkill(skillId) : null;
                if (skill != null)
                    level = skill.level;
                double xp = skill != null ? skill.xp : 0d;
                double floorXp = level <= 1 ? 0d : SkillCurve.XpToReachLevel(level);
                double nextXp = level >= SkillCurve.SkillLevelCap ? xp : SkillCurve.XpToReachLevel(level + 1);
                float fill = nextXp <= floorXp ? 1f : Mathf.Clamp01((float)((xp - floorXp) / (nextXp - floorXp)));
                string progress = level >= SkillCurve.SkillLevelCap
                    ? "Max"
                    : System.Math.Floor(xp) + "/" + nextXp;
                var mastery = new StringBuilder();
                if (skill != null && skill.mastery != null)
                {
                    for (int m = 0; m < skill.mastery.Count; m++)
                    {
                        MasteryProgress entry = skill.mastery[m];
                        ActionDefinition action = session.Content.GetAction(entry.actionId);
                        string actionName = action != null && !string.IsNullOrEmpty(action.displayName)
                            ? action.displayName
                            : entry.actionId;
                        if (mastery.Length > 0)
                            mastery.Append("\n");
                        mastery.Append(actionName).Append(" mastery ").Append(entry.level);
                    }
                }

                string body = skillId + "  " + level + "\n" + progress;
                if (mastery.Length > 0)
                    body += "\n" + mastery;
                string tip = skillId + " level " + level + ". " + progress + " XP toward the next level. Click to open the guidebook.";
                SkillCell(gridHost, skillId, body, tip, fill);
            }

            FitGrid(gridHost, new Vector2(168f, 62f), 2, SkillIds.All.Length);
            if (skillLayout != null)
                skillLayout.enabled = true;
            if (skillFit != null)
                skillFit.enabled = true;
        }

        void RebuildEquipment(GameSession session)
        {
            Clear(equipmentContent);
            if (equipmentContent != null)
            {
                var grid = equipmentContent.GetComponent<GridLayoutGroup>();
                if (grid != null)
                    grid.enabled = false;
                var vertical = equipmentContent.GetComponent<VerticalLayoutGroup>();
                if (vertical != null)
                    vertical.enabled = true;
            }

            RowLabel(equipmentContent, "One loadout per skill. It turns on with that skill. Extra slots unlock later.");
            string activeSkill = "";
            if (session != null && !string.IsNullOrEmpty(session.Data.activeActionId))
            {
                ActionDefinition action = session.Content.GetAction(session.Data.activeActionId);
                if (action != null)
                    activeSkill = action.skillId;
            }

            if (session == null)
            {
                RowLabel(equipmentContent, "Nothing equipped");
                return;
            }

            bool any = false;
            for (int i = 0; i < SkillIds.All.Length; i++)
            {
                string skillId = SkillIds.All[i];
                string equippedId = session.EquippedItemId(skillId);
                string name = "empty";
                if (!string.IsNullOrEmpty(equippedId))
                {
                    ItemDefinition item = session.Content.GetItem(equippedId);
                    name = item != null
                        ? QualityRules.DisplayName(item.displayName, EquippedQuality(session, skillId), 0)
                        : equippedId;
                    any = true;
                }

                string line = skillId + ": " + name;
                if (skillId == activeSkill)
                    line += " (active)";
                RowLabel(equipmentContent, line);
            }

            if (!any)
                RowLabel(equipmentContent, "Nothing equipped");
        }

        static int EquippedQuality(GameSession session, string skillId)
        {
            GearsetSave gear = session.Data.GetGearset(skillId);
            if (gear == null || gear.slots == null)
                return (int)ItemQuality.Normal;

            for (int i = 0; i < gear.slots.Count; i++)
            {
                if (gear.slots[i].slotId == GameSession.ToolSlotId)
                    return gear.slots[i].quality;
            }

            return (int)ItemQuality.Normal;
        }

        void RebuildInventory(GameSession session)
        {
            Clear(inventoryContent);
            VerticalLayoutGroup inventoryLayout = null;
            ContentSizeFitter inventoryFit = null;
            if (inventoryContent != null)
            {
                var gridOnList = inventoryContent.GetComponent<GridLayoutGroup>();
                if (gridOnList != null)
                    gridOnList.enabled = false;
                inventoryLayout = inventoryContent.GetComponent<VerticalLayoutGroup>();
                inventoryFit = inventoryContent.GetComponent<ContentSizeFitter>();
                if (inventoryLayout != null)
                    inventoryLayout.enabled = false;
                if (inventoryFit != null)
                    inventoryFit.enabled = false;
            }

            if (session == null)
            {
                RowLabel(inventoryContent, "Empty");
                if (inventoryLayout != null)
                    inventoryLayout.enabled = true;
                if (inventoryFit != null)
                    inventoryFit.enabled = true;
                return;
            }

            PlayerData data = session.Data;
            Transform pocket = GridBlock(inventoryContent, "InventoryGrid");
            if (data.inventory == null || data.inventory.Count == 0)
                RowLabel(pocket, "Empty");
            else
            {
                int count = 0;
                for (int i = 0; i < data.inventory.Count; i++)
                {
                    if (ItemCell(pocket, data.inventory[i], false))
                        count++;
                }

                FitGrid(pocket, new Vector2(78f, 64f), 4, count);
            }

            if (CanUseBank(session))
            {
                RowLabel(inventoryContent, "Bank");
                Transform vault = GridBlock(inventoryContent, "BankGrid");
                if (data.bank == null || data.bank.Count == 0)
                    RowLabel(vault, "Bank empty");
                else
                {
                    int count = 0;
                    for (int i = 0; i < data.bank.Count; i++)
                    {
                        if (ItemCell(vault, data.bank[i], true))
                            count++;
                    }

                    FitGrid(vault, new Vector2(78f, 64f), 4, count);
                }
            }
            else
                RowLabel(inventoryContent, "The bank is in a town or at your estate.");

            if (data.deathPile == null || data.deathPile.Count == 0)
            {
                if (inventoryLayout != null)
                    inventoryLayout.enabled = true;
                if (inventoryFit != null)
                    inventoryFit.enabled = true;
                return;
            }

            string where = string.IsNullOrEmpty(data.deathLocationId) ? "where you fell" : data.deathLocationId;
            string keeper = string.IsNullOrEmpty(data.recoveryCreatureName) ? "Your recovery creature" : data.recoveryCreatureName;
            RowLabel(inventoryContent, keeper + " is watching dropped items at " + where + ".");
            for (int i = 0; i < data.deathPile.Count; i++)
            {
                ItemStack stack = data.deathPile[i];
                ItemDefinition item = contentDatabase != null ? contentDatabase.GetItem(stack.itemId) : null;
                string name = item != null
                    ? QualityRules.DisplayName(item.displayName, stack.quality, stack.refinement)
                    : stack.itemId;
                RowLabel(inventoryContent, "Dropped " + name + " x" + stack.quantity);
            }

            if (inventoryLayout != null)
                inventoryLayout.enabled = true;
            if (inventoryFit != null)
                inventoryFit.enabled = true;
        }

        Transform GridBlock(Transform parent, string name)
        {
            Transform grid = CreateGrid(name, new Vector2(78f, 64f), 4);
            grid.SetParent(parent, false);
            var element = grid.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 64f;
            return grid;
        }

        Transform CreateGrid(string name, Vector2 cell, int columns)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var grid = go.AddComponent<GridLayoutGroup>();
            grid.cellSize = cell;
            grid.spacing = new Vector2(4f, 4f);
            grid.padding = new RectOffset(4, 4, 4, 4);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = TextAnchor.UpperLeft;
            return go.transform;
        }

        void FitGrid(Transform content, Vector2 cell, int columns, int count)
        {
            if (content == null)
                return;
            int rows = Mathf.Max(1, (count + columns - 1) / columns);
            float height = rows * cell.y + Mathf.Max(0, rows - 1) * 4f + 8f;
            var element = content.GetComponent<LayoutElement>();
            if (element == null)
                element = content.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            var rect = content.GetComponent<RectTransform>();
            if (rect != null)
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
        }

        bool ItemCell(Transform parent, ItemStack stack, bool inBank)
        {
            if (parent == null || stack == null || string.IsNullOrEmpty(stack.itemId) || stack.quantity <= 0)
                return false;

            ItemDefinition item = contentDatabase != null ? contentDatabase.GetItem(stack.itemId) : null;
            string name = item != null
                ? QualityRules.DisplayName(item.displayName, stack.quality, stack.refinement)
                : stack.itemId;
            if (stack.locked)
                name += " (locked)";
            var cell = new GameObject((inBank ? "Bank_" : "Item_") + stack.itemId);
            cell.transform.SetParent(parent, false);
            cell.AddComponent<Image>().color = new Color(0.18f, 0.24f, 0.2f, 1f);
            Text label = Label(cell.transform, name, 11, TextAnchor.UpperLeft);
            Stretch(label.rectTransform, 4f, 4f, 4f, 4f);
            label.text = name + "\n" + stack.quantity;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.raycastTarget = false;
            cell.AddComponent<ItemContext>().Bind(this, stack.itemId, inBank, stack.quality);
            return true;
        }

        void SkillCell(Transform parent, string skillId, string body, string tip, float fill)
        {
            var cell = new GameObject("Skill_" + skillId);
            cell.transform.SetParent(parent, false);
            var image = cell.AddComponent<Image>();
            image.color = new Color(0.16f, 0.22f, 0.18f, 1f);
            var button = cell.AddComponent<Button>();
            button.targetGraphic = image;
            string id = skillId;
            button.onClick.AddListener(() => OpenSkillGuide(id));
            Text label = Label(cell.transform, body, 11, TextAnchor.UpperLeft);
            Stretch(label.rectTransform, 4f, 4f, 8f, 2f);
            label.text = body;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.raycastTarget = false;
            var bar = new GameObject("XpBar");
            bar.transform.SetParent(cell.transform, false);
            var barRect = bar.AddComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.sizeDelta = new Vector2(-8f, 6f);
            barRect.anchoredPosition = new Vector2(0f, 3f);
            bar.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.08f, 1f);
            var fillGo = new GameObject("XpFill");
            fillGo.transform.SetParent(bar.transform, false);
            var fillRect = fillGo.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fillGo.AddComponent<Image>().color = new Color(0.35f, 0.75f, 0.4f, 1f);
            var hover = cell.AddComponent<HoverTip>();
            hover.tip = tip;
            hover.target = skillTip;
        }

        void OpenSkillGuide(string skillId)
        {
            guideSkill = skillId ?? "";
            guideQuery = "";
            if (guideSearch != null)
                guideSearch.text = "";
            ShowPage("Guidebook");
        }

        bool CanUseBank(GameSession session)
        {
            if (session == null)
                return false;
            if (session.Data.stationMode == 1)
                return true;
            if (contentDatabase == null)
                return false;
            LocationDefinition place = contentDatabase.GetLocation(session.Data.currentLocationId);
            return place != null && place.hasBank;
        }

        bool CanRecover(GameSession session)
        {
            if (session == null || session.Data.deathPile == null || session.Data.deathPile.Count == 0)
                return false;
            return !string.IsNullOrEmpty(session.Data.deathLocationId)
                && session.Data.currentLocationId == session.Data.deathLocationId;
        }

        void ApplyServiceAccess(GameSession session)
        {
            if (hudCanvas == null)
                return;
            Button bank = FindNamedButton(hudCanvas.transform, "Bank all");
            Button recover = FindNamedButton(hudCanvas.transform, "Recover");
            if (bank != null)
                bank.gameObject.SetActive(CanUseBank(session));
            if (recover != null)
                recover.gameObject.SetActive(CanRecover(session));
        }

        static Button FindNamedButton(Transform root, string objectName)
        {
            if (root == null)
                return null;
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].gameObject.name == objectName)
                    return buttons[i];
            }

            return null;
        }

        void EnsureTopBar(GameSession session)
        {
            if (identityText == null)
                return;
            Transform top = identityText.transform.parent;
            if (top.Find("TopSlot1") == null)
            {
                for (int i = 1; i <= 4; i++)
                    TopSlot(top, i);
                var bar = new GameObject("HealthBar");
                bar.transform.SetParent(top, false);
                var barImage = bar.AddComponent<Image>();
                barImage.color = new Color(0.15f, 0.08f, 0.08f, 1f);
                var element = bar.AddComponent<LayoutElement>();
                element.preferredWidth = 110f;
                element.preferredHeight = 16f;
                var fill = new GameObject("HealthFill");
                fill.transform.SetParent(bar.transform, false);
                healthFill = fill.AddComponent<Image>();
                healthFill.color = new Color(0.3f, 0.75f, 0.32f, 1f);
                var fillRect = healthFill.rectTransform;
                fillRect.anchorMin = Vector2.zero;
                fillRect.anchorMax = Vector2.one;
                fillRect.offsetMin = new Vector2(2f, 2f);
                fillRect.offsetMax = new Vector2(-2f, -2f);
            }

            if (healthFill == null)
            {
                Transform fill = top.Find("HealthBar/HealthFill");
                if (fill != null)
                    healthFill = fill.GetComponent<Image>();
            }

            int hp = 1;
            int max = 1;
            if (session != null)
            {
                max = Mathf.Max(1, CombatRules.MaxHp(session.Data));
                hp = session.Data.playerHp > 0 ? session.Data.playerHp : max;
            }

            float ratio = Mathf.Clamp01(hp / (float)max);
            if (healthFill != null)
            {
                healthFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
                healthFill.color = ratio > 0.5f
                    ? new Color(0.3f, 0.75f, 0.32f, 1f)
                    : new Color(0.8f, 0.22f, 0.18f, 1f);
            }
        }

        void TopSlot(Transform parent, int index)
        {
            var go = new GameObject("TopSlot" + index);
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = new Color(0.2f, 0.24f, 0.2f, 1f);
            var element = go.AddComponent<LayoutElement>();
            element.preferredWidth = 28f;
            element.preferredHeight = 28f;
            Text mark = Label(go.transform, "·", 14, TextAnchor.MiddleCenter);
            Stretch(mark.rectTransform, 0f, 0f, 0f, 0f);
            mark.text = index.ToString();
            mark.raycastTarget = false;
        }

        void ItemRow(ItemStack stack, bool inBank)
        {
            if (stack == null || string.IsNullOrEmpty(stack.itemId) || stack.quantity <= 0)
                return;

            ItemDefinition item = contentDatabase != null ? contentDatabase.GetItem(stack.itemId) : null;
            string name = item != null
                ? QualityRules.DisplayName(item.displayName, stack.quality, stack.refinement)
                : stack.itemId;
            if (!string.IsNullOrEmpty(stack.socketItemId))
            {
                ItemDefinition socket = contentDatabase != null ? contentDatabase.GetItem(stack.socketItemId) : null;
                name += " [" + (socket != null ? socket.displayName : stack.socketItemId) + "]";
            }

            if (stack.locked)
                name += " (locked)";
            var row = new GameObject((inBank ? "Bank_" : "Item_") + stack.itemId);
            row.transform.SetParent(inventoryContent, false);
            row.AddComponent<Image>().color = new Color(0.18f, 0.22f, 0.18f, 1f);
            var element = row.AddComponent<LayoutElement>();
            element.preferredHeight = 28f;
            element.minHeight = 28f;
            Text label = Label(row.transform, name, 13, TextAnchor.MiddleLeft);
            Stretch(label.rectTransform, 8f, 6f, 2f, 2f);
            label.text = (inBank ? "Bank " : "") + name + " x" + stack.quantity;
            label.raycastTarget = false;
            row.AddComponent<ItemContext>().Bind(this, stack.itemId, inBank, stack.quality);
        }

        void RebuildLogs(GameSession session)
        {
            Clear(logsContent);
            if (session == null || session.Messages.Count == 0)
            {
                RowLabel(logsContent, "No messages yet.");
                return;
            }

            for (int i = session.Messages.Count - 1; i >= 0; i--)
                RowLabel(logsContent, session.Messages[i]);
        }

        void RebuildQuests(GameSession session)
        {
            if (questsPage == null)
                return;

            Text label = null;
            Text[] texts = questsPage.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].gameObject.name == "Quests")
                {
                    label = texts[i];
                    break;
                }
            }

            var body = new StringBuilder();
            body.Append("Quests");
            if (contentDatabase == null || contentDatabase.Quests.Count == 0)
            {
                body.Append("\nNo quests yet.");
            }
            else
            {
                for (int i = 0; i < contentDatabase.Quests.Count; i++)
                {
                    QuestDefinition quest = contentDatabase.Quests[i];
                    body.Append("\n").Append(quest.displayName).Append(" — ");
                    if (session != null && session.QuestDone(quest.id))
                        body.Append("Complete");
                    else if (session != null && session.QuestAccepted(quest.id))
                        body.Append("Accepted. ").Append(session.QuestNeed(quest)).Append(".");
                    else
                        body.Append(quest.summary);
                }
            }

            if (label != null)
                label.text = body.ToString();

            if (label != null)
            {
                var header = label.rectTransform;
                header.anchorMin = new Vector2(0f, 1f);
                header.anchorMax = new Vector2(1f, 1f);
                header.pivot = new Vector2(0.5f, 1f);
                header.sizeDelta = new Vector2(-24f, 36f);
                header.anchoredPosition = new Vector2(0f, -8f);
            }

            Transform list = questsPage.transform.Find("QuestButtons");
            if (list == null)
            {
                var buttons = new GameObject("QuestButtons");
                buttons.transform.SetParent(questsPage.transform, false);
                buttons.AddComponent<RectTransform>();
                list = buttons.transform;
            }

            var listRect = list.GetComponent<RectTransform>();
            listRect.anchorMin = Vector2.zero;
            listRect.anchorMax = Vector2.one;
            listRect.offsetMin = new Vector2(12f, 12f);
            listRect.offsetMax = new Vector2(-12f, -48f);
            var layout = list.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
                layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(8, 8, 4, 4);

            Clear(list);
            if (contentDatabase == null)
                return;

            for (int i = 0; i < contentDatabase.Quests.Count; i++)
            {
                QuestDefinition quest = contentDatabase.Quests[i];
                string id = quest.id;
                if (session == null || session.QuestDone(id))
                    continue;
                if (!session.QuestAccepted(id))
                    QuestOption(list, "Accept " + quest.displayName, () => AcceptQuest(id));
                else
                    QuestOption(list, "Turn in " + quest.displayName, () => TurnInQuest(id));
            }
        }

        void AcceptQuest(string questId)
        {
            GameSession session = ActiveSession();
            if (session != null)
                session.TryAcceptQuest(questId, out _);
            RebuildQuests(session);
        }

        void TurnInQuest(string questId)
        {
            GameSession session = ActiveSession();
            if (session != null)
                session.TryTurnInQuest(questId, out _);
            RebuildQuests(session);
        }

        void RebuildAchievements(GameSession session)
        {
            if (achievementsPage == null)
                return;

            Text label = null;
            Text[] texts = achievementsPage.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].gameObject.name == "Achievements")
                {
                    label = texts[i];
                    break;
                }
            }

            if (label == null)
                return;

            var body = new StringBuilder();
            body.Append("Achievements");
            if (session == null || session.Data.badges == null || session.Data.badges.Count == 0)
                body.Append("\nNo achievements yet.");
            else
            {
                for (int i = 0; i < session.Data.badges.Count; i++)
                    body.Append("\n").Append(session.Data.badges[i]);
            }

            label.text = body.ToString();
        }

        void RebuildGuide()
        {
            Clear(guideContent);
            if (guideContent != null)
            {
                var grid = guideContent.GetComponent<GridLayoutGroup>();
                if (grid != null)
                    grid.enabled = false;
                var vertical = guideContent.GetComponent<VerticalLayoutGroup>();
                if (vertical != null)
                    vertical.enabled = true;
                var fitter = guideContent.GetComponent<ContentSizeFitter>();
                if (fitter != null)
                    fitter.enabled = true;
            }

            if (contentDatabase == null)
            {
                RowLabel(guideContent, "No entries yet.");
                return;
            }

            if (!string.IsNullOrEmpty(guideSkill))
                RowButton(guideContent, "All skills", () => OpenSkillGuide(""));

            var ordered = new System.Collections.Generic.List<ActionDefinition>();
            for (int i = 0; i < contentDatabase.Actions.Count; i++)
            {
                if (contentDatabase.Actions[i] != null)
                    ordered.Add(contentDatabase.Actions[i]);
            }

            ordered.Sort((a, b) =>
            {
                int skill = string.CompareOrdinal(a.skillId, b.skillId);
                if (skill != 0)
                    return skill;
                return string.CompareOrdinal(a.displayName, b.displayName);
            });

            string query = string.IsNullOrEmpty(guideQuery) ? "" : guideQuery.ToLowerInvariant();
            string lastSkill = "";
            for (int i = 0; i < ordered.Count; i++)
            {
                ActionDefinition action = ordered[i];
                if (!string.IsNullOrEmpty(guideSkill) && action.skillId != guideSkill)
                    continue;
                string name = string.IsNullOrEmpty(action.displayName) ? action.id : action.displayName;
                string line = name + " — " + action.skillId + " level " + action.levelRequirement;
                if (query.Length > 0 && line.ToLowerInvariant().Contains(query) == false && action.skillId.ToLowerInvariant().Contains(query) == false)
                    continue;
                if (action.skillId != lastSkill)
                {
                    RowLabel(guideContent, action.skillId);
                    lastSkill = action.skillId;
                }

                RowLabel(guideContent, line);
            }

            if (lastSkill.Length == 0)
                RowLabel(guideContent, "No entries yet.");
        }

        void ShowPage(string next)
        {
            page = next;
            if (mapPage != null)
                mapPage.SetActive(next == "Map");
            if (logsPage != null)
                logsPage.SetActive(next == "Logs");
            if (questsPage != null)
            {
                questsPage.SetActive(next == "Quests");
                if (next == "Quests")
                    RebuildQuests(ActiveSession());
            }
            if (achievementsPage != null)
            {
                achievementsPage.SetActive(next == "Achievements");
                if (next == "Achievements")
                    RebuildAchievements(ActiveSession());
            }
            if (guidebookPage != null)
                guidebookPage.SetActive(next == "Guidebook");
            if (macrosPage != null)
                macrosPage.SetActive(next == "Macros");
            if (estatePage != null)
                estatePage.SetActive(next == "Estate");
            if (next == "Logs")
                RebuildLogs(ActiveSession());
            if (next == "Guidebook")
                RebuildGuide();
        }

        void OpenMap()
        {
            ShowPage("Map");
            if (SceneManager.GetActiveScene().name == "Estate")
                LoadScene("MainMenu");
        }

        void OpenEstate()
        {
            ShowPage("Estate");
            if (SceneManager.GetActiveScene().name != "Estate")
                LoadScene("Estate");
        }

        void ToggleRightSidebar()
        {
            rightHidden = !rightHidden;
            if (expandLabel != null)
                expandLabel.text = rightHidden ? "Show panels" : "Full screen";
            ApplyFrame();
            Canvas.ForceUpdateCanvases();
            if (mapBoard != null)
                mapBoard.Relayout();
        }

        void ToggleChat()
        {
            if (chatPanel != null)
                chatPanel.SetActive(!chatPanel.activeSelf);
        }

        void ApplyFrame()
        {
            float top = TopHeight + MessageHeight;
            float right = rightHidden ? 0f : RightWidth;
            if (rightSidebar != null)
                rightSidebar.SetActive(!rightHidden);

            RectTransform left = null;
            if (center != null && center.parent != null)
                left = center.parent.Find("LeftNav") as RectTransform;
            if (left != null)
            {
                left.gameObject.SetActive(true);
                left.anchorMin = new Vector2(0f, 0f);
                left.anchorMax = new Vector2(0f, 1f);
                left.pivot = new Vector2(0f, 0.5f);
                left.offsetMin = new Vector2(0f, BottomHeight);
                left.offsetMax = new Vector2(LeftWidth, -top);
            }

            if (rightSidebar != null)
            {
                var rightRect = rightSidebar.GetComponent<RectTransform>();
                rightRect.anchorMin = new Vector2(1f, 0f);
                rightRect.anchorMax = new Vector2(1f, 1f);
                rightRect.pivot = new Vector2(1f, 0.5f);
                rightRect.offsetMin = new Vector2(-RightWidth, BottomHeight);
                rightRect.offsetMax = new Vector2(0f, -top);
            }

            if (center != null)
            {
                center.anchorMin = Vector2.zero;
                center.anchorMax = Vector2.one;
                center.offsetMin = new Vector2(LeftWidth, BottomHeight);
                center.offsetMax = new Vector2(-right, -top);
            }
        }

        void Deposit(string itemId)
        {
            GameSession session = ActiveSession();
            if (session == null)
                return;
            int quantity = session.Data.GetItemQuantity(session.Data.inventory, itemId);
            if (session.Bank(itemId, quantity))
            {
                ItemDefinition item = contentDatabase != null ? contentDatabase.GetItem(itemId) : null;
                session.Remember("Deposited " + (item != null ? item.displayName : itemId) + ".");
            }
            CloseMenu();
        }

        void AskDrop(string itemId, int quality)
        {
            GameSession session = ActiveSession();
            ItemDefinition item = contentDatabase != null ? contentDatabase.GetItem(itemId) : null;
            string name = item != null ? QualityRules.DisplayName(item.displayName, quality, 0) : itemId;
            if (pendingDropId == itemId && pendingDropQuality == quality)
            {
                pendingDropId = "";
                pendingDropQuality = -2;
                if (session != null && session.DropStack(itemId, quality))
                {
                    if (messageText != null && session.Messages.Count > 0)
                        messageText.text = session.Messages[session.Messages.Count - 1];
                }
            }
            else
            {
                pendingDropId = itemId;
                pendingDropQuality = quality;
                string text = "Drop " + name + "? Choose Drop again to confirm.";
                if (session != null)
                    session.Remember(text);
                if (messageText != null)
                    messageText.text = text;
            }

            CloseMenu();
        }

        void RefineItem(string itemId, int quality)
        {
            GameSession session = ActiveSession();
            if (session != null)
                session.TryRefine(itemId, quality, out _);
            if (messageText != null && session != null && session.Messages.Count > 0)
                messageText.text = session.Messages[session.Messages.Count - 1];
            CloseMenu();
        }

        void RepairItem(string itemId, int quality)
        {
            GameSession session = ActiveSession();
            if (session != null)
                session.TryRepair(itemId, quality, out _);
            if (messageText != null && session != null && session.Messages.Count > 0)
                messageText.text = session.Messages[session.Messages.Count - 1];
            CloseMenu();
        }

        void SocketItem(string itemId, int quality)
        {
            GameSession session = ActiveSession();
            if (session == null || contentDatabase == null)
                return;

            string relicId = "";
            if (session.Data.inventory != null)
            {
                for (int i = 0; i < session.Data.inventory.Count; i++)
                {
                    ItemDefinition candidate = contentDatabase.GetItem(session.Data.inventory[i].itemId);
                    if (candidate != null && candidate.isSocketItem && session.Data.inventory[i].quantity > 0)
                    {
                        relicId = candidate.id;
                        break;
                    }
                }
            }

            session.TrySocket(itemId, quality, relicId, out _);
            if (messageText != null && session.Messages.Count > 0)
                messageText.text = session.Messages[session.Messages.Count - 1];
            CloseMenu();
        }

        void RemoveSocket(string itemId, int quality)
        {
            GameSession session = ActiveSession();
            if (session != null)
                session.TryRemoveSocket(itemId, quality, out _);
            if (messageText != null && session != null && session.Messages.Count > 0)
                messageText.text = session.Messages[session.Messages.Count - 1];
            CloseMenu();
        }

        void LockItem(string itemId, int quality, bool locked)
        {
            GameSession session = ActiveSession();
            if (session != null)
                session.SetLocked(itemId, quality, locked);
            CloseMenu();
        }

        void DrinkItem(string itemId)
        {
            GameSession session = ActiveSession();
            if (session != null)
                session.DrinkFromInventory(itemId);
            if (messageText != null && session != null && session.Messages.Count > 0)
                messageText.text = session.Messages[session.Messages.Count - 1];
            CloseMenu();
        }

        void CloseMenu()
        {
            if (contextMenu != null)
                contextMenu.SetActive(false);
        }

        string ExamineText(string itemId, int quality)
        {
            ItemDefinition item = contentDatabase != null ? contentDatabase.GetItem(itemId) : null;
            if (item == null)
                return itemId;

            string text = string.IsNullOrEmpty(item.examineText) ? item.displayName : item.examineText;
            if (quality >= 0 && QualityRules.Clamp(quality) != ItemQuality.Normal)
                text += " " + QualityRules.Clamp(quality) + " quality.";
            if (item.healAmount > 0)
                text += " Heals " + item.healAmount + ".";
            if (item.toolSpeedBonus > 0f)
                text += " Tool speed +" + Mathf.RoundToInt(item.toolSpeedBonus * 100f) + "%.";
            return text;
        }

        static bool CanEquip(ItemDefinition item)
        {
            return item != null && !string.IsNullOrEmpty(item.sourceSkillId)
                && (item.category == ItemCategory.Tool || item.category == ItemCategory.Equipment || item.toolSpeedBonus > 0f);
        }

        static string IdentityLine(GameSession session)
        {
            if (session == null || session.Data == null)
                return "Idle Eras";

            PlayerData data = session.Data;
            string name = string.IsNullOrEmpty(data.playerName) ? "Player" : data.playerName;
            string title = data.titles != null && data.titles.Count > 0 ? data.titles[0] : "—";
            int total = 0;
            if (data.skills != null)
            {
                for (int i = 0; i < data.skills.Count; i++)
                    total += data.skills[i].level;
            }

            int gold = data.GetItemQuantity(data.inventory, "coins") + data.GetItemQuantity(data.bank, "coins");
            int badges = data.badges != null ? data.badges.Count : 0;
            int hp = data.playerHp > 0 ? data.playerHp : CombatRules.MaxHp(data);
            return "Idle Eras   " + name + "   " + title
                + "\nCombat " + CombatLevel(data)
                + "   Total " + total
                + "   Gold " + gold
                + "   Slayer 0"
                + "   Badges " + badges
                + "   HP " + hp + "/" + CombatRules.MaxHp(data);
        }

        static int CombatLevel(PlayerData data)
        {
            string[] ids =
            {
                SkillIds.Melee, SkillIds.Ranged, SkillIds.Magic, SkillIds.Defence, SkillIds.Hitpoints
            };
            int sum = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                SkillProgress skill = data.GetSkill(ids[i]);
                sum += skill != null ? skill.level : 1;
            }

            int level = sum / ids.Length;
            return level < 1 ? 1 : level;
        }

        static string StatusLine(GameSession session)
        {
            const string macro = "No macro running";
            if (session == null)
                return "Idle — 0 XP/hour\n" + macro;

            if (!string.IsNullOrEmpty(session.Data.activeActionId))
            {
                ActionDefinition action = session.Content.GetAction(session.Data.activeActionId);
                if (action != null)
                    return ActionLine(session, action) + "\n" + macro;
            }

            if (!string.IsNullOrEmpty(session.Data.activeMonsterId))
            {
                MonsterDefinition monster = session.Content.GetMonster(session.Data.activeMonsterId);
                if (monster != null)
                    return CombatLine(session, monster) + "\n" + macro;
            }

            return "Idle — 0 XP/hour\n" + macro;
        }

        static string ActionLine(GameSession session, ActionDefinition action)
        {
            double time = session.EffectiveTime(action);
            double perHour = time <= 0d ? 0d : 3600d / time;
            int xp = Mathf.RoundToInt((float)(perHour * action.baseXp));
            string made = "nothing";
            if (action.primaryOutputs != null && action.primaryOutputs.Count > 0 && action.primaryOutputs[0].item != null)
            {
                int qty = action.primaryOutputs[0].quantity > 0 ? action.primaryOutputs[0].quantity : 1;
                made = action.primaryOutputs[0].item.displayName + " " + Mathf.RoundToInt((float)(perHour * qty)) + "/hour";
            }

            var extras = new StringBuilder();
            if (action.secondaryDrops != null)
            {
                int shown = 0;
                for (int i = 0; i < action.secondaryDrops.Count && shown < 3; i++)
                {
                    if (action.secondaryDrops[i].item == null)
                        continue;
                    if (extras.Length > 0)
                        extras.Append(", ");
                    extras.Append(action.secondaryDrops[i].item.displayName);
                    extras.Append(' ');
                    extras.Append(action.secondaryDrops[i].chancePercent.ToString("0.##"));
                    extras.Append('%');
                    shown++;
                }
            }

            string line = action.displayName + " mastery " + session.MasteryLevel(action)
                + " — " + xp + " XP/hour — " + made;
            if (extras.Length > 0)
                line += "\n" + extras;
            return line;
        }

        static string CombatLine(GameSession session, MonsterDefinition monster)
        {
            string food = "none";
            if (session.Data.inventory != null)
            {
                ItemDefinition best = null;
                for (int i = 0; i < session.Data.inventory.Count; i++)
                {
                    ItemDefinition item = session.Content.GetItem(session.Data.inventory[i].itemId);
                    if (item == null || item.healAmount <= 0 || session.Data.inventory[i].quantity <= 0)
                        continue;
                    if (best == null || item.healAmount > best.healAmount)
                        best = item;
                }

                if (best != null)
                    food = best.displayName;
            }

            int xp = Mathf.RoundToInt((float)session.XpPerHour());
            int accuracy = CombatRules.HitChance(CombatRules.SkillLevel(session.Data, SkillIds.Melee), monster.defence);
            string potions = "none";
            if (session.Data.attackPotionRounds > 0)
                potions = "Attack +" + session.Data.attackPotionDamage + " (" + session.Data.attackPotionRounds + ")";
            return "Fighting " + monster.displayName + "  " + session.Data.monsterHp + " HP — " + xp + " XP/hour"
                + "\nFood: " + food + "    Potions: " + potions + "    Accuracy " + accuracy + "%";
        }

        static string EstateLine(GameSession session)
        {
            int level = session != null ? session.Data.estateFurnaceLevel : 0;
            string where = session != null && session.Data.stationMode == 1 ? "You are at the estate." : "Open the estate to use this furnace.";
            string plot = session != null ? session.PlotStatus() : "Allotment is empty.";
            return "Estate furnace and anvil, level " + level + "\n" + where
                + "\nBlacksmithing here is faster than a world station.\nUpgrades cost Logs and Bronze bars.\n"
                + plot + "\nTend the chickens for eggs. The pen is already here.";
        }

        void EnsureEstateWork()
        {
            if (estatePage == null)
            {
                Transform[] transforms = GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < transforms.Length; i++)
                {
                    if (transforms[i].name == "EstatePage")
                    {
                        estatePage = transforms[i].gameObject;
                        break;
                    }
                }
            }

            if (estatePage == null || estatePage.transform.Find("Plant potato") != null)
                return;

            BarButton(estatePage.transform, "Plant potato", () => ActiveSession()?.PlantCrop("potato"), 180f);
            BarButton(estatePage.transform, "Harvest potato", () => ActiveSession()?.StartAction("farm_potato"), 180f);
            BarButton(estatePage.transform, "Tend chickens", () => ActiveSession()?.StartAction("tend_chickens"), 180f);
        }

        static string MacroLine(GameSession session)
        {
            int slots = session != null ? session.Data.activeMacroSlots : 1;
            int blocks = session != null ? session.Data.macroBlockLimit : 10;
            return "Macros\nSlots " + slots + "    Block limit " + blocks + "\nNo macro is running.";
        }

        string MapLine(GameSession session)
        {
            if (mapBoard != null)
                mapBoard.RefreshCorner(session);
            return "";
        }

        static string DeathPileLine(PlayerData data)
        {
            if (System.DateTime.TryParse(data.deathPileExpiresUtc, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.RoundtripKind, out System.DateTime expiry))
            {
                double minutes = (expiry - System.DateTime.UtcNow).TotalMinutes;
                if (minutes < 1d)
                    return "Dropped items expire in under a minute";
                return "Dropped items, " + System.Math.Ceiling(minutes) + " min left";
            }

            return "Dropped items";
        }

        GameSession ActiveSession()
        {
            if (bound != null)
                return bound;
            return GameManager.Instance != null ? GameManager.Instance.Session : null;
        }

        static void LoadScene(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                SceneManager.LoadScene(sceneName);
        }

        void UpgradeFurnace()
        {
            GameSession session = ActiveSession();
            if (session == null)
                return;
            session.TryUpgradeFurnace(out _);
        }

        void Recover()
        {
            GameSession session = ActiveSession();
            if (session == null)
                return;
            DeathRules.TryRecover(session.Data, System.DateTime.UtcNow);
        }

        RectTransform Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            go.AddComponent<Image>().color = color;
            return rect;
        }

        GameObject FillPage(string name, Transform parent, Color color)
        {
            RectTransform rect = Panel(name, parent, color);
            Stretch(rect, 0f, 0f, 0f, 0f);
            return rect.gameObject;
        }

        Text Label(Transform parent, string value, int size, TextAnchor anchor)
        {
            var go = new GameObject(value);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = value;
            return text;
        }

        void NavButton(Transform parent, string caption, UnityEngine.Events.UnityAction click)
        {
            BarButton(parent, caption, click, 160f);
            parent.GetChild(parent.childCount - 1).GetComponent<LayoutElement>().preferredHeight = 32f;
        }

        void BarButton(Transform parent, string caption, UnityEngine.Events.UnityAction click, float width)
        {
            var go = new GameObject(caption);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.22f, 0.32f, 0.24f, 1f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(click);
            var element = go.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = 28f;
            Text text = Label(go.transform, caption, 13, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 4f, 4f, 2f, 2f);
            text.text = caption;
        }

        void RowButton(Transform parent, string caption, UnityEngine.Events.UnityAction click)
        {
            RowButton(parent, caption, click, caption, 0f);
        }

        void RowButton(Transform parent, string caption, UnityEngine.Events.UnityAction click, string objectName, float width)
        {
            if (listRowPrefab != null)
            {
                HudRow row = Instantiate(listRowPrefab, parent);
                row.gameObject.name = string.IsNullOrEmpty(objectName) ? caption : objectName;
                row.Set(caption, click, width);
                return;
            }

            var go = new GameObject(string.IsNullOrEmpty(objectName) ? caption : objectName);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.2f, 0.28f, 0.22f, 1f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(click);
            var element = go.AddComponent<LayoutElement>();
            element.preferredHeight = 26f;
            element.minHeight = 26f;
            if (width > 0f)
                element.preferredWidth = width;
            Text text = Label(go.transform, caption, 13, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 4f, 4f, 2f, 2f);
            text.text = caption;
        }

        void QuestOption(Transform parent, string caption, UnityEngine.Events.UnityAction click)
        {
            var go = new GameObject(caption);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.24f, 0.36f, 0.28f, 1f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(click);
            var element = go.AddComponent<LayoutElement>();
            element.preferredHeight = 48f;
            element.minHeight = 48f;
            Text text = Label(go.transform, caption, 16, TextAnchor.MiddleLeft);
            Stretch(text.rectTransform, 10f, 10f, 4f, 4f);
            text.text = caption;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = Color.white;
        }

        void RowLabel(Transform parent, string caption)
        {
            if (listRowPrefab != null)
            {
                HudRow row = Instantiate(listRowPrefab, parent);
                row.gameObject.name = caption;
                row.Set(caption, null, 0f);
                return;
            }

            Text text = Label(parent, caption, 14, TextAnchor.MiddleLeft);
            text.text = caption;
            var element = text.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 22f;
            element.minHeight = 22f;
        }

        static void Flex(Transform content, float flexible, float minHeight)
        {
            var element = content.parent.parent.gameObject.AddComponent<LayoutElement>();
            element.flexibleHeight = flexible;
            element.minHeight = minHeight;
        }

        Transform Scroll(Transform parent, string name)
        {
            var scrollGo = new GameObject(name);
            scrollGo.transform.SetParent(parent, false);
            scrollGo.AddComponent<RectTransform>();
            scrollGo.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.2f);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollGo.transform, false);
            var viewRect = viewport.AddComponent<RectTransform>();
            Stretch(viewRect, 0f, 0f, 0f, 0f);
            viewport.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewport.AddComponent<Mask>().showMaskGraphic = false;

            var content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.spacing = 2f;
            layout.padding = new RectOffset(4, 4, 4, 4);
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewRect;
            scroll.content = contentRect;
            return content.transform;
        }

        static void AnchorBar(RectTransform rect, bool top, float height)
        {
            rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = Vector2.zero;
        }

        static void Stretch(RectTransform rect, float left, float right, float bottom, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        static void Clear(Transform parent)
        {
            if (parent == null)
                return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying)
                    Object.Destroy(parent.GetChild(i).gameObject);
                else
                    Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }
    }

    /// <summary>
    /// Shows a one-line tip while the pointer is over a skill cell.
    /// </summary>
    public class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string tip;
        public Text target;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (target != null)
                target.text = tip ?? "";
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (target != null)
                target.text = "";
        }
    }
}
