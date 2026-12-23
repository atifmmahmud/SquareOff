using KickOff.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KickOff.UI
{
    /// <summary>
    /// Draws a <see cref="HudModel"/> with uGUI, built from code so the scene stays untouched.
    /// Portrait: score and turn on top, message and buttons below. Landscape: the same two
    /// panels at the left and right edges, clear of the pitch. No animation.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        // docs/art/STYLE.md palette.
        private static readonly Color Ink = new Color32(0x1c, 0x1c, 0x1c, 0xff);
        private static readonly Color Paper = new Color32(0xfa, 0xfa, 0xf8, 0xff);
        private static readonly Color Gold = new Color32(0xf5, 0x9e, 0x0b, 0xff);
        private static readonly Color HomeColour = new Color32(0xf5, 0x9e, 0x0b, 0xff);
        private static readonly Color AwayColour = new Color32(0x38, 0xbd, 0xf8, 0xff);
        private static readonly Color Panel = new Color(0x1c / 255f, 0x1c / 255f, 0x1c / 255f, 0.9f);
        private static readonly Color Disabled = new Color32(0x6b, 0x6b, 0x66, 0xff);

        // Sizes are in reference units (1920 x 1080). At 360 x 640 the scale is about one third,
        // so 48 reads as 16 px.
        private const int Body = 48;
        private const int Big = 72;
        private const float ButtonHeight = 120f;

        private HudModel _model;
        private Canvas _canvas;
        private TMP_FontAsset _regular;
        private TMP_FontAsset _semiBold;
        private RectTransform _info;
        private RectTransform _actions;
        private Image _turnShape;
        private TMP_Text _homeScore;
        private TMP_Text _awayScore;
        private TMP_Text _turn;
        private TMP_Text _whose;
        private TMP_Text _message;
        private TMP_Text _result;
        private GameObject _finishRow;
        private GameObject _confirmRow;
        private GameObject _startRow;
        private GameObject _backRow;
        private Image _startShape;
        private TMP_Text _startPrompt;
        private Button _finish;
        private TMP_Text _finishLabel;
        private TMP_Text _prompt;
        private Vector2Int _screenSize;
        private GameObject _messageRow;
        private TMP_Text _reminder;
        private GameObject _hintDismiss;

        public static HudView Create(HudModel model)
        {
            var view = new GameObject("HUD").AddComponent<HudView>();
            view.Build(model);
            return view;
        }

        /// <summary>True if a press at this screen position lands on the HUD, so the pitch must ignore it.</summary>
        public bool IsOverHud(Vector2 screenPosition)
        {
            // The only things on this canvas are the two panels and what they hold, and the overlay
            // canvas has no camera, so a rectangle test gives the answer a raycast did, with no
            // per-move garbage (WebGL).
            return RectTransformUtility.RectangleContainsScreenPoint(_info, screenPosition, null)
                || RectTransformUtility.RectangleContainsScreenPoint(_actions, screenPosition, null);
        }

        private void OnDestroy()
        {
            if (_model != null)
                _model.Changed -= Render;
        }

        private void Update()
        {
            // The side width depends on the size, not only the aspect, so any change re-lays out.
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size != _screenSize)
            {
                _screenSize = size;
                float aspect = size.y > 0 ? size.x / (float)size.y : 1f;
                ApplyLayout(aspect >= 1.6f);
            }
        }

        private void Build(HudModel model)
        {
            _model = model;
            _regular = Resources.Load<TMP_FontAsset>("Fonts/IBMPlexSans-Regular SDF");
            _semiBold = Resources.Load<TMP_FontAsset>("Fonts/IBMPlexSans-SemiBold SDF");

            EnsureEventSystem();

            var canvasObject = new GameObject("Canvas");
            canvasObject.transform.SetParent(transform, false);
            var canvas = _canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            _info = NewPanel(canvasObject.transform, "Info");
            BuildInfo(_info);
            _actions = NewPanel(canvasObject.transform, "Actions");
            BuildActions(_actions);

            _model.Changed += Render;
            _screenSize = Vector2Int.zero;
            Update();
            Render();
        }

        private void BuildInfo(RectTransform panel)
        {
            RectTransform scoreRow = NewRow(panel, "Score", 150f);
            _homeScore = NewScoreColumn(scoreRow, "Home", circle: true, HomeColour);
            NewText(scoreRow, "Dash", Big, _regular, TextAlignmentOptions.Center, 40f).text = "\u2013";
            _awayScore = NewScoreColumn(scoreRow, "Away", circle: false, AwayColour);
            // The turn counter and the Help button share a row, so Help costs no height at 360 px.
            RectTransform turnRow = NewRow(panel, "TurnRow", 96f);
            _turn = NewText(turnRow, "Turn", Body, _regular, TextAlignmentOptions.Center);
            _turn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button help = NewButton(turnRow, "Help", HudModel.HelpLabel, out _);
            help.onClick.AddListener(_model.PressHelp);
            SmallButton(help, 216f);

            RectTransform whoseRow = NewRow(panel, "Whose", 72f);
            _turnShape = NewShape(whoseRow, circle: true, HomeColour, 48f);
            _whose = NewText(whoseRow, "WhoseText", Body, _semiBold, TextAlignmentOptions.Left, 420f);
        }

        // Team shape and name over the goals, so a team is never told by colour alone.
        private TMP_Text NewScoreColumn(Transform parent, string team, bool circle, Color colour)
        {
            RectTransform column = NewColumn(parent, team + "Column");
            column.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            column.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            RectTransform nameRow = NewRow(column, "Name", 56f);
            NewShape(nameRow, circle, colour, 44f);
            TMP_Text label = NewText(nameRow, "Label", Body - 8, _semiBold, TextAlignmentOptions.Left);
            label.text = team;
            label.enableAutoSizing = true;
            label.fontSizeMin = 28f;
            label.fontSizeMax = Body - 8;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return NewText(column, "Goals", Big, _semiBold, TextAlignmentOptions.Center);
        }

        private void BuildActions(RectTransform panel)
        {
            _result = NewText(panel, "Result", Big, _semiBold, TextAlignmentOptions.Center);
            RectTransform messageRow = NewRow(panel, "MessageRow", 0f);
            _messageRow = messageRow.gameObject;
            _message = NewText(messageRow, "Message", Body, _regular, TextAlignmentOptions.Center);
            _message.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button gotIt = NewButton(messageRow, "Got It", HudModel.HintDismissLabel, out _);
            gotIt.onClick.AddListener(_model.DismissHint);
            SmallButton(gotIt, 216f);
            _hintDismiss = gotIt.gameObject;

            // Below the message, never in place of it. Smaller than body text but still 16 px at 360 wide.
            _reminder = NewText(panel, "Reminder", Body, _regular, TextAlignmentOptions.Center);
            _reminder.color = Gold;

            RectTransform startHolder = NewColumn(panel, "StartRow");
            _startRow = startHolder.gameObject;
            RectTransform startWho = NewRow(startHolder, "StartWho", 72f);
            _startShape = NewShape(startWho, circle: true, HomeColour, 48f);
            _startPrompt = NewText(startWho, "StartPrompt", Body, _semiBold, TextAlignmentOptions.Left, 420f);
            NewButton(startHolder, "Start Turn", HudModel.StartLabel, out _).onClick.AddListener(_model.PressStart);

            RectTransform finishHolder = NewRow(panel, "FinishRow", ButtonHeight);
            _finishRow = finishHolder.gameObject;
            _finish = NewButton(finishHolder, "Finish Turn", HudModel.FinishLabel, out _finishLabel);
            _finish.onClick.AddListener(_model.PressFinish);

            RectTransform backHolder = NewRow(panel, "BackRow", ButtonHeight);
            _backRow = backHolder.gameObject;
            NewButton(backHolder, "Back To Menu", HudModel.BackToMenuLabel, out _).onClick.AddListener(_model.PressBackToMenu);

            RectTransform confirmHolder = NewColumn(panel, "ConfirmRow");
            _confirmRow = confirmHolder.gameObject;
            _prompt = NewText(confirmHolder, "Prompt", Body, _semiBold, TextAlignmentOptions.Center);
            RectTransform buttons = NewRow(confirmHolder, "Buttons", ButtonHeight);
            NewButton(buttons, "Confirm", HudModel.ConfirmLabel, out _).onClick.AddListener(_model.Confirm);
            NewButton(buttons, "Cancel", HudModel.CancelLabel, out _).onClick.AddListener(_model.Cancel);
        }

        private void Render()
        {
            _homeScore.text = _model.HomeScore.ToString();
            _awayScore.text = _model.AwayScore.ToString();
            _turn.text = _model.TurnText;
            _whose.text = _model.WhoseTurnText;
            _turnShape.transform.parent.gameObject.SetActive(!_model.IsMatchOver);
            SetShape(_turnShape, _model.TeamToPlay == Team.Home);

            SetOrHide(_result, _model.ResultText);
            _message.text = _model.MessageText;
            _messageRow.SetActive(_model.MessageText.Length > 0);
            _hintDismiss.SetActive(_model.HintVisible);
            SetOrHide(_reminder, _model.ReminderText);

            _startRow.SetActive(_model.StartVisible);
            _startPrompt.text = _model.StartPrompt;
            SetShape(_startShape, _model.TeamToPlay == Team.Home);
            _confirmRow.SetActive(_model.IsConfirming && !_model.StartVisible);
            _finishRow.SetActive(!_model.IsConfirming && !_model.StartVisible && !_model.BackToMenuVisible);
            _backRow.SetActive(_model.BackToMenuVisible);
            _prompt.text = _model.ConfirmPrompt;
            _finish.interactable = _model.FinishEnabled;
            _finishLabel.text = HudModel.FinishLabel;
        }

        private void SetShape(Image shape, bool home)
        {
            Sprite sprite = home ? CircleSprite : SquareSprite;
            shape.sprite = sprite;
            shape.transform.parent.GetComponent<Image>().sprite = sprite;
            shape.color = home ? HomeColour : AwayColour;
        }

        // A shorter, fixed-width button for beside text: 96 reference units is 32 px at 360 px wide.
        private static void SmallButton(Button button, float width)
        {
            var element = button.GetComponent<LayoutElement>();
            element.minHeight = 96f;
            element.preferredWidth = width;
            element.minWidth = width;
            element.flexibleWidth = 0f;
        }

        private static void SetOrHide(TMP_Text text, string value)
        {
            text.text = value;
            text.gameObject.SetActive(value.Length > 0);
        }

        private void ApplyLayout(bool landscape)
        {
            if (landscape)
            {
                float width = HudLayout.SideWidth(Screen.width, Screen.height);
                SetPanel(_info, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), width);
                SetPanel(_actions, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), width);
            }
            else
            {
                SetPanel(_info, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), 0f);
                SetPanel(_actions, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), 0f);
            }
        }


        private static void SetPanel(RectTransform panel, Vector2 min, Vector2 max, Vector2 pivot, float width)
        {
            panel.anchorMin = min;
            panel.anchorMax = max;
            panel.pivot = pivot;
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(width, 0f);
        }

        internal static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
                return;

            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            // The project uses the Input System only, so the standalone module would read nothing.
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private RectTransform NewPanel(Transform parent, string name)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            panel.SetParent(parent, false);
            panel.GetComponent<Image>().color = Panel;
            UiSkin.ApplyPanel(panel.GetComponent<Image>());
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 24, 24);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return panel;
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

        private static RectTransform NewColumn(Transform parent, string name)
        {
            var column = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            column.SetParent(parent, false);
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return column;
        }

        private TMP_Text NewText(
            Transform parent, string name, int size, TMP_FontAsset font, TextAlignmentOptions align, float width = 0f)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.fontSize = size;
            text.color = Paper;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            if (width > 0f)
            {
                var element = text.gameObject.AddComponent<LayoutElement>();
                element.preferredWidth = width;
                element.flexibleWidth = 0f;
            }

            return text;
        }

        // A team shape is a small ink-edged icon, so a team is never told by colour alone.
        private Image NewShape(Transform parent, bool circle, Color colour, float size)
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
            return fill;
        }

        private Button NewButton(Transform parent, string name, string label, out TMP_Text labelText)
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

            labelText = NewText(go.transform, "Label", Body, _semiBold, TextAlignmentOptions.Center);
            labelText.color = Ink;
            labelText.text = label;
            var rect = labelText.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return button;
        }

        internal static Sprite ShapeSprite(bool circle) => circle ? CircleSprite : SquareSprite;

        private static Sprite _circle;
        private static Sprite _square;

        private static Sprite CircleSprite => _circle != null ? _circle : (_circle = MakeShape(circle: true));

        private static Sprite SquareSprite => _square != null ? _square : (_square = MakeShape(circle: false));

        // White, anti-aliased, 64 px: a circle or a rounded square like the piece shapes.
        private static Sprite MakeShape(bool circle)
        {
            const int size = 64;
            const float half = size / 2f;
            const float corner = 12f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half);
                    float dy = Mathf.Abs(y + 0.5f - half);
                    float distance;
                    if (circle)
                    {
                        distance = Mathf.Sqrt(dx * dx + dy * dy) - (half - 1f);
                    }
                    else
                    {
                        float qx = dx - (half - 1f - corner);
                        float qy = dy - (half - 1f - corner);
                        float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                        distance = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - corner;
                    }

                    byte alpha = (byte)(Mathf.Clamp01(0.5f - distance) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
