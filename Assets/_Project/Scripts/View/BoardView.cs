using System;
using System.Collections.Generic;
using KickOff.Core;
using TMPro;
using UnityEngine;

namespace KickOff.View
{
    /// <summary>
    /// Draws the pitch, the pieces, the ball, the highlights, the aim marker and the power bar. It only reads the state, and
    /// is told which cells to mark. Sprites come from Resources and sorting orders from docs/art/STYLE.md.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private const int PitchOrder = 0;
        private const int LineOrder = 10;
        private const int HoverOrder = 15;
        private const int DestinationOrder = 20;
        private const int PieceOrder = 30;
        private const int SelectionOrder = 40;
        private const int BadgeOrder = 45;
        private const int BadgeMarkOrder = 46;
        private const int BallOrder = 50;
        private const int HoverMarkOrder = 55;
        private const int CueOrder = 58;
        private const int AimOutlineOrder = 60;
        private const int AimOrder = 61;
        private const int AimIllegalOrder = 62;
        private const int PowerBackOrder = 70;
        private const int PowerFillOrder = 71;
        private const int PowerTickOrder = 72;
        private const int PowerLabelBackOrder = 73;
        private const int PowerLabelOrder = 74;
        private const float LineWidth = 0.04f;

        // The power bar. Its length is the ceiling, so a stronger kicker has a longer bar.
        private const float PowerCellWidth = 0.22f;
        private const float PowerHeight = 0.16f;
        private const float PowerOffset = 0.62f;
        private const float PowerEdge = 0.03f;
        private const int PowerBandStripes = 3;
        private const float PowerCapHeight = 0.05f;
        private const float PowerLabelSize = 3.2f;
        private const float PowerLabelHeight = 0.34f;
        private const float PowerLabelOffset = 0.22f;
        private const float PowerLabelPad = 0.1f;

        // The aim marker, in units from the carrier's centre: it starts at the edge of the token.
        private const float AimStart = 0.44f;
        private const float AimTip = 0.85f;
        private const float AimShaftWidth = 0.08f;
        private const float AimTipSide = 0.18f;
        private const float AimOutline = 0.03f;
        private const float AimIllegalScale = 0.7f;

        // The corner badges, in units from the piece's centre. Both sit inside the token's corners, clear of the carried ball.
        private const float BadgeSize = 0.3f;
        private const float BadgeInset = 0.3f;
        private const float HoverMarkScale = 0.9f;
        private const float DestinationHoverScale = 1.3f;

        private static readonly Color Ink = new Color32(0x1c, 0x1c, 0x1c, 0xff);
        private static readonly Color Paper = new Color32(0xfa, 0xfa, 0xf8, 0xff);

        // Paper at about 35% (alpha 90 of 255).
        private static readonly Color Chalk = new Color32(0xfa, 0xfa, 0xf8, 90);

        private static readonly Color Invalid = new Color32(0xf8, 0x71, 0x71, 0xff);

        // Paper at 30%, over the cell under a desktop pointer.
        private static readonly Color HoverChalk = new Color32(0xfa, 0xfa, 0xf8, 77);

        // Multiplied into a piece that has used its move.
        private static readonly Color MovedTint = new Color(0.5f, 0.5f, 0.5f, 1f);

