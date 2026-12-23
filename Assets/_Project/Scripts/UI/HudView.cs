using System;
using System.Collections.Generic;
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
    /// Three boxes: the score and turn (Info), the Finish Turn button (Actions), and one small
    /// Notice box at the top that holds every message and prompt (goal and turnover banner, hint,
    /// pass reminder, start prompt, finish confirm). The Notice box is sized to its text and sits
    /// below the safe area: under the score in portrait, in the left strip in landscape, so it covers
    /// as little pitch as possible. All sizes come from <see cref="HudLayout"/>. No animation.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        // docs/art/STYLE.md palette.
        private static readonly Color Paper = new Color32(0xfa, 0xfa, 0xf8, 0xff);
        private static readonly Color Gold = new Color32(0xf5, 0x9e, 0x0b, 0xff);
        private static readonly Color Ink = new Color32(0x1c, 0x1c, 0x1c, 0xff);
        private static readonly Color HomeColour = new Color32(0xf5, 0x9e, 0x0b, 0xff);
        private static readonly Color AwayColour = new Color32(0x38, 0xbd, 0xf8, 0xff);
        private static readonly Color Panel = new Color(0x1c / 255f, 0x1c / 255f, 0x1c / 255f, 0.88f);
        private static readonly Color Disabled = new Color32(0x6b, 0x6b, 0x66, 0xff);

        private HudModel _model;
        private Canvas _canvas;
        private TMP_FontAsset _regular;
        private TMP_FontAsset _semiBold;
        private RectTransform _info;
        private RectTransform _actions;
        private RectTransform _notice;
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
        private bool _landscape;
        private float _infoHeight = -1f;

        // Everything whose size depends on the screen registers here and is reapplied when it changes.
        private readonly List<Action<float, float>> _metrics = new List<Action<float, float>>();

        public static HudView Create(HudModel model)
        {
            var view = new GameObject("HUD").AddComponent<HudView>();
            view.Build(model);
            return view;
        }

        /// <summary>True if a press at this screen position lands on the HUD, so the pitch must ignore it.</summary>
        public bool IsOverHud(Vector2 screenPosition)
        {
            // The only things on this canvas are the boxes and what they hold, and the overlay
            // canvas has no camera, so a rectangle test gives the answer a raycast did, with no
            // per-move garbage (WebGL).
            return RectTransformUtility.RectangleContainsScreenPoint(_info, screenPosition, null)
                || (_actions.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(_actions, screenPosition, null))
                || (_notice.gameObject.activeSelf
                    && RectTransformUtility.RectangleContainsScreenPoint(_notice, screenPosition, null));
        }

        private void OnDestroy()
        {
            if (_model != null)
                _model.Changed -= Render;
        }

        private void Update()
        {
            // The side width and every size depend on the screen size, not only the aspect.
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size != _screenSize)
            {
                _screenSize = size;
                _landscape = HudLayout.IsLandscape(size.x, size.y);
                foreach (Action<float, float> apply in _metrics)
                    apply(size.x, size.y);
                ApplyLayout();
            }
        }

        // In portrait the Notice box hangs under the score box, whose height the layout sets.
        private void LateUpdate()
        {
            if (_landscape || _notice == null)
                return;

            float height = _info.rect.height;
            if (!Mathf.Approximately(height, _infoHeight))
            {
                _infoHeight = height;
                PlaceNotice();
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
            _notice = NewPanel(canvasObject.transform, "Notice");
            BuildNotice(_notice);

            _model.Changed += Render;
            _screenSize = Vector2Int.zero;
            Update();
            Render();
        }

        private void BuildInfo(RectTransform panel)
        {
            RectTransform scoreRow = NewRow(panel, "Score");
            _homeScore = NewScoreColumn(scoreRow, "Home", circle: true, HomeColour);
            TMP_Text dash = NewText(scoreRow, "Dash", TextKind.Score, _regular, TextAlignmentOptions.Center);
            dash.text = "\u2013";
            _awayScore = NewScoreColumn(scoreRow, "Away", circle: false, AwayColour);
            // The turn counter and the Help button share a row, so Help costs no height at 360 px.
            RectTransform turnRow = NewRow(panel, "TurnRow");
            _turn = NewText(turnRow, "Turn", TextKind.Body, _regular, TextAlignmentOptions.Center);
            _turn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button help = NewButton(turnRow, "Help", HudModel.HelpLabel, out _);
            help.onClick.AddListener(_model.PressHelp);
            SmallButton(help);

            RectTransform whoseRow = NewRow(panel, "Whose");
            _turnShape = NewShape(whoseRow, circle: true, HomeColour);
            _whose = NewText(whoseRow, "WhoseText", TextKind.Body, _regular, TextAlignmentOptions.Left);
        }

        // Team shape and name over the goals, so a team is never told by colour alone.
        private TMP_Text NewScoreColumn(Transform parent, string team, bool circle, Color colour)
        {
            RectTransform column = NewColumn(parent, team + "Column");
            column.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            column.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            RectTransform nameRow = NewRow(column, "Name");
            NewShape(nameRow, circle, colour);
            TMP_Text label = NewText(nameRow, "Label", TextKind.Body, _semiBold, TextAlignmentOptions.Left);
            label.text = team;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return NewText(column, "Goals", TextKind.Score, _semiBold, TextAlignmentOptions.Center);
        }

        private void BuildActions(RectTransform panel)
        {
            RectTransform finishHolder = NewRow(panel, "FinishRow");
            _finishRow = finishHolder.gameObject;
            _finish = NewButton(finishHolder, "Finish Turn", HudModel.FinishLabel, out _finishLabel);
            _finish.onClick.AddListener(_model.PressFinish);

            RectTransform backHolder = NewRow(panel, "BackRow");
            _backRow = backHolder.gameObject;
            NewButton(backHolder, "Back To Menu", HudModel.BackToMenuLabel, out _).onClick.AddListener(_model.PressBackToMenu);
        }

        // Every message and prompt, one box, top of the screen. Priority is unchanged: the model decides
        // what is visible; this only stacks it.
        private void BuildNotice(RectTransform panel)
        {
            _result = NewText(panel, "Result", TextKind.Body, _semiBold, TextAlignmentOptions.Center);
            RectTransform messageRow = NewRow(panel, "MessageRow");
            _messageRow = messageRow.gameObject;
            _message = NewText(messageRow, "Message", TextKind.Body, _regular, TextAlignmentOptions.Left);
            _message.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button gotIt = NewButton(messageRow, "Got It", HudModel.HintDismissLabel, out _);
            gotIt.onClick.AddListener(_model.DismissHint);
            SmallButton(gotIt);
            _hintDismiss = gotIt.gameObject;

            // Below the message, never in place of it.
            _reminder = NewText(panel, "Reminder", TextKind.Body, _regular, TextAlignmentOptions.Left);
            _reminder.color = Gold;

            RectTransform startHolder = NewColumn(panel, "StartRow");
            _startRow = startHolder.gameObject;
            RectTransform startWho = NewRow(startHolder, "StartWho");
            _startShape = NewShape(startWho, circle: true, HomeColour);
            _startPrompt = NewText(startWho, "StartPrompt", TextKind.Body, _regular, TextAlignmentOptions.Left);
            NewButton(startHolder, "Start Turn", HudModel.StartLabel, out _).onClick.AddListener(_model.PressStart);

            RectTransform confirmHolder = NewColumn(panel, "ConfirmRow");
            _confirmRow = confirmHolder.gameObject;
            _prompt = NewText(confirmHolder, "Prompt", TextKind.Body, _regular, TextAlignmentOptions.Left);
            RectTransform buttons = NewRow(confirmHolder, "Buttons");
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

            // The box shows only while something in it does, and never covers the pitch for nothing.
            _actions.gameObject.SetActive(_finishRow.activeSelf || _backRow.activeSelf);
            _notice.gameObject.SetActive(
                _result.gameObject.activeSelf || _messageRow.activeSelf || _reminder.gameObject.activeSelf
                || _startRow.activeSelf || _confirmRow.activeSelf);
        }

        private void SetShape(Image shape, bool home)
        {
            Sprite sprite = home ? CircleSprite : SquareSprite;
            shape.sprite = sprite;
            shape.transform.parent.GetComponent<Image>().sprite = sprite;
            shape.color = home ? HomeColour : AwayColour;
        }

        // A fixed-width button for beside text. Same height as any button, so it is still 44 px at 360 wide.
        private void SmallButton(Button button)
        {
            var element = button.GetComponent<LayoutElement>();
            element.flexibleWidth = 0f;
            _metrics.Add((w, h) =>
            {
                float width = Mathf.Max(140f, 2.5f * HudLayout.ButtonHeight(w, h));
                element.preferredWidth = width;
                element.minWidth = width;
            });
        }

        private static void SetOrHide(TMP_Text text, string value)
        {
            text.text = value;
            text.gameObject.SetActive(value.Length > 0);
        }

        private void ApplyLayout()
        {
            float w = Screen.width;
            float h = Screen.height;
            float inset = HudLayout.TopInset(w, h, Screen.safeArea.yMax);
            if (_landscape)
            {
                float width = HudLayout.SideWidth(w, h);
                SetPanel(_info, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), width);
                SetPanel(_actions, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), width);
            }
            else
            {
                SetPanel(_info, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), 0f);
                _info.anchoredPosition = new Vector2(0f, -inset);
                SetPanel(_actions, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), 0f);
            }

            _infoHeight = -1f;
            PlaceNotice();
        }

        // Landscape: top of the left strip, beside the pitch. Portrait: top centre, just under the score box.
        private void PlaceNotice()
        {
            float w = Screen.width;
            float h = Screen.height;
            float margin = HudLayout.Padding(w, h);
            float inset = HudLayout.TopInset(w, h, Screen.safeArea.yMax);
            float width = HudLayout.NoticeWidth(w, h);
            if (_landscape)
            {
                _notice.anchorMin = _notice.anchorMax = _notice.pivot = new Vector2(0f, 1f);
                _notice.anchoredPosition = new Vector2(margin, -(inset + margin));
            }
            else
            {
                _notice.anchorMin = _notice.anchorMax = new Vector2(0.5f, 1f);
                _notice.pivot = new Vector2(0.5f, 1f);
                _notice.anchoredPosition = new Vector2(0f, -(inset + Mathf.Max(0f, _info.rect.height) + margin * 0.5f));
            }

            _notice.sizeDelta = new Vector2(width, 0f);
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
            var image = panel.GetComponent<Image>();
            image.color = Panel;
            image.raycastTarget = true;
            UiSkin.ApplyPanel(image);
            if (image.sprite != null)
                image.color = new Color(1f, 1f, 1f, 0.94f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _metrics.Add((w, h) =>
            {
                float pad = HudLayout.Padding(w, h);
                layout.padding = new RectOffset(Mathf.RoundToInt(pad), Mathf.RoundToInt(pad), Mathf.RoundToInt(pad * 0.75f), Mathf.RoundToInt(pad * 0.75f));
                layout.spacing = pad * 0.5f;
                UiSkin.SetCornerScale(image, HudLayout.CornerMultiplier(w, h, HudLayout.PanelCornerPixels));
            });
            return panel;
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
            _metrics.Add((w, h) => layout.spacing = HudLayout.Padding(w, h));
            return row;
        }

        private RectTransform NewColumn(Transform parent, string name)
        {
            var column = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            column.SetParent(parent, false);
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            _metrics.Add((w, h) => layout.spacing = HudLayout.Padding(w, h) * 0.5f);
            return column;
        }

        private enum TextKind { Body, Score }

        private TMP_Text NewText(Transform parent, string name, TextKind kind, TMP_FontAsset font, TextAlignmentOptions align)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.color = Paper;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            _metrics.Add((w, h) =>
                text.fontSize = kind == TextKind.Score ? HudLayout.ScoreSize(w, h) : HudLayout.BodySize(w, h));
            return text;
        }

        // A team shape is a small icon, so a team is never told by colour alone.
        private Image NewShape(Transform parent, bool circle, Color colour)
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
            return fill;
        }

        private Button NewButton(Transform parent, string name, string label, out TMP_Text labelText)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = Color.white;
            var element = go.AddComponent<LayoutElement>();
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

            labelText = NewText(go.transform, "Label", TextKind.Body, _semiBold, TextAlignmentOptions.Center);
            labelText.color = Ink;
            labelText.text = label;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            var rect = labelText.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _metrics.Add((w, h) =>
            {
                element.minHeight = HudLayout.ButtonHeight(w, h);
                UiSkin.SetCornerScale(image, HudLayout.CornerMultiplier(w, h, HudLayout.ButtonCornerPixels));
            });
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
            const float corner = 8f;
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
