using System;
using System.Collections.Generic;
using KickOff.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KickOff.UI
{
    /// <summary>
    /// Draws a <see cref="ContestPopupModel"/> with uGUI, built from code. A small card at the top
    /// of the screen, below the safe area: portrait over the score box (the pitch stays clear),
    /// landscape in the right-hand strip beside the pitch. Each side is one line (shape, name, role
    /// and stat, percent). The card is only a skip target. It has its own canvas above the HUD.
    /// </summary>
    public sealed class ContestPopupView : MonoBehaviour
    {
        // docs/art/STYLE.md palette.
        private static readonly Color Paper = new Color32(0xfa, 0xfa, 0xf8, 0xff);
        private static readonly Color HomeColour = new Color32(0xf5, 0x9e, 0x0b, 0xff);
        private static readonly Color AwayColour = new Color32(0x38, 0xbd, 0xf8, 0xff);
        private static readonly Color Panel = new Color(0x1c / 255f, 0x1c / 255f, 0x1c / 255f, 0.92f);

        private ContestPopupModel _model;
        private TMP_FontAsset _regular;
        private TMP_FontAsset _semiBold;
        private RectTransform _panel;
        private TMP_Text _title;
        private TMP_Text _count;
        private TMP_Text _result;
        private RectTransform _homeSegment;
        private RectTransform _awaySegment;
        private SideRow _home;
        private SideRow _away;
        private Vector2Int _screenSize;
        private readonly List<Action<float, float>> _metrics = new List<Action<float, float>>();

        private struct SideRow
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
            // A rectangle test on the card: the overlay canvas has no camera, and this runs on every
            // mouse move, so it must not allocate (WebGL).
            return _model.IsVisible
                && RectTransformUtility.RectangleContainsScreenPoint(_panel, screenPosition, null);
        }

        private void OnDestroy()
        {
            if (_model != null)
                _model.Changed -= Render;
        }

        private void Update()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size != _screenSize)
            {
                _screenSize = size;
                foreach (Action<float, float> apply in _metrics)
                    apply(size.x, size.y);
                ApplyLayout();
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
            var panelImage = _panel.GetComponent<Image>();
            panelImage.color = Panel;
            UiSkin.ApplyPanel(panelImage);
            if (panelImage.sprite != null)
                panelImage.color = new Color(1f, 1f, 1f, 0.97f);
            var layout = _panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            _panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _metrics.Add((w, h) =>
            {
                float pad = HudLayout.Padding(w, h);
                layout.padding = new RectOffset(
                    Mathf.RoundToInt(pad), Mathf.RoundToInt(pad), Mathf.RoundToInt(pad * 0.75f), Mathf.RoundToInt(pad * 0.75f));
                layout.spacing = pad * 0.4f;
                UiSkin.SetCornerScale(panelImage, HudLayout.CornerMultiplier(w, h, HudLayout.PanelCornerPixels));
            });

            RectTransform titleRow = NewRow(_panel, "TitleRow");
            _title = NewText(titleRow, "Title", TextSize.Body, _semiBold, TextAlignmentOptions.Left);
            _title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _count = NewText(titleRow, "Count", TextSize.Detail, _regular, TextAlignmentOptions.Right);

            _home = BuildSide(_panel, "Home", circle: true, HomeColour);
            _away = BuildSide(_panel, "Away", circle: false, AwayColour);

            BuildBar(_panel);

            // The winner replaces nothing: it joins the card as one wrapping line, only after the odds.
            _result = NewText(_panel, "Result", TextSize.Body, _semiBold, TextAlignmentOptions.Center);

            _model.Changed += Render;
            _screenSize = Vector2Int.zero;
            Update();
            Render();
        }

        // Team shape, name, role and stat, and percent on one line, so the side is never told by colour alone.
        // In a narrow strip the stat wraps under the name rather than shrinking below 16 px.
        private SideRow BuildSide(Transform parent, string team, bool circle, Color colour)
        {
            RectTransform row = NewRow(parent, team + "Row");
            NewShape(row, circle, colour);
            var side = new SideRow { Name = NewText(row, "Label", TextSize.Body, _semiBold, TextAlignmentOptions.Left) };
            side.Name.textWrappingMode = TextWrappingModes.NoWrap;
            side.Stat = NewText(row, "Stat", TextSize.Detail, _regular, TextAlignmentOptions.Left);
            side.Stat.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            side.Percent = NewText(row, "Percent", TextSize.Body, _semiBold, TextAlignmentOptions.Right);
            side.Percent.textWrappingMode = TextWrappingModes.NoWrap;
            return side;
        }

        // Two segments that share the bar by anchors, so the divider can move smoothly.
        private void BuildBar(Transform parent)
        {
            var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            bar.SetParent(parent, false);
            bar.GetComponent<Image>().color = Paper;
            bar.GetComponent<Image>().raycastTarget = false;
            var element = bar.gameObject.AddComponent<LayoutElement>();
            _metrics.Add((w, h) => element.minHeight = Mathf.Max(14f, 6f / HudLayout.ScaleFactor(w, h)));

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
            segment.offsetMin = new Vector2(0f, 3f);
            segment.offsetMax = new Vector2(0f, -3f);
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

        private static void Draw(SideRow row, ContestSideText side)
        {
            row.Name.text = side.Name;
            row.Percent.text = $"{side.Percent}%";
            row.Stat.text = $"{side.Role}, {side.Stat}";
        }

        // Top of the screen, below the safe area, off the pitch. Portrait: top centre over the score box,
        // which is not needed while a contest plays. Landscape: top of the right strip, beside the pitch.
        private void ApplyLayout()
        {
            float w = Screen.width;
            float h = Screen.height;
            float margin = HudLayout.Padding(w, h);
            float inset = HudLayout.TopInset(w, h, Screen.safeArea.yMax);
            if (HudLayout.IsLandscape(w, h))
            {
                _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(1f, 1f);
                _panel.anchoredPosition = new Vector2(-margin, -(inset + margin));
            }
            else
            {
                _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 1f);
                _panel.pivot = new Vector2(0.5f, 1f);
                _panel.anchoredPosition = new Vector2(0f, -(inset + margin * 0.5f));
            }

            _panel.sizeDelta = new Vector2(HudLayout.NoticeWidth(w, h), 0f);
        }

        private RectTransform NewRow(Transform parent, string name)
        {
            var row = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            _metrics.Add((w, h) => layout.spacing = HudLayout.Padding(w, h) * 0.6f);
            return row;
        }

        // Body size or the secondary size; both keep the 16 px floor.
        private enum TextSize { Body, Detail }

        private TMP_Text NewText(Transform parent, string name, TextSize size, TMP_FontAsset font, TextAlignmentOptions align)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.color = Paper;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            _metrics.Add((w, h) =>
                text.fontSize = size == TextSize.Detail ? HudLayout.DetailSize(w, h) : HudLayout.BodySize(w, h));
            return text;
        }

        private void NewShape(Transform parent, bool circle, Color colour)
        {
            var holder = new GameObject("Shape", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            holder.SetParent(parent, false);
            var edge = holder.GetComponent<Image>();
            edge.sprite = circle ? CircleSprite : SquareSprite;
            edge.color = Paper;
            edge.raycastTarget = false;
            var element = holder.gameObject.AddComponent<LayoutElement>();
            _metrics.Add((w, h) => element.preferredWidth = element.preferredHeight = HudLayout.BodySize(w, h) * 0.8f);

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