        private readonly List<SpriteRenderer> _destinations = new List<SpriteRenderer>();
        private SpriteRenderer _selection;
        private SpriteRenderer[] _pieces;
        private readonly Vector2[] _layoutPieces = new Vector2[MatchState.PieceCount];
        private Vector2 _layoutBall;
        private BoardAnimation _animation;
        private SpriteRenderer _ball;
        private readonly BallBlink _blink = new BallBlink();
        private Transform _aim;
        private readonly List<SpriteRenderer> _aimFill = new List<SpriteRenderer>();
        private SpriteRenderer _aimIllegal;
        private Transform _power;
        private SpriteRenderer _powerBack;
        private SpriteRenderer _powerFill;
        private SpriteRenderer[] _powerBand;
        private SpriteRenderer _powerCap;
        private SpriteRenderer _powerLabelBack;
        private TextMeshPro _powerLabel;
        private readonly List<SpriteRenderer> _powerTicks = new List<SpriteRenderer>();
        private string _powerLabelText;
        private SpriteRenderer _hoverFill;
        private SpriteRenderer _hoverMark;
        private HoverKind _hoverKind;
        private SpriteRenderer _cue;
        private int _cuePiece = -1;
        private float _cueShake;
        private GameObject[] _doneBadges;
        private GameObject _carrierBadge;
        private int _carrierIndex = -1;

        /// <summary>
        /// Puts everything where the state says it is, at once, and ends any animation. Call again
        /// after the state changes. See <see cref="Transition"/> for the animated version.
        /// </summary>
        public void Show(MatchState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            Animation.Settle();
            Apply(state);
            ClearCue();
            Render();
        }

        /// <summary>
        /// Shows the new state, which is already final, and slides what moved from where it was.
        /// Cosmetic: a running animation is finished first, so the view always rests exactly on the
        /// layout of the state. Nothing waits for it.
        /// </summary>
        /// <param name="ballPath">The cells a kick sent the ball through, or null for any other change.</param>
        public void Transition(MatchState state, IReadOnlyList<Cell> ballPath = null)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            bool hadLayout = _pieces != null;
            var oldPieces = new Vector2[MatchState.PieceCount];
            if (hadLayout)
                Array.Copy(_layoutPieces, oldPieces, oldPieces.Length);
            Vector2 oldBall = hadLayout ? _layoutBall : default;

            Animation.Settle();
            Apply(state);
            // A change of state ends any cue for the old one.
            ClearCue();
            if (hadLayout && !Animation.ReducedMotion)
            {
                var points = new List<AnimPoint>();
                float[] pieceSeconds = new float[MatchState.PieceCount];
                for (int i = 0; i < MatchState.PieceCount; i++)
                {
                    float cells = Vector2.Distance(oldPieces[i], _layoutPieces[i]);
                    pieceSeconds[i] = BoardAnimation.PieceDuration(cells);
                    points.Clear();
                    points.Add(ToPoint(oldPieces[i]));
                    points.Add(ToPoint(_layoutPieces[i]));
                    Animation.Start(i, points, pieceSeconds[i]);
                }

                points.Clear();
                points.Add(ToPoint(oldBall));
                if (ballPath != null)
                {
                    foreach (Cell cell in ballPath)
                        points.Add(ToPoint(BoardLayout.CellToWorld(cell)));
                }

                points.Add(ToPoint(_layoutBall));
                float seconds = BoardAnimation.BallDuration(BoardAnimation.PathLength(points));
                // A ball that rides with a moving carrier keeps the carrier's pace.
                int carrier = state.BallCarrier == null ? -1 : IndexOf(state.BallCarrier);
                if (ballPath == null && carrier >= 0 && Animation.IsAnimatingTarget(carrier))
                    seconds = pieceSeconds[carrier];
                Animation.Start(BallTarget, points, seconds);
            }

