using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KickOff.UI
{
    /// <summary>
    /// Draws a <see cref="MenuModel"/> with uGUI, built from code. A full-screen ink panel over
    /// everything, so nothing under it can be pressed. Content is a centred column at most 900
    /// reference units wide, so it holds from 360 px portrait to 1920 x 1080.
    /// </summary>
    public sealed class MenuView : MonoBehaviour
    {
        // docs/art/STYLE.md palette.
        private static readonly Color Ink = new Color32(0x1c, 0x1c, 0x1c, 0xff);
        private static readonly Color Paper = new Color32(0xfa, 0xfa, 0xf8, 0xff);
        private static readonly Color Gold = new Color32(0xf5, 0x9e, 0x0b, 0xff);
        private static readonly Color Muted = new Color32(0xc9, 0xc9, 0xc4, 0xff);
        private static readonly Color Disabled = new Color32(0x6b, 0x6b, 0x66, 0xff);

        // Reference units (1920 x 1080); 48 reads as 16 px at 360 px width.
        private const int Body = 48;
        private const int TitleSize = 144;
        private const float ButtonHeight = 120f;
        private const float ColumnWidth = 900f;
        private const float DiagramHeight = 260f;

        private MenuModel _model;
        private TMP_FontAsset _regular;
        private TMP_FontAsset _semiBold;
        private GameObject _menu;
        private GameObject _howTo;
        private ScrollRect _scroll;
        private TMP_Text _heading;
        private TMP_Text _body;
        private TMP_Text _counter;
        private RectTransform _diagram;
        private Button _back;
        private Button _next;
        private readonly System.Collections.Generic.List<RectTransform> _columns = new System.Collections.Generic.List<RectTransform>();
        // Help pages follow HudLayout sizes (smaller type, 16 px and 44 px floors), reapplied when the screen changes.
        private readonly System.Collections.Generic.List<System.Action<float, float>> _helpMetrics = new System.Collections.Generic.List<System.Action<float, float>>();
        private RectTransform _helpColumn;
        private Vector2Int _screenSize;

        public static MenuView Create(MenuModel model)
        {
            var view = new GameObject("Menu").AddComponent<MenuView>();
            view.Build(model);
            return view;
        }

        // Keeps each column inside the screen at narrow widths (48 reference units of margin a side).
        private void Update()
        {
            foreach (RectTransform column in _columns)
            {
                var parent = column.parent as RectTransform;
                float width = parent != null ? Mathf.Min(ColumnWidth, parent.rect.width - 96f) : ColumnWidth;
                if (width > 0f && !Mathf.Approximately(column.sizeDelta.x, width))
                    column.sizeDelta = new Vector2(width, column.sizeDelta.y);
            }

            var size = new Vector2Int(Screen.width, Screen.height);
            if (size != _screenSize)
            {
                _screenSize = size;
                foreach (System.Action<float, float> apply in _helpMetrics)
                    apply(size.x, size.y);
                if (_helpColumn != null)
                {
                    // Top and bottom margin, never under the safe area at the top.
                    float margin = Mathf.Max(48f, HudLayout.TopInset(size.x, size.y, Screen.safeArea.yMax) + HudLayout.Padding(size.x, size.y));
                    _helpColumn.sizeDelta = new Vector2(_helpColumn.sizeDelta.x, -2f * margin);
                }
            }
        }

        private void OnDestroy()
        {
            if (_model != null)
                _model.Changed -= Render;
        }

        private void Build(MenuModel model)
        {
            _model = model;
            _regular = Resources.Load<TMP_FontAsset>("Fonts/IBMPlexSans-Regular SDF");
            _semiBold = Resources.Load<TMP_FontAsset>("Fonts/IBMPlexSans-SemiBold SDF");
            HudView.EnsureEventSystem();

            var canvasObject = new GameObject("Canvas");
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            _menu = NewScreen(canvasObject.transform, "MenuScreen");
            BuildMenu(NewColumn(_menu.transform, 24f));
            _howTo = NewScreen(canvasObject.transform, "HowToPlayScreen");
            BuildHowTo(_howTo.GetComponent<RectTransform>());

            _model.Changed += Render;
            Render();
        }

        private void BuildMenu(RectTransform column)
        {
            TMP_Text title = NewText(column, "Title", TitleSize, _semiBold, TextAlignmentOptions.Center, Gold);
            title.text = MenuModel.Title;
            TMP_Text tagline = NewText(column, "Tagline", Body, _regular, TextAlignmentOptions.Center, Muted);
            tagline.text = MenuModel.Tagline;
            NewSpacer(column, 48f);

            NewButton(column, "Play local", MenuModel.PlayLocalLabel, _model.PlayLocalEnabled)
                .onClick.AddListener(_model.PressPlayLocal);
            NewButton(column, "Play online", MenuModel.PlayOnlineLabel, _model.PlayOnlineEnabled)
                .onClick.AddListener(_model.PressPlayOnline);
            TMP_Text note = NewText(column, "OnlineNote", Body, _regular, TextAlignmentOptions.Center, Muted);
            note.text = MenuModel.PlayOnlineNote;
            NewButton(column, "How to play", MenuModel.HowToPlayLabel, true)
                .onClick.AddListener(_model.PressHowToPlay);
        }

        private void BuildHowTo(RectTransform screen)
        {
            RectTransform column = NewColumn(screen, 24f, fitHeight: false);
            column.anchorMin = new Vector2(0.5f, 0f);
            column.anchorMax = new Vector2(0.5f, 1f);
            column.sizeDelta = new Vector2(ColumnWidth, -96f);
            _helpColumn = column;
            _heading = NewText(column, "Heading", 40, _semiBold, TextAlignmentOptions.Left, Gold);
            HelpSize(_heading, 1.35f, 22f);

            // The picture: a fixed-height holder that HelpDiagrams fills, centred on it.
            var diagram = new GameObject("Diagram", typeof(RectTransform), typeof(LayoutElement));
            diagram.transform.SetParent(column, false);
            diagram.GetComponent<LayoutElement>().minHeight = DiagramHeight;
            diagram.GetComponent<LayoutElement>().preferredHeight = DiagramHeight;
            _diagram = diagram.GetComponent<RectTransform>();

            var scrollObject = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
            scrollObject.transform.SetParent(column, false);
            scrollObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _scroll = scrollObject.GetComponent<ScrollRect>();

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image))
                .GetComponent<RectTransform>();
            viewport.SetParent(scrollObject.transform, false);
            Stretch(viewport);
            // Transparent but present, so a drag that starts on the gaps still scrolls.
            viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            var content = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter))
                .GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(8, 8, 8, 8);

            _body = NewText(content, "Body", Body, _regular, TextAlignmentOptions.TopLeft, Paper);
            HelpSize(_body, 1f, 0f);

            _scroll.viewport = viewport;
            _scroll.content = content;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 60f;

            _counter = NewText(column, "PageCounter", Body, _regular, TextAlignmentOptions.Center, Muted);
            HelpSize(_counter, 0.85f, 0f);

            var row = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(column, false);
            var rowLayout = row.GetComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 16f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = false;
            LayoutElement rowElement = row.GetComponent<LayoutElement>();
            _helpMetrics.Add((w, h) => rowElement.minHeight = HudLayout.ButtonHeight(w, h));
            _back = NewButton(row.transform, "Back", HelpModel.BackLabel, true, help: true);
            _back.onClick.AddListener(_model.Help.Back);
            NewButton(row.transform, "Close", HelpModel.CloseLabel, true, help: true).onClick.AddListener(_model.PressBack);
            _next = NewButton(row.transform, "Next", HelpModel.NextLabel, true, help: true);
            _next.onClick.AddListener(_model.Help.Next);
        }

        // Help type follows HudLayout: smaller on a desktop, never under 16 px. The heading is a step above body.
        private void HelpSize(TMP_Text text, float factor, float desktopFloor)
        {
            _helpMetrics.Add((w, h) =>
                text.fontSize = Mathf.Max(desktopFloor, HudLayout.BodySize(w, h) * factor,
                    HudLayout.MinBodyPixels / HudLayout.ScaleFactor(w, h)));
        }

        private void Render()
        {
            // Play local leaves its button selected, so Space or Enter would press it again on return.
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            _menu.SetActive(_model.MenuVisible);
            _howTo.SetActive(_model.HowToPlayVisible);
            if (!_model.HowToPlayVisible)
                return;

            // The guide is up (from the menu, or over a match): redraw the current page.
            HelpModel help = _model.Help;
            _heading.text = help.Page.Title;
            _body.text = help.Page.Body;
            _counter.text = help.PageCounter;
            // A greyed-out Back or Next is paired with the page counter, so it is not colour alone.
            _back.interactable = help.CanBack;
            _next.interactable = help.CanNext;
            HelpDiagrams.Build(_diagram, help.Page.Diagram, _regular);
            _scroll.verticalNormalizedPosition = 1f;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static GameObject NewScreen(Transform parent, string name)
        {
            var screen = new GameObject(name, typeof(RectTransform), typeof(Image));
            screen.transform.SetParent(parent, false);
            Stretch(screen.GetComponent<RectTransform>());
            screen.GetComponent<Image>().color = Ink;
            return screen;
        }

        // A centred column, at most ColumnWidth wide, with 48 units of margin at narrow widths.
        private RectTransform NewColumn(Transform parent, float spacing, bool fitHeight = true)
        {
            var column = new GameObject("Column", typeof(RectTransform)).GetComponent<RectTransform>();
            column.SetParent(parent, false);
            column.anchorMin = column.anchorMax = column.pivot = new Vector2(0.5f, 0.5f);
            column.sizeDelta = new Vector2(ColumnWidth, 0f);
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            if (fitHeight)
                column.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _columns.Add(column);
            return column;
        }

        private static void NewSpacer(Transform parent, float height)
        {
            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(parent, false);
            spacer.GetComponent<LayoutElement>().minHeight = height;
        }

        private TMP_Text NewText(
            Transform parent, string name, int size, TMP_FontAsset font, TextAlignmentOptions align, Color colour)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.fontSize = size;
            text.color = colour;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private Button NewButton(Transform parent, string name, string label, bool enabled, bool help = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = Color.white;
            var element = go.AddComponent<LayoutElement>();
            element.minHeight = ButtonHeight;
            element.flexibleWidth = 1f;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colours = button.colors;
            colours.normalColor = Gold;
            colours.highlightedColor = Paper;
            colours.pressedColor = Paper;
            colours.selectedColor = Gold;
            colours.disabledColor = Disabled;
            colours.fadeDuration = 0f;
            button.colors = colours;
            UiSkin.ApplyButton(button, image);
            button.interactable = enabled;

            TMP_Text text = NewText(go.transform, "Label", Body, _semiBold, TextAlignmentOptions.Center, Ink);
            text.text = label;
            // A disabled button is never colour-only: grey fill with paper text, plus the note under it.
            if (!enabled)
                text.color = Paper;
            Stretch(text.rectTransform);
            if (help)
            {
                // Help buttons are smaller and squarer than the menu's: 44 px tall at least, 16 px label.
                _helpMetrics.Add((w, h) =>
                {
                    element.minHeight = HudLayout.ButtonHeight(w, h);
                    text.fontSize = HudLayout.BodySize(w, h);
                    UiSkin.SetCornerScale(image, HudLayout.CornerMultiplier(w, h, HudLayout.ButtonCornerPixels));
                });
            }

            return button;
        }
    }
}
