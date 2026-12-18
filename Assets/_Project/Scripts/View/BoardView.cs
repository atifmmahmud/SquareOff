using System;
using KickOff.Core;
using UnityEngine;

namespace KickOff.View
{
    /// <summary>
    /// Draws the pitch, the pieces and the ball from a <see cref="MatchState"/>. It only reads
    /// the state. Sprites come from Resources and sorting orders from docs/art/STYLE.md.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private const int PitchOrder = 0;
        private const int LineOrder = 10;
        private const int PieceOrder = 30;
        private const int BallOrder = 50;
        private const float LineWidth = 0.04f;

        // Paper at 18%.
        private static readonly Color Chalk = new Color32(0xfa, 0xfa, 0xf8, 46);

        private SpriteRenderer[] _pieces;
        private SpriteRenderer _ball;

        /// <summary>Puts everything where the state says it is. Call again after the state changes.</summary>
        public void Show(MatchState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            if (_pieces == null)
                Create();

            for (int i = 0; i < MatchState.PieceCount; i++)
            {
                Piece piece = state.Pieces[i];
                SpriteRenderer view = _pieces[i];
                view.name = $"{piece.Team} {piece.Slot}";
                view.sprite = LoadSprite(PieceSpriteName(piece));
                view.transform.localPosition = BoardLayout.CellToWorld(piece.Cell);
            }

            _ball.transform.localPosition = BoardLayout.BallPosition(state);
        }

        private void Create()
        {
            CreatePitch();
            CreateLines();

            _pieces = new SpriteRenderer[MatchState.PieceCount];
            for (int i = 0; i < _pieces.Length; i++)
                _pieces[i] = CreateSprite("Piece", null, PieceOrder, Vector2.zero);

            _ball = CreateSprite("Ball", LoadSprite("spr_ball"), BallOrder, Vector2.zero);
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