            Render();
        }

        /// <summary>Moves the animation on. Call once a frame; it costs nothing when nothing moves.</summary>
        public void Tick(float seconds)
        {
            if (!Animation.IsAnimating)
                return;

            Animation.Advance(seconds);
            Render();
        }

        /// <summary>Finishes any animation now, leaving everything on its final cell.</summary>
        public void Settle()
        {
            Animation.Settle();
            if (_pieces != null)
            {
                ClearCue();
                Render();
            }
        }

        /// <summary>
        /// Pulses the ball while <paramref name="kickAvailable"/> is true, to say a kick can be made.
        /// Cosmetic. Call once a frame with unscaled time. The ball rests at full strength otherwise.
        /// </summary>
        public void TickBlink(bool kickAvailable, float seconds)
        {
            if (_pieces == null)
                return;

            _blink.ReducedMotion = Animation.ReducedMotion;
            _blink.SetActive(kickAvailable);
            _blink.Tick(seconds);
            _ball.color = new Color(1f, 1f, 1f, _blink.Alpha);
            float scale = _blink.Scale;
            _ball.transform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>True while anything is sliding.</summary>
        public bool IsAnimating => Animation.IsAnimating;

        /// <summary>Instant moves for players who ask for less motion. Off by default.</summary>
        public bool ReducedMotion
        {
            get => Animation.ReducedMotion;
            set
            {
                Animation.ReducedMotion = value;
                if (value)
                    Settle();
            }
        }

        private BoardAnimation Animation => _animation ??= new BoardAnimation(BallTarget + 1);

        /// <summary>The index the view uses for a piece: its team's block of five, then its slot.</summary>
        public static int IndexOf(Piece piece) =>
            piece == null ? -1 : (int)piece.Team * MatchState.PiecesPerTeam + piece.Slot;

        private static int BallTarget => MatchState.PieceCount;

        private static AnimPoint ToPoint(Vector2 v) => new AnimPoint(v.x, v.y);

        // Sets the sprites and records where everything belongs. Moves no transforms.
        private void Apply(MatchState state)
        {
            if (_pieces == null)
                Create();

            PieceMark[] marks = PieceMarks.Compute(state);
            _carrierIndex = -1;
            for (int i = 0; i < MatchState.PieceCount; i++)
            {
                Piece piece = state.Pieces[i];
                SpriteRenderer view = _pieces[i];
                view.name = $"{piece.Team} {piece.Slot}";
                view.sprite = LoadSprite(PieceSpriteName(piece));
                // Dimmed and given a check badge: the badge is the cue that does not rely on grey.
                view.color = marks[i].Done ? MovedTint : Color.white;
                _doneBadges[i].SetActive(marks[i].Done);
                if (marks[i].CarriesBall)
                    _carrierIndex = i;
                _layoutPieces[i] = BoardLayout.CellToWorld(piece.Cell);
            }

            _carrierBadge.SetActive(_carrierIndex >= 0);

            _layoutBall = BoardLayout.BallPosition(state);
        }

        // Puts every transform where the animation says, or on its layout position at rest.
        private void Render()
        {
            for (int i = 0; i < MatchState.PieceCount; i++)
            {
                Vector2 at = Position(i, _layoutPieces[i]);
                // The badges ride on the piece. The cue shake moves the piece and its badges together.
                if (i == _cuePiece)
                    at.x += _cueShake;
                _pieces[i].transform.localPosition = at;
                _doneBadges[i].transform.localPosition = at + new Vector2(-BadgeInset, -BadgeInset);
                if (i == _carrierIndex)
                    _carrierBadge.transform.localPosition = at + new Vector2(-BadgeInset, BadgeInset);
            }

            _ball.transform.localPosition = Position(BallTarget, _layoutBall);
        }

        /// <summary>
        /// Draws the hover under a desktop pointer: a light fill on the cell, plus a mark by what a press
        /// would do (faded corner brackets for a piece to pick up, a larger dot for a destination).
        /// Shapes, not only brightness. Pass <see cref="HoverKind.None"/> for none.
        /// </summary>
        public void ShowHover(Cell? cell, HoverKind kind)
        {
            if (_pieces == null)
                throw new InvalidOperationException("Show a state before a hover.");

            bool shown = cell.HasValue && kind != HoverKind.None;
            _hoverFill.gameObject.SetActive(shown);
            bool marked = shown && (kind == HoverKind.Piece || kind == HoverKind.Destination);
            _hoverMark.gameObject.SetActive(marked);
            if (!shown)
            {
                _hoverKind = HoverKind.None;
                return;
            }

            Vector2 at = BoardLayout.CellToWorld(cell.Value);
            _hoverFill.transform.localPosition = at;
            _hoverMark.transform.localPosition = at;
            if (marked && kind != _hoverKind)
            {
                bool piece = kind == HoverKind.Piece;
                _hoverMark.sprite = LoadSprite(piece ? "spr_highlight_selected" : "spr_highlight_valid");
                _hoverMark.color = piece ? new Color(1f, 1f, 1f, 0.6f) : Color.white;
                float scale = piece ? HoverMarkScale : DestinationHoverScale;
                _hoverMark.transform.localScale = new Vector3(scale, scale, 1f);
            }

            _hoverKind = kind;
        }

        /// <summary>
        /// Draws the cue for a press that did nothing: the invalid cross on the cell, faded by
        /// <paramref name="alpha"/>, and a sideways shake of one piece. Cosmetic. Any state change ends it.
        /// </summary>
        /// <param name="cell">Null for no cue.</param>
        /// <param name="pieceIndex">The piece to shake (see <see cref="IndexOf"/>), or -1 for none.</param>
        /// <param name="shake">Sideways offset in cells.</param>
        /// <param name="alpha">0 to 1.</param>
        public void ShowCue(Cell? cell, int pieceIndex, float shake, float alpha)
        {
            if (_pieces == null)
                throw new InvalidOperationException("Show a state before a cue.");

            _cue.gameObject.SetActive(cell.HasValue && alpha > 0f);
            if (cell.HasValue)
            {
                _cue.transform.localPosition = BoardLayout.CellToWorld(cell.Value);
                _cue.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            }

            int shaken = cell.HasValue ? pieceIndex : -1;
            if (shaken != _cuePiece || !Mathf.Approximately(shake, _cueShake))
            {
                _cuePiece = shaken;
                _cueShake = shaken >= 0 ? shake : 0f;
                Render();
            }
        }

        private void ClearCue()
        {
            _cue.gameObject.SetActive(false);
            _cuePiece = -1;
            _cueShake = 0f;
        }

        private Vector2 Position(int target, Vector2 rest) =>
            Animation.TryGetPosition(target, out AnimPoint p) ? new Vector2(p.X, p.Y) : rest;

        /// <summary>Marks the selected cell and the cells it may go to. Call after <see cref="Show"/>.</summary>
        /// <param name="selected">Null for no selection.</param>
        /// <param name="destinations">The cells to dot, as Core gave them.</param>
        public void ShowSelection(Cell? selected, IReadOnlyList<Cell> destinations)
        {
            if (destinations == null)
                throw new ArgumentNullException(nameof(destinations));
            if (_pieces == null)
                throw new InvalidOperationException("Show a state before a selection.");

            _selection.gameObject.SetActive(selected.HasValue);
            if (selected.HasValue)
                _selection.transform.localPosition = BoardLayout.CellToWorld(selected.Value);

            while (_destinations.Count < destinations.Count)
            {
                _destinations.Add(CreateSprite(
                    "Destination", LoadSprite("spr_highlight_valid"), DestinationOrder, Vector2.zero));
            }

            for (int i = 0; i < _destinations.Count; i++)
            {
                bool used = i < destinations.Count;
                _destinations[i].gameObject.SetActive(used);
                if (used)
                    _destinations[i].transform.localPosition = BoardLayout.CellToWorld(destinations[i]);
            }
        }

        /// <summary>Draws the aim marker pointing out from a cell. Call after <see cref="Show"/>.</summary>
        /// <param name="carrier">Null for no marker.</param>
        /// <param name="direction">0 toward row 8, 64 toward column f, clockwise (RULES.md 5.1).</param>
        /// <param name="illegal">
        /// True if the kick would not be allowed: the arrow turns red and a cross, which does
        /// not rely on colour, covers the carrier.
        /// </param>
        public void ShowAim(Cell? carrier, byte direction, bool illegal = false)
        {
            if (_pieces == null)
                throw new InvalidOperationException("Show a state before an aim.");

            _aim.gameObject.SetActive(carrier.HasValue);
            _aimIllegal.gameObject.SetActive(carrier.HasValue && illegal);
            if (!carrier.HasValue)
                return;

            _aim.localPosition = BoardLayout.CellToWorld(carrier.Value);
            _aimIllegal.transform.localPosition = _aim.localPosition;
            foreach (SpriteRenderer part in _aimFill)
                part.color = illegal ? Invalid : Paper;
            // Unity turns anticlockwise about z.
            _aim.localRotation = Quaternion.Euler(0f, 0f, -direction * 360f / 256f);
        }

        /// <summary>
        /// Draws the power bar by the carrier, on the side the aim points away from unless
        /// that is off the pitch. Call after <see cref="Show"/>.
        /// </summary>
        /// <param name="carrier">Null for no bar.</param>
        /// <param name="direction">The aim, as for <see cref="ShowAim"/>.</param>
        /// <param name="bar">What to show: its length is the ceiling, with cell marks, a top band and a label.</param>
        public void ShowPower(Cell? carrier, byte direction, PowerBarModel bar)
        {
            if (_pieces == null)
                throw new InvalidOperationException("Show a state before a power bar.");

            _power.gameObject.SetActive(carrier.HasValue && bar != null);
            if (!carrier.HasValue || bar == null)
                return;

            int ceilingCells = bar.CeilingCells;
            float width = ceilingCells * PowerCellWidth;
            Vector2 centre = BoardLayout.CellToWorld(carrier.Value);
            bool aimsDown = direction > 64 && direction < 192;
            bool above = carrier.Value.Row == 1 || (aimsDown && carrier.Value.Row < Cell.Rows);
            float side = above ? 1f : -1f;

            // The label changes only when the bar crosses a cell, so the text is rebuilt then, not every frame.
            if (bar.Label != _powerLabelText)
            {
                _powerLabelText = bar.Label;
                _powerLabel.text = bar.Label;
                _powerLabel.ForceMeshUpdate();
            }

            float labelWidth = _powerLabel.preferredWidth + 2f * PowerLabelPad;
            float halfWidth = Mathf.Max(width, labelWidth) / 2f;
            float limit = Mathf.Max(0f, BoardLayout.Width / 2f - halfWidth - PowerEdge);
            _power.localPosition = new Vector2(
                Mathf.Clamp(centre.x, -limit, limit), centre.y + side * PowerOffset);

            _powerBack.transform.localScale =
                new Vector3(width + 2f * PowerEdge, PowerHeight + 2f * PowerEdge, 1f);

            float filled = Mathf.Clamp(bar.FillCells, 0f, ceilingCells) * PowerCellWidth;
            _powerFill.transform.localPosition = new Vector2((filled - width) / 2f, 0f);
            _powerFill.transform.localScale = new Vector3(filled, PowerHeight, 1f);

            // One mark between each pair of cells.
            while (_powerTicks.Count < bar.TickCount)
                _powerTicks.Add(CreatePowerPart("Mark", PowerTickOrder, Ink));

            for (int i = 0; i < _powerTicks.Count; i++)
            {
                bool used = i < bar.TickCount;
                _powerTicks[i].gameObject.SetActive(used);
                if (!used)
                    continue;

                _powerTicks[i].transform.localPosition = new Vector2(bar.TickCell(i) * PowerCellWidth - width / 2f, 0f);
                _powerTicks[i].transform.localScale = new Vector3(PowerEdge, PowerHeight, 1f);
            }

            // The top band: stripes across the last cell and a cap above it. Shape, not colour. Decoration only.
            float bandStart = bar.TopBandStartCell * PowerCellWidth - width / 2f;
            float bandWidth = (bar.TopBandEndCell - bar.TopBandStartCell) * PowerCellWidth;
            for (int i = 0; i < _powerBand.Length; i++)
            {
                float t = (i + 1f) / (_powerBand.Length + 1f);
                _powerBand[i].transform.localPosition = new Vector2(bandStart + bandWidth * t, 0f);
                _powerBand[i].transform.localScale = new Vector3(PowerEdge, PowerHeight, 1f);
            }

            _powerCap.transform.localPosition = new Vector2(
                bandStart + bandWidth / 2f, side * (PowerHeight / 2f + PowerEdge + PowerCapHeight / 2f));
            _powerCap.transform.localScale = new Vector3(bandWidth + 2f * PowerEdge, PowerCapHeight, 1f);

            // The label sits on the far side of the bar from the carrier.
            _powerLabelBack.transform.localPosition = new Vector2(
                0f, side * (PowerHeight / 2f + PowerEdge + PowerLabelOffset));
            _powerLabelBack.transform.localScale =
                new Vector3(labelWidth, PowerLabelHeight, 1f);
            _powerLabel.transform.localPosition = _powerLabelBack.transform.localPosition;
        }

        private void CreatePower()
        {
            _power = new GameObject("Power").transform;
            _power.SetParent(transform, false);
            _powerBack = CreatePowerPart("Back", PowerBackOrder, Ink);
            _powerFill = CreatePowerPart("Fill", PowerFillOrder, Paper);

            _powerBand = new SpriteRenderer[PowerBandStripes];
            for (int i = 0; i < _powerBand.Length; i++)
                _powerBand[i] = CreatePowerPart("Band", PowerTickOrder, Ink);

            _powerCap = CreatePowerPart("BandCap", PowerTickOrder, Paper);
            _powerLabelBack = CreatePowerPart("LabelBack", PowerLabelBackOrder, Ink);

            var text = new GameObject("Label");
            text.transform.SetParent(_power, false);
            _powerLabel = text.AddComponent<TextMeshPro>();
            var font = Resources.Load<TMP_FontAsset>("Fonts/IBMPlexSans-SemiBold SDF");
            if (font != null)
                _powerLabel.font = font;
            _powerLabel.fontSize = PowerLabelSize;
            _powerLabel.alignment = TextAlignmentOptions.Center;
            _powerLabel.enableWordWrapping = false;
            _powerLabel.color = Paper;
            _powerLabel.rectTransform.sizeDelta = new Vector2(6f, PowerLabelHeight);
            _powerLabel.GetComponent<MeshRenderer>().sortingOrder = PowerLabelOrder;

            _power.gameObject.SetActive(false);
        }

        private SpriteRenderer CreatePowerPart(string objectName, int order, Color colour)
        {
            SpriteRenderer part = CreateSprite(objectName, LoadSprite("spr_square"), order, Vector2.zero);
            part.transform.SetParent(_power, false);
            part.color = colour;
            return part;
        }

        private void Create()
        {
            CreatePitch();
            CreateLines();

            _pieces = new SpriteRenderer[MatchState.PieceCount];
            for (int i = 0; i < _pieces.Length; i++)
                _pieces[i] = CreateSprite("Piece", null, PieceOrder, Vector2.zero);

            CreateBadges();
            _ball = CreateSprite("Ball", LoadSprite("spr_ball"), BallOrder, Vector2.zero);
            _selection = CreateSprite(
                "Selection", LoadSprite("spr_highlight_selected"), SelectionOrder, Vector2.zero);
            _selection.gameObject.SetActive(false);
            CreateAim();
            CreatePower();
            CreateHoverAndCue();
        }

        private void CreateHoverAndCue()
        {
            _hoverFill = CreateSprite("Hover", LoadSprite("spr_square"), HoverOrder, Vector2.zero);
            _hoverFill.color = HoverChalk;
            _hoverFill.gameObject.SetActive(false);
            _hoverMark = CreateSprite("Hover mark", LoadSprite("spr_highlight_valid"), HoverMarkOrder, Vector2.zero);
            _hoverMark.gameObject.SetActive(false);
            _cue = CreateSprite("Cue", LoadSprite("spr_highlight_invalid"), CueOrder, Vector2.zero);
            _cue.gameObject.SetActive(false);
        }

        // Two corner badges, drawn from plain squares so they need no art. Done: an ink diamond with a
        // paper check. Ball carrier: a paper diamond with an ink edge and dot. Neither is the goalkeeper's ring.
        private void CreateBadges()
        {
            Sprite square = LoadSprite("spr_square");
            _doneBadges = new GameObject[MatchState.PieceCount];
            for (int i = 0; i < _doneBadges.Length; i++)
            {
                Transform badge = NewBadge("Done");
                _doneBadges[i] = badge.gameObject;
                AddBadgePart(badge, square, BadgeOrder, Vector2.zero, new Vector2(BadgeSize, BadgeSize), 45f, Ink);
                AddBadgePart(badge, square, BadgeMarkOrder, new Vector2(-0.045f, -0.015f), new Vector2(0.10f, 0.035f), -45f, Paper);
                AddBadgePart(badge, square, BadgeMarkOrder, new Vector2(0.05f, 0.01f), new Vector2(0.17f, 0.035f), 45f, Paper);
                badge.gameObject.SetActive(false);
            }

            Transform carrier = NewBadge("Ball carrier");
            _carrierBadge = carrier.gameObject;
            AddBadgePart(carrier, square, BadgeOrder, Vector2.zero, new Vector2(BadgeSize, BadgeSize), 45f, Ink);
            AddBadgePart(carrier, square, BadgeMarkOrder, Vector2.zero, new Vector2(BadgeSize - 0.07f, BadgeSize - 0.07f), 45f, Paper);
            AddBadgePart(carrier, square, BadgeMarkOrder + 1, Vector2.zero, new Vector2(0.09f, 0.09f), 45f, Ink);
            carrier.gameObject.SetActive(false);
        }

        private Transform NewBadge(string badgeName)
        {
            var badge = new GameObject(badgeName).transform;
            badge.SetParent(transform, false);
            return badge;
        }

        private void AddBadgePart(
            Transform badge, Sprite square, int order, Vector2 centre, Vector2 size, float angle, Color colour)
        {
            SpriteRenderer part = CreateSprite("Part", square, order, centre);
            part.transform.SetParent(badge, false);
            part.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            part.transform.localScale = new Vector3(size.x, size.y, 1f);
            part.color = colour;
        }

        // A paper arrow with an ink edge, pointing up until ShowAim turns it.
        private void CreateAim()
        {
            _aim = new GameObject("Aim").transform;
            _aim.SetParent(transform, false);

            Sprite square = LoadSprite("spr_square");
            var shaftCentre = new Vector2(0f, (AimStart + AimTip) / 2f);
            var shaft = new Vector2(AimShaftWidth, AimTip - AimStart);
            var edge = new Vector2(2f * AimOutline, 2f * AimOutline);
            var tip = new Vector2(AimTipSide, AimTipSide);

            CreateAimPart("Shaft edge", square, AimOutlineOrder, shaftCentre, shaft + edge, 0f, Ink);
            CreateAimPart("Tip edge", square, AimOutlineOrder, new Vector2(0f, AimTip), tip + edge, 45f, Ink);
            CreateAimPart("Shaft", square, AimOrder, shaftCentre, shaft, 0f, Paper);
            CreateAimPart("Tip", square, AimOrder, new Vector2(0f, AimTip), tip, 45f, Paper);
            _aim.gameObject.SetActive(false);

            _aimIllegal = CreateSprite(
                "Aim illegal", LoadSprite("spr_highlight_invalid"), AimIllegalOrder, Vector2.zero);
            _aimIllegal.transform.localScale = new Vector3(AimIllegalScale, AimIllegalScale, 1f);
            _aimIllegal.gameObject.SetActive(false);
        }

        private void CreateAimPart(
            string objectName, Sprite square, int order, Vector2 centre, Vector2 size, float angle, Color colour)
        {
            SpriteRenderer part = CreateSprite(objectName, square, order, centre);
            part.transform.SetParent(_aim, false);
            part.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            part.transform.localScale = new Vector3(size.x, size.y, 1f);
            part.color = colour;
            if (order == AimOrder)
                _aimFill.Add(part);
        }

        private void CreatePitch()
        {
            Sprite even = LoadSprite("spr_pitch_a");
            Sprite odd = LoadSprite("spr_pitch_b");
            Sprite homeGoal = LoadSprite("spr_goal_home");
            Sprite awayGoal = LoadSprite("spr_goal_away");

            for (byte i = 0; i < Cell.Count; i++)
            {
                Cell cell = Cell.FromByte(i);
                Team? goal = Board.GoalOwner(cell);
                Sprite sprite;
                if (goal.HasValue)
                    sprite = goal.Value == Team.Home ? homeGoal : awayGoal;
                else
                    sprite = (cell.Column + cell.Row - 1) % 2 == 0 ? even : odd;

                CreateSprite(cell.ToString(), sprite, PitchOrder, BoardLayout.CellToWorld(cell));
            }
        }

        // The halfway line and the outline of each goal zone.
        private void CreateLines()
        {
            Sprite square = LoadSprite("spr_square");
            CreateLine(square, Vector2.zero, new Vector2(BoardLayout.Width, LineWidth));
            CreateGoalZone(square, Team.Home);
            CreateGoalZone(square, Team.Away);
        }

        private void CreateGoalZone(Sprite square, Team team)
        {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (byte i = 0; i < Cell.Count; i++)
            {
                Cell cell = Cell.FromByte(i);
                if (!Board.IsInGoalZone(team, cell))
                    continue;

                Vector2 centre = BoardLayout.CellToWorld(cell);
                min = Vector2.Min(min, centre - Vector2.one / 2f);
                max = Vector2.Max(max, centre + Vector2.one / 2f);
            }

            // Three sides: the fourth is the end of the pitch. The sides stop short of the
            // front line so the see-through chalk does not overlap at the corners.
            float front = team == Team.Home ? max.y : min.y;
            float end = team == Team.Home ? min.y : max.y;
            float toEnd = Mathf.Sign(end - front);
            float sideLength = Mathf.Abs(end - front) - LineWidth / 2f;
            float sideY = end - toEnd * sideLength / 2f;

            CreateLine(square, new Vector2((min.x + max.x) / 2f, front), new Vector2(max.x - min.x + LineWidth, LineWidth));
            CreateLine(square, new Vector2(min.x, sideY), new Vector2(LineWidth, sideLength));
            CreateLine(square, new Vector2(max.x, sideY), new Vector2(LineWidth, sideLength));
        }

        private void CreateLine(Sprite square, Vector2 centre, Vector2 size)
        {
            SpriteRenderer line = CreateSprite("Line", square, LineOrder, centre);
            line.color = Chalk;
            line.transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        private SpriteRenderer CreateSprite(string objectName, Sprite sprite, int order, Vector2 position)
        {
            var view = new GameObject(objectName).AddComponent<SpriteRenderer>();
            view.transform.SetParent(transform, false);
            view.transform.localPosition = position;
            view.sprite = sprite;
            view.sortingOrder = order;
            return view;
        }

        private static string PieceSpriteName(Piece piece)
        {
            string name = piece.Team == Team.Home ? "spr_piece_home" : "spr_piece_away";
            return piece.IsGoalkeeper ? name + "_keeper" : name;
        }

        private static Sprite LoadSprite(string spriteName)
        {
            var sprite = Resources.Load<Sprite>("Placeholder/" + spriteName);
            if (sprite == null)
                throw new InvalidOperationException($"Missing sprite: Resources/Placeholder/{spriteName}.");

            return sprite;
        }
    }
}
