using System.Collections.Generic;
using System.Text;
using IdleEras.Combat;
using IdleEras.Core;
using IdleEras.Skills;
using IdleEras.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IdleEras.UI
{
    /// <summary>
    /// Pannable keyed map. Hexes are sampled data. Settlements are circle markers, not painted art.
    /// </summary>
    public class MapBoard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler, IPointerClickHandler
    {
        HudController hud;
        ContentDatabase content;
        WorldHexMap hexMap;
        RawImage mapImage;
        RectTransform viewport;
        RectTransform overlay;
        Text cornerText;
        Text infoText;
        RectTransform infoRect;
        Transform actionRoot;
        Image selection;
        int selectedColumn = -1;
        int selectedRow = -1;
        Texture2D shownMap;
        int gridHexCount;
        int gridLinePixels;
        readonly List<MarkerView> markers = new List<MarkerView>();
        readonly List<MarkerView> findIcons = new List<MarkerView>();
        Image youMarker;
        string findKey = "";
        float panX;
        float panY;
        float zoom = 1f;
        float dragDistance;
        float laidWidth = -1f;
        float laidHeight = -1f;
        float laidZoom = -1f;
        float laidPanX;
        float laidPanY;
        string layerId = "present";
        Sprite circleSprite;

        public string LayerId => layerId;
        public WorldHexMap HexMap => hexMap;
        public Transform ActionRoot => actionRoot;
        public int GridHexCount => gridHexCount;
        public int GridLinePixels => gridLinePixels;

        public void WriteShownPng(string path)
        {
            if (shownMap == null || string.IsNullOrEmpty(path))
                return;
            System.IO.File.WriteAllBytes(path, shownMap.EncodeToPNG());
        }

        class MarkerView
        {
            public string locationId;
            public int column;
            public int row;
            public RectTransform rect;
            public float nudgeX;
            public float nudgeY;
        }

        public void Build(HudController owner, ContentDatabase database)
        {
            hud = owner;
            content = database;
            hexMap = WorldHexMap.Active != null ? WorldHexMap.Active : Resources.Load<WorldHexMap>("WorldHexMap");
            circleSprite = CircleSprite();

            var column = gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(0, 0, 0, 0);
            column.spacing = 2f;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = true;

            var body = new GameObject("MapBody");
            body.transform.SetParent(transform, false);
            var bodyRow = body.AddComponent<HorizontalLayoutGroup>();
            bodyRow.spacing = 6f;
            bodyRow.childControlWidth = true;
            bodyRow.childControlHeight = true;
            bodyRow.childForceExpandWidth = true;
            bodyRow.childForceExpandHeight = true;
            var bodyElement = body.AddComponent<LayoutElement>();
            bodyElement.flexibleHeight = 1f;
            bodyElement.minHeight = 180f;

            var viewGo = new GameObject("MapViewport");
            viewGo.transform.SetParent(body.transform, false);
            viewport = viewGo.AddComponent<RectTransform>();
            var viewElement = viewGo.AddComponent<LayoutElement>();
            viewElement.flexibleWidth = 1f;
            viewElement.flexibleHeight = 1f;
            viewElement.minWidth = 160f;
            viewElement.minHeight = 180f;
            mapImage = viewGo.AddComponent<RawImage>();
            mapImage.color = Color.white;
            mapImage.raycastTarget = true;
            viewGo.AddComponent<RectMask2D>();
            var events = viewGo.AddComponent<MapViewportRelay>();
            events.board = this;

            var overlayGo = new GameObject("HexOverlay");
            overlayGo.transform.SetParent(viewGo.transform, false);
            overlay = overlayGo.AddComponent<RectTransform>();
            Stretch(overlay);
            overlayGo.AddComponent<CanvasRenderer>();
            var overlayImage = overlayGo.AddComponent<Image>();
            overlayImage.color = new Color(1f, 1f, 1f, 0f);
            overlayImage.raycastTarget = false;

            var selected = new GameObject("HexSelection");
            selected.transform.SetParent(overlay, false);
            selection = selected.AddComponent<Image>();
            selection.sprite = HexFillSprite();
            selection.color = new Color(1f, 0.86f, 0.2f, 0.55f);
            selection.raycastTarget = false;
            selected.SetActive(false);

            var info = new GameObject("MapInfo");
            info.transform.SetParent(overlay, false);
            infoRect = info.AddComponent<RectTransform>();
            var infoLayout = info.AddComponent<VerticalLayoutGroup>();
            infoLayout.padding = new RectOffset(8, 8, 6, 6);
            infoLayout.spacing = 3f;
            infoLayout.childControlWidth = true;
            infoLayout.childControlHeight = true;
            infoLayout.childForceExpandWidth = true;
            infoLayout.childForceExpandHeight = false;
            var infoElement = info.AddComponent<LayoutElement>();
            infoElement.preferredWidth = 230f;
            infoElement.minWidth = 180f;
            var fitter = info.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            info.AddComponent<Image>().color = new Color(0.1f, 0.14f, 0.12f, 0.96f);
            infoText = SmallLabel(info.transform, "");
            infoText.alignment = TextAnchor.UpperLeft;
            infoText.horizontalOverflow = HorizontalWrapMode.Wrap;
            infoText.verticalOverflow = VerticalWrapMode.Overflow;
            infoText.fontSize = 13;
            var infoLabelElement = infoText.gameObject.AddComponent<LayoutElement>();
            infoLabelElement.minHeight = 48f;
            infoLabelElement.preferredHeight = 148f;
            var actions = new GameObject("MapActions");
            actions.transform.SetParent(info.transform, false);
            var actionLayout = actions.AddComponent<VerticalLayoutGroup>();
            actionLayout.spacing = 3f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            actionLayout.childForceExpandHeight = false;
            actionRoot = actions.transform;
            info.SetActive(false);

            cornerText = SmallLabel(viewGo.transform, "Present");
            var cornerRect = cornerText.rectTransform;
            cornerRect.anchorMin = new Vector2(0f, 1f);
            cornerRect.anchorMax = new Vector2(0f, 1f);
            cornerRect.pivot = new Vector2(0f, 1f);
            cornerRect.anchoredPosition = new Vector2(8f, -4f);
            cornerRect.sizeDelta = new Vector2(280f, 18f);
            cornerText.fontSize = 12;
            cornerText.alignment = TextAnchor.MiddleLeft;
            cornerText.color = new Color(0.95f, 0.97f, 0.92f, 1f);

            var expandGo = new GameObject("Expand map");
            expandGo.transform.SetParent(viewGo.transform, false);
            var expandRect = expandGo.AddComponent<RectTransform>();
            expandRect.anchorMin = new Vector2(1f, 0f);
            expandRect.anchorMax = new Vector2(1f, 0f);
            expandRect.pivot = new Vector2(1f, 0f);
            expandRect.anchoredPosition = new Vector2(-8f, 8f);
            expandRect.sizeDelta = new Vector2(118f, 28f);
            var expandImage = expandGo.AddComponent<Image>();
            expandImage.color = new Color(0.16f, 0.26f, 0.2f, 0.95f);
            var expandButton = expandGo.AddComponent<Button>();
            expandButton.targetGraphic = expandImage;
            Text expandLabel = SmallLabel(expandGo.transform, "Full screen");
            Stretch(expandLabel.rectTransform);
            expandLabel.alignment = TextAnchor.MiddleCenter;
            expandLabel.fontSize = 13;
            expandLabel.raycastTarget = false;

            ShowLayer("present");
        }

        public void ShowLayer(string id)
        {
            layerId = id;
            HexLayerData layer = hexMap != null ? hexMap.GetLayer(id) : null;
            PaintMap(layer);
            if (mapImage != null)
            {
                mapImage.texture = shownMap != null ? shownMap : (layer != null ? layer.texture : null);
                mapImage.uvRect = new Rect(panX, panY, zoom, zoom);
            }

            RefreshCorner(hud != null ? hud.BoundSession() : null);
            RebuildMarkers();
            findKey = "";
            if (infoRect != null)
                infoRect.SetAsLastSibling();
            laidWidth = -1f;
            LayoutOverlays();
        }

        void LateUpdate()
        {
            if (viewport == null)
                return;
            Rect rect = viewport.rect;
            if (rect.width < 2f || rect.height < 2f)
                return;
            if (Mathf.Abs(rect.width - laidWidth) < 0.5f && Mathf.Abs(rect.height - laidHeight) < 0.5f
                && Mathf.Abs(zoom - laidZoom) < 0.001f && Mathf.Abs(panX - laidPanX) < 0.0001f && Mathf.Abs(panY - laidPanY) < 0.0001f)
                return;
            LayoutOverlays();
        }

        public void RefreshYou(GameSession session)
        {
            if (session != null)
                session.EnsureMapSpawn();
            if (session != null && !string.IsNullOrEmpty(session.Data.mapLayerId) && session.Data.mapLayerId != layerId)
                ShowLayer(session.Data.mapLayerId);
            if (youMarker == null)
                return;
            bool show = session != null && session.Data.hexColumn >= 0 && session.Data.mapLayerId == layerId;
            youMarker.gameObject.SetActive(show);
            if (show)
                PlaceRect(youMarker.rectTransform, session.Data.hexColumn, session.Data.hexRow, 0.45f);
            RefreshFinds(session);
        }

        public void RefreshFinds(GameSession session)
        {
            string key = FindKey(session);
            if (key == findKey)
                return;
            findKey = key;
            for (int i = 0; i < findIcons.Count; i++)
            {
                if (findIcons[i].rect != null)
                    Discard(findIcons[i].rect.gameObject);
            }

            findIcons.Clear();
            if (session == null || session.Data.hexFinds == null || overlay == null)
                return;

            int shown = 0;
            for (int i = 0; i < session.Data.hexFinds.Count; i++)
            {
                HexFind find = session.Data.hexFinds[i];
                if (find == null || find.layerId != layerId)
                    continue;
                var go = new GameObject("Find_" + find.column + "_" + find.row + "_" + shown);
                go.transform.SetParent(overlay, false);
                var image = go.AddComponent<Image>();
                image.sprite = circleSprite;
                image.raycastTarget = false;
                image.color = find.kind == "event"
                    ? new Color(0.9f, 0.45f, 0.15f, 0.95f)
                    : find.kind == "poi"
                        ? new Color(0.62f, 0.45f, 0.9f, 0.95f)
                        : new Color(0.3f, 0.72f, 0.38f, 0.95f);
                string letter = string.IsNullOrEmpty(find.skillId) ? (find.kind == "event" ? "!" : "?") : find.skillId.Substring(0, 1);
                Text mark = SmallLabel(go.transform, letter);
                Stretch(mark.rectTransform);
                mark.alignment = TextAnchor.MiddleCenter;
                mark.color = new Color(0.08f, 0.08f, 0.05f, 1f);
                float nudgeX = (shown % 3 - 1) * 0.28f;
                float nudgeY = shown % 2 == 0 ? 0.22f : -0.22f;
                findIcons.Add(new MarkerView
                {
                    column = find.column,
                    row = find.row,
                    rect = go.GetComponent<RectTransform>(),
                    nudgeX = nudgeX,
                    nudgeY = nudgeY
                });
                shown++;
                if (shown >= 24)
                    break;
            }

            LayoutOverlays();
        }

        static string FindKey(GameSession session)
        {
            if (session == null || session.Data.hexFinds == null)
                return "0";
            return session.Data.mapLayerId + ":" + session.Data.hexFinds.Count + ":" + session.Data.hexColumn;
        }

        public string DescribeHex(int column, int row)
        {
            HexLayerData layer = hexMap != null ? hexMap.GetLayer(layerId) : null;
            if (layer == null || hexMap == null)
                return "The keyed map is not imported.";

            string biomeId = hexMap.BiomeAt(layer, column, row);
            BiomeRecord record = BiomeLedger.Find(hexMap.biomes, biomeId);
            byte lockKind = hexMap.LockAt(layer, column, row);
            string name = record != null ? record.displayName : biomeId;
            string activities = record != null ? record.activities : "";
            string lockText = LockText(lockKind);
            string era = layer.displayName;
            var body = name + "\n" + era + "\n" + lockText;
            if (!string.IsNullOrEmpty(activities))
                body += "\n" + activities;
            LocationDefinition marker = MarkerAt(column, row);
            if (marker != null)
                body += "\n" + marker.displayName + " — settlement. " + marker.summary;
            return body;
        }

        public void Select(int column, int row)
        {
            selectedColumn = column;
            selectedRow = row;
            LayoutOverlays();
        }

        public void SetInfo(string text)
        {
            if (infoText != null)
            {
                infoText.text = text ?? "";
                bool hasText = infoText.text.Length > 0;
                infoText.gameObject.SetActive(hasText);
                var element = infoText.GetComponent<LayoutElement>();
                if (element != null)
                {
                    element.preferredHeight = hasText ? 148f : 0f;
                    element.minHeight = hasText ? 48f : 0f;
                }
            }

            bool show = selectedColumn >= 0 || (actionRoot != null && actionRoot.childCount > 0);
            if (infoRect != null)
                infoRect.gameObject.SetActive(show);
        }

        public void RefreshCorner(GameSession session)
        {
            if (cornerText == null)
                return;
            HexLayerData layer = hexMap != null ? hexMap.GetLayer(layerId) : null;
            string mapName = layer != null && !string.IsNullOrEmpty(layer.displayName) ? layer.displayName : layerId;
            string where = "";
            if (session != null && content != null && session.Data.mapLayerId == layerId
                && !string.IsNullOrEmpty(session.Data.currentLocationId))
            {
                LocationDefinition place = content.GetLocation(session.Data.currentLocationId);
                if (place != null)
                    where = " — " + place.displayName;
            }

            cornerText.text = mapName + where;
        }

        public void Relayout()
        {
            LayoutOverlays();
        }

        public string InfoBlock(int column, int row, LocationDefinition marker)
        {
            HexLayerData layer = hexMap != null ? hexMap.GetLayer(layerId) : null;
            if (layer == null || hexMap == null || column < 0)
                return "";

            string biomeId = hexMap.BiomeAt(layer, column, row);
            BiomeRecord record = BiomeLedger.Find(hexMap.biomes, biomeId);
            string attraction = marker != null ? marker.displayName : (record != null ? record.displayName : biomeId);
            string risk = record != null ? record.risk : "safe";
            string difficulty = risk == "high" ? "Dangerous" : risk == "watch" ? "Hazardous" : "Calm";
            string biomeLine = record != null ? record.displayName : biomeId;
            if (marker != null && !string.IsNullOrEmpty(marker.biome) && biomeLine.IndexOf(marker.biome, System.StringComparison.Ordinal) < 0)
                biomeLine += "\n" + marker.biome;
            var body = new StringBuilder();
            body.Append(attraction);
            body.Append('\n').Append(difficulty).Append(". ").Append(LockText(hexMap.LockAt(layer, column, row)));
            body.Append('\n').Append(biomeLine);
            if (record != null && !string.IsNullOrEmpty(record.activities))
                body.Append('\n').Append(record.activities);
            if (marker != null && !string.IsNullOrEmpty(marker.summary))
                body.Append('\n').Append(marker.summary);
            return body.ToString();
        }

        public void ActivateMarker(string locationId)
        {
            if (content == null || hud == null)
                return;
            LocationDefinition location = content.GetLocation(locationId);
            if (location == null)
                return;
            hud.ArriveAt(locationId);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragDistance = 0f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            dragDistance += eventData.delta.magnitude;
            if (viewport == null)
                return;
            Rect rect = viewport.rect;
            if (rect.width < 2f || rect.height < 2f)
                return;
            panX -= eventData.delta.x / rect.width * zoom;
            panY -= eventData.delta.y / rect.height * zoom;
            ApplyUv();
            LayoutOverlays();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
        }

        public void OnScroll(PointerEventData eventData)
        {
            float wheel = eventData.scrollDelta.y;
            if (Mathf.Abs(wheel) < 0.01f)
                return;
            zoom *= wheel > 0f ? 0.9f : 1.1f;
            zoom = Mathf.Clamp(zoom, SlippyMap.MinZoom, 1f);
            ApplyUv();
            LayoutOverlays();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (dragDistance > 8f || hexMap == null || viewport == null)
                return;
            HexLayerData layer = hexMap.GetLayer(layerId);
            if (layer == null || layer.texture == null)
                return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;
            Rect rect = viewport.rect;
            if (rect.width < 2f || rect.height < 2f)
                return;
            float nx = local.x / rect.width + 0.5f;
            float ny = local.y / rect.height + 0.5f;
            float u = Mathf.Repeat(panX + nx * zoom, 1f);
            float v = Mathf.Repeat(panY + ny * zoom, 1f);
            float x = u * layer.texture.width;
            float yFromTop = (1f - v) * layer.texture.height;
            HexCoord.Nearest(x, yFromTop, layer.texture.width, layer.texture.height, out int column, out int row);
            Inspect(column, row, MarkerAt(column, row));
        }

        void Inspect(int column, int row, LocationDefinition marker)
        {
            Select(column, row);
            hud.InspectHex(column, row, marker != null ? marker.id : "");
        }

        void ApplyUv()
        {
            if (mapImage != null)
                mapImage.uvRect = new Rect(Mathf.Repeat(panX, 1f), Mathf.Repeat(panY, 1f), zoom, zoom);
        }

        void PaintMap(HexLayerData layer)
        {
            gridHexCount = 0;
            gridLinePixels = 0;
            if (layer == null || layer.texture == null)
            {
                ReplaceShown(null);
                return;
            }

            Color32[] pixels = layer.texture.GetPixels32();
            int width = layer.texture.width;
            int height = layer.texture.height;
            float size = (width / (float)HexCoord.Columns) / 1.5f;
            for (int row = 0; row < HexCoord.Rows; row++)
            {
                for (int column = 0; column < HexCoord.Columns; column++)
                {
                    byte lockKind = hexMap.LockAt(layer, column, row);
                    if (lockKind == BiomeLedger.LockVoid || lockKind == BiomeLedger.LockSealed)
                        continue;
                    Vector2 center = HexCoord.Center(column, row, width, height);
                    Color color = BorderColor(layer, column, row, lockKind);
                    var status = new Color32(
                        (byte)Mathf.RoundToInt(color.r * 255f),
                        (byte)Mathf.RoundToInt(color.g * 255f),
                        (byte)Mathf.RoundToInt(color.b * 255f),
                        255);
                    gridLinePixels += StampHex(pixels, width, height, center, size, status);
                    gridHexCount++;
                }
            }

            StampEdgeGlow(pixels, width, height);
            var painted = new Texture2D(width, height, TextureFormat.RGBA32, false);
            painted.wrapMode = TextureWrapMode.Repeat;
            painted.filterMode = FilterMode.Bilinear;
            painted.SetPixels32(pixels);
            painted.Apply(false, false);
            ReplaceShown(painted);
        }

        static int StampHex(Color32[] pixels, int width, int height, Vector2 center, float size, Color32 status)
        {
            int radius = Mathf.CeilToInt(size) + 2;
            int originX = Mathf.RoundToInt(center.x);
            int originY = Mathf.RoundToInt(center.y);
            int written = 0;
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    float nx = dx / size;
                    float ny = dy / size;
                    float inner = 1f - 1.2f / (size < 1.2f ? 1.2f : size);
                    if (!FlatContains(nx, ny, 1f) || FlatContains(nx, ny, inner))
                        continue;
                    Color32 inked = status;
                    int x = HexCoord.Mod(originX + dx, width);
                    int yFromTop = HexCoord.Mod(originY + dy, height);
                    int py = height - 1 - yFromTop;
                    pixels[py * width + x] = inked;
                    written++;
                }
            }

            return written;
        }

        static void StampEdgeGlow(Color32[] pixels, int width, int height)
        {
            const int reach = 46;
            for (int y = 0; y < height; y++)
            {
                int fromY = Mathf.Min(y, height - 1 - y);
                for (int x = 0; x < width; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, width - 1 - x), fromY);
                    if (edge >= reach)
                        continue;
                    float t = 1f - edge / (float)reach;
                    t = t * t;
                    int index = y * width + x;
                    Color32 src = pixels[index];
                    pixels[index] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(src.r + (255f - src.r) * t), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(src.g * (1f - t * 0.82f)), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(src.b * (1f - t * 0.82f)), 0, 255),
                        255);
                }
            }
        }

        void ReplaceShown(Texture2D next)
        {
            if (shownMap != null && shownMap != next)
                DiscardTexture(shownMap);
            shownMap = next;
        }

        static void DiscardTexture(Texture2D texture)
        {
            if (Application.isPlaying)
                Object.Destroy(texture);
            else
                Object.DestroyImmediate(texture);
        }

        void RebuildMarkers()
        {
            for (int i = 0; i < markers.Count; i++)
            {
                if (markers[i].rect != null)
                    Discard(markers[i].rect.gameObject);
            }

            markers.Clear();
            if (youMarker != null)
                Discard(youMarker.gameObject);
            youMarker = null;
            if (content == null || overlay == null)
                return;

            for (int i = 0; i < content.Locations.Count; i++)
            {
                LocationDefinition location = content.Locations[i];
                if (location == null || !location.placedOnMap || location.mapLayerId != layerId)
                    continue;
                var go = new GameObject("Marker_" + location.id);
                go.transform.SetParent(overlay, false);
                var image = go.AddComponent<Image>();
                image.sprite = circleSprite;
                image.color = new Color(0.95f, 0.82f, 0.25f, 0.95f);
                image.raycastTarget = false;
                Text letter = SmallLabel(go.transform, string.IsNullOrEmpty(location.markerLetter) ? "?" : location.markerLetter);
                Stretch(letter.rectTransform);
                letter.alignment = TextAnchor.MiddleCenter;
                letter.color = new Color(0.1f, 0.08f, 0.02f, 1f);
                markers.Add(new MarkerView { locationId = location.id, column = location.hexColumn, row = location.hexRow, rect = go.GetComponent<RectTransform>() });
            }

            var you = new GameObject("YouMarker");
            you.transform.SetParent(overlay, false);
            youMarker = you.AddComponent<Image>();
            youMarker.sprite = circleSprite;
            youMarker.color = new Color(0.95f, 0.95f, 0.95f, 0.95f);
            youMarker.raycastTarget = false;
            you.SetActive(false);
        }

        void LayoutOverlays()
        {
            if (viewport == null || hexMap == null)
                return;
            Rect rect = viewport.rect;
            if (rect.width < 2f || rect.height < 2f)
                return;
            HexLayerData layer = hexMap.GetLayer(layerId);
            if (layer == null || layer.texture == null)
                return;

            if (selection != null)
            {
                selection.gameObject.SetActive(selectedColumn >= 0);
                if (selectedColumn >= 0)
                    Place(selection.rectTransform, layer, selectedColumn, selectedRow, rect, 1f, true);
            }
            for (int i = 0; i < markers.Count; i++)
                Place(markers[i].rect, layer, markers[i].column, markers[i].row, rect, 0.62f, false);
            for (int i = 0; i < findIcons.Count; i++)
            {
                MarkerView icon = findIcons[i];
                Place(icon.rect, layer, icon.column, icon.row, rect, 0.34f, false);
                if (icon.rect != null && icon.rect.gameObject.activeSelf)
                {
                    float cell = Mathf.Min(rect.width / HexCoord.Columns, rect.height / HexCoord.Rows) / zoom;
                    icon.rect.anchoredPosition += new Vector2(icon.nudgeX * cell, icon.nudgeY * cell);
                }
            }
            if (youMarker != null && youMarker.gameObject.activeSelf)
            {
                LocationDefinition here = CurrentSettlement(hud != null ? hud.BoundSession() : null);
                if (here != null)
                    Place(youMarker.rectTransform, layer, here.hexColumn, here.hexRow, rect, 0.34f, false);
            }

            PlaceInfo(layer, rect);
            laidWidth = rect.width;
            laidHeight = rect.height;
            laidZoom = zoom;
            laidPanX = panX;
            laidPanY = panY;
            if (infoRect != null)
                infoRect.SetAsLastSibling();
        }

        void PlaceInfo(HexLayerData layer, Rect view)
        {
            if (infoRect == null)
                return;
            bool listed = actionRoot != null && actionRoot.childCount > 0;
            bool open = selectedColumn >= 0 || listed;
            infoRect.gameObject.SetActive(open);
            if (!open || overlay == null || viewport == null)
                return;

            if (selectedColumn < 0)
            {
                if (infoRect.parent != viewport)
                    infoRect.SetParent(viewport, false);
                infoRect.anchorMin = new Vector2(0f, 1f);
                infoRect.anchorMax = new Vector2(0f, 1f);
                infoRect.pivot = new Vector2(0f, 1f);
                infoRect.anchoredPosition = new Vector2(8f, -24f);
                infoRect.sizeDelta = new Vector2(230f, infoRect.sizeDelta.y);
                infoRect.SetAsLastSibling();
                return;
            }

            if (infoRect.parent != overlay)
                infoRect.SetParent(overlay, false);
            if (!TryHexPoint(layer, selectedColumn, selectedRow, view, out Vector2 anchored, out float nx, out float ny))
            {
                infoRect.gameObject.SetActive(false);
                return;
            }

            bool hangLeft = nx > 0.62f;
            bool hangUp = ny < 0.38f;
            infoRect.anchorMin = new Vector2(0.5f, 0.5f);
            infoRect.anchorMax = new Vector2(0.5f, 0.5f);
            infoRect.pivot = new Vector2(hangLeft ? 1f : 0f, hangUp ? 0f : 1f);
            infoRect.sizeDelta = new Vector2(230f, infoRect.sizeDelta.y);
            infoRect.anchoredPosition = anchored + new Vector2(hangLeft ? -14f : 14f, hangUp ? 12f : -12f);
            infoRect.SetAsLastSibling();
        }

        void PlaceRect(RectTransform rect, int column, int row, float scale)
        {
            HexLayerData layer = hexMap != null ? hexMap.GetLayer(layerId) : null;
            if (layer == null || viewport == null)
                return;
            Place(rect, layer, column, row, viewport.rect, scale, false);
        }

        bool TryHexPoint(HexLayerData layer, int column, int row, Rect view, out Vector2 anchored, out float nx, out float ny)
        {
            anchored = Vector2.zero;
            nx = 0f;
            ny = 0f;
            if (layer == null || layer.texture == null)
                return false;
            Vector2 center = HexCoord.Center(column, row, layer.texture.width, layer.texture.height);
            float u = center.x / layer.texture.width;
            float v = 1f - center.y / layer.texture.height;
            float du = Mathf.Repeat(u - Mathf.Repeat(panX, 1f), 1f);
            float dv = Mathf.Repeat(v - Mathf.Repeat(panY, 1f), 1f);
            if (du > zoom || dv > zoom)
                return false;
            nx = du / zoom;
            ny = dv / zoom;
            anchored = new Vector2((nx - 0.5f) * view.width, (ny - 0.5f) * view.height);
            return true;
        }

        void Place(RectTransform rect, HexLayerData layer, int column, int row, Rect view, float scale, bool tile)
        {
            if (rect == null || layer.texture == null)
                return;
            if (!TryHexPoint(layer, column, row, view, out Vector2 anchored, out _, out _))
            {
                rect.gameObject.SetActive(false);
                return;
            }

            rect.gameObject.SetActive(true);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchored;
            float columnSpacing = view.width / HexCoord.Columns / zoom;
            float rowSpacing = view.height / HexCoord.Rows / zoom;
            if (tile)
            {
                float hexW = columnSpacing * (4f / 3f);
                float hexH = (1.1547005f * layer.texture.width / HexCoord.Columns) / layer.texture.height * view.height / zoom;
                rect.sizeDelta = new Vector2(hexW, hexH);
            }
            else
            {
                float cell = Mathf.Min(columnSpacing, rowSpacing);
                rect.sizeDelta = new Vector2(cell * scale, cell * scale);
            }
        }

        LocationDefinition MarkerAt(int column, int row)
        {
            if (content == null)
                return null;
            for (int i = 0; i < content.Locations.Count; i++)
            {
                LocationDefinition location = content.Locations[i];
                if (location != null && location.placedOnMap && location.mapLayerId == layerId
                    && location.hexColumn == column && location.hexRow == row)
                    return location;
            }

            return null;
        }

        LocationDefinition CurrentSettlement(GameSession session)
        {
            if (session == null || content == null || string.IsNullOrEmpty(session.Data.currentLocationId))
                return null;
            return content.GetLocation(session.Data.currentLocationId);
        }

        Color BorderColor(HexLayerData layer, int column, int row, byte lockKind)
        {
            if (lockKind == BiomeLedger.LockImpassable)
                return new Color(0.62f, 0.62f, 0.62f, 1f);
            BiomeRecord record = BiomeLedger.Find(hexMap.biomes, hexMap.BiomeAt(layer, column, row));
            string risk = record != null ? record.risk : "safe";
            if (risk == "high")
                return new Color(0.86f, 0.16f, 0.12f, 1f);
            if (risk == "watch")
                return new Color(0.95f, 0.62f, 0.12f, 1f);
            return new Color(0.78f, 0.8f, 0.76f, 1f);
        }

        static string LockText(byte lockKind)
        {
            if (lockKind == BiomeLedger.LockVoid)
                return "Void. You cannot enter.";
            if (lockKind == BiomeLedger.LockSealed)
                return "Sealed. You cannot enter until it is opened.";
            if (lockKind == BiomeLedger.LockImpassable)
                return "Impassable. You can see it, but you cannot enter.";
            return "Open. No lock.";
        }

        Text SmallLabel(Transform parent, string caption)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 12;
            text.color = Color.white;
            text.text = caption;
            text.raycastTarget = false;
            return text;
        }

        static void Discard(GameObject go)
        {
            if (Application.isPlaying)
                Object.Destroy(go);
            else
                Object.DestroyImmediate(go);
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Flat-top hex. nx is the horizontal radius, so the left and right points sit at ±1 and the top and bottom flats sit at ±0.866.
        /// Vertices run clockwise, and the interior is the right-hand side of each edge.
        /// </summary>
        static bool FlatContains(float nx, float ny, float scale)
        {
            Vector2[] vertices =
            {
                new Vector2(1f, 0f),
                new Vector2(0.5f, -0.8660254f),
                new Vector2(-0.5f, -0.8660254f),
                new Vector2(-1f, 0f),
                new Vector2(-0.5f, 0.8660254f),
                new Vector2(0.5f, 0.8660254f)
            };
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 a = vertices[i] * scale;
                Vector2 b = vertices[(i + 1) % vertices.Length] * scale;
                float cross = (b.x - a.x) * (ny - a.y) - (b.y - a.y) * (nx - a.x);
                if (cross > 0.001f)
                    return false;
            }

            return true;
        }

        static Sprite HexFillSprite()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = ((y + 0.5f) / size * 2f - 1f) * 0.8660254f;
                    pixels[y * size + x] = FlatContains(nx, ny, 1f)
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(0, 0, 0, 0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite CircleSprite()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            Vector2 center = new Vector2(15.5f, 15.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    byte alpha = dist <= 14f ? (byte)255 : (byte)0;
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// The layout root receives no drags. The viewport forwards them here.
        /// </summary>
        public class MapViewportRelay : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler, IPointerClickHandler
        {
            public MapBoard board;

            public void OnBeginDrag(PointerEventData eventData) { board.OnBeginDrag(eventData); }
            public void OnDrag(PointerEventData eventData) { board.OnDrag(eventData); }
            public void OnEndDrag(PointerEventData eventData) { board.OnEndDrag(eventData); }
            public void OnScroll(PointerEventData eventData) { board.OnScroll(eventData); }
            public void OnPointerClick(PointerEventData eventData) { board.OnPointerClick(eventData); }
        }
    }
}
