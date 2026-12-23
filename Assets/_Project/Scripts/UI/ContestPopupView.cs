using System.Collections.Generic;
using KickOff.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KickOff.UI
{
    /// <summary>
    /// Draws a <see cref="ContestPopupModel"/> with uGUI, built from code. A compact card in the
    /// upper part of the screen: the pitch and the HUD stay usable around it, and the card
    /// itself is only a skip target. It has its own canvas above the HUD.
    /// </summary>
    public sealed class ContestPopupView : MonoBehaviour
    {
        // docs/art/STYLE.md palette.
        private static readonly Color Ink = new Color32(0x1c, 0x1c, 0x1c, 0xff);
        private static readonly Color Paper = new Color32(0xfa, 0xfa, 0xf8, 0xff);
        private static readonly Color HomeColour = new Color32(0xf5, 0x9e, 0x0b, 0xff);
        private static readonly Color AwayColour = new Color32(0x38, 0xbd, 0xf8, 0xff);
        private static readonly Color Panel = new Color(0x1c / 255f, 0x1c / 255f, 0x1c / 255f, 0.95f);

        // Reference units (1920 x 1080); 48 reads as 16 px at 360 x 640.
        private const int Body = 48;
        private const int Detail = 40;
        private const float BarHeight = 28f;

        private ContestPopupModel _model;
        private TMP_FontAsset _regular;
        private TMP_FontAsset _semiBold;
        private RectTransform _panel;
        private TMP_Text _title;
        private TMP_Text _count;
        private TMP_Text _result;
        private RectTransform _homeSegment;
        private RectTransform _awaySegment;
        private SideColumn _home;
        private SideColumn _away;
        private float _aspect;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();

        private struct SideColumn
        {
            public TMP_Text Name;
            public TMP_Text Stat;
            public TMP_Text Percent;
        }

        public static ContestPopupView Create(ContestPopupModel model)
        {
            var view = new GameObject("ContestPopup").AddComponent<ContestPopupView>();
            view.Build(model);
            return view;
        }

        /// <summary>True if a press at this screen position lands on the popup card.</summary>
        public bool IsOverPopup(Vector2 screenPosition)
        {
            EventSystem events = EventSystem.current;
            if (events == null || !_model.IsVisible)
                return false;

            _hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = screenPosition }, _hits);
            foreach (RaycastResult hit in _hits)
            {
                if (hit.gameObject.transform.IsChildOf(_panel))
                    return true;
            }

            return false;
        }

        private void OnDestroy()
        {
            if (_model != null)
                _model.Changed -= Render;
        }

        private void Update()
        {
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 1f;
            if (!Mathf.Approximately(aspect, _aspect))
            {
                _aspect = aspect;
                ApplyLayout(aspect >= 1.6f);
            }
        }

        private void Build(ContestPopupModel model)
        {
            _model = model;
            _regular = Resources.Load<TMP_FontAsset>("Fonts/IBMPlexSans-Regular SDF");
            _semiBold = Resources.Load<TMP_FontAsset>("Fonts/IBMPlexSans-SemiBold SDF");

            var canvasObject = new GameObject("Canvas");
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            _panel = new GameObject("Card", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            _panel.SetParent(canvasObject.transform, false);
            _panel.GetComponent<Image>().color = Panel;
            var layout = _panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 12, 12);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            _panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform titleRow = NewRow(_panel, "TitleRow", 56f);
            _title = NewText(titleRow, "Title", Body, _semiBold, TextAlignmentOptions.Left);
            _title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _count = NewText(titleRow, "Count", Detail, _regular, TextAlignmentOptions.Right);

            RectTransform sides = NewRow(_panel, "Sides", 0f);
            _home = BuildSide(sides, "Home", circle: true, HomeColour);
            _away = BuildSide(sides, "Away", circle: false, AwayColour);

            BuildBar(_panel);

            // The winner replaces nothing: it joins the card as one wrapping line, only after the odds.
            _result = NewText(_panel, "Result", Detail, _semiBold, TextAlignmentOptions.Center);

            _model.Changed += Render;
            _aspect = 0f;
            Update();
            Render();
        }

        private SideColumn BuildSide(Transform parent, string team, bool circle, Color colour)
        {
            var column = new GameObject(team + "Column", typeof(RectTransform)).GetComponent<RectTransform>();
            column.SetParent(parent, false);
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            column.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Team shape, name and percent on one line, so the side is never told by colour alone.
            RectTransform nameRow = NewRow(column, "Name", 52f);
            NewShape(nameRow, circle, colour, 40f);
            var side = new SideColumn { Name = NewText(nameRow, "Label", Body, _semiBold, TextAlignmentOptions.Left) };
            side.Name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            side.Percent = NewText(nameRow, "Percent", Body, _semiBold, TextAlignmentOptions.Right);

            // Role and stat on their own line, sized down to fit rather than wrapping into the row above.
            side.Stat = NewText(column, "Stat", Detail, _regular, TextAlignmentOptions.Left);
            side.Stat.enableAutoSizing = true;
            side.Stat.fontSizeMin = 32f;
            side.Stat.fontSizeMax = Detail;
            side.Stat.textWrappingMode = TextWrappingModes.NoWrap;
            return side;
        }

        // Two segments that share the bar by anchors, so the divider can move smoothly.
        private void BuildBar(Transform parent)
        {
            var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            bar.SetParent(parent, false);
            bar.GetComponent<Image>().color = Paper;
            bar.GetComponent<Image>().raycastTarget = false;
            bar.gameObject.AddComponent<LayoutElement>().minHeight = BarHeight;

            _homeSegment = NewSegment(bar, "HomeSegment", HomeColour);
            _awaySegment = NewSegment(bar, "AwaySegment", AwayColour);
        }

        private static RectTransform NewSegment(Transform parent, string name, Color colour)
        {
            var segment = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            segment.SetParent(parent, false);
            var image = segment.GetComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            segment.offsetMin = new Vector2(0f, 6f);
            segment.offsetMax = new Vector2(0f, -6f);
            return segment;
        }

        private void Render()
        {
            // Hidden means inactive, so a hidden popup takes no presses.
            _panel.gameObject.SetActive(_model.IsVisible);
            if (!_model.IsVisible)
                return;

            _title.text = _model.Title;
            _count.text = _model.CountText;
            Draw(_home, _model.Home);
            Draw(_away, _model.Away);

            float split = _model.HomeBarShare;
            _homeSegment.anchorMin = Vector2.zero;
            _homeSegment.anchorMax = new Vector2(split, 1f);
            _awaySegment.anchorMin = new Vector2(split, 0f);
            _awaySegment.anchorMax = Vector2.one;

            _result.text = _model.ResultText;
            _result.gameObject.SetActive(_model.ResultText.Length > 0);
        }

        private static void Draw(SideColumn column, ContestSideText side)
        {
            column.Name.text = side.Name;
            column.Percent.text = $"{side.Percent}%";
            column.Stat.text = $"{side.Role}, {side.Stat}";
        }

        // A thin strip. Portrait: just under the HUD info panel (about the top fifth). Landscape:
        // top centre, above the side panels' vertical extent.
        private void ApplyLayout(bool landscape)
        {
            if (landscape)
            {
                _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.99f);
                _panel.pivot = new Vector2(0.5f, 1f);
                _panel.sizeDelta = new Vector2(1000f, 0f);
            }
            else
            {
                _panel.anchorMin = new Vector2(0f, 0.78f);
                _panel.anchorMax = new Vector2(1f, 0.78f);
                _panel.pivot = new Vector2(0.5f, 1f);
                _panel.sizeDelta = new Vector2(-32f, 0f);
            }

            _panel.anchoredPosition = Vector2.zero;
        }

        private static RectTransform NewRow(Transform parent, string name, float height)
        {
            var row = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().minHeight = height;
            return row;
        }

        private TMP_Text NewText(Transform parent, string name, int size, TMP_FontAsset font, TextAlignmentOptions align)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.fontSize = size;
            text.color = Paper;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static void NewShape(Transform parent, bool circle, Color colour, float size)
        {
            var holder = new GameObject("Shape", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            holder.SetParent(parent, false);
            var edge = holder.GetComponent<Image>();
            edge.sprite = circle ? CircleSprite : SquareSprite;
            edge.color = Paper;
            edge.raycastTarget = false;
            var element = holder.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = size;
            element.preferredHeight = size;

            var inner = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            inner.SetParent(holder, false);
            inner.anchorMin = new Vector2(0.12f, 0.12f);
            inner.anchorMax = new Vector2(0.88f, 0.88f);
            inner.offsetMin = inner.offsetMax = Vector2.zero;
            var fill = inner.GetComponent<Image>();
            fill.sprite = circle ? CircleSprite : SquareSprite;
            fill.color = colour;
            fill.raycastTarget = false;
        }

        // Shared with the HUD: tiny white circle and rounded square.
        private static Sprite CircleSprite => HudView.ShapeSprite(circle: true);

        private static Sprite SquareSprite => HudView.ShapeSprite(circle: false);
    }
}
