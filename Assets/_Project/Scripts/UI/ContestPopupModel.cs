using System;
using System.Collections.Generic;
using KickOff.Core;

namespace KickOff.UI
{
    /// <summary>The two steps of one contest popup.</summary>
    public enum ContestStep
    {
        /// <summary>The probability split, before the result is shown.</summary>
        Odds = 0,

        /// <summary>The winner.</summary>
        Result = 1
    }

    /// <summary>One side of the odds, ready to draw.</summary>
    public readonly struct ContestSideText
    {
        public ContestSideText(Team team, string role, string stat, int percent, bool isWinner)
        {
            Team = team;
            Role = role;
            Stat = stat;
            Percent = percent;
            IsWinner = isWinner;
        }

        public Team Team { get; }

        /// <summary>"Home" or "Away".</summary>
        public string Name => HudModel.TeamName(Team);

        /// <summary>"circle" for Home, "square" for Away (docs/art/STYLE.md), so colour is never the only cue.</summary>
        public string Shape => HudModel.ShapeName(Team);

        /// <summary>"tackler", "carrier", "interceptor", "kicker" or "keeper".</summary>
        public string Role { get; }

        /// <summary>"Strength 5" or "Save/Reach 7".</summary>
        public string Stat { get; }

        public int Percent { get; }

        public bool IsWinner { get; }
    }

    /// <summary>
    /// What the contest popup says and when it moves on (RULES.md 6.3, 7.1, 7.4). Plain C# so it
    /// is tested without a scene. It is cosmetic: it only reads <see cref="ContestResult"/>s the
    /// match has already decided, never changes the match, and never gates input. It
    /// auto-advances, and <see cref="Skip"/> moves it on at once, so it cannot become a dead end.
    /// </summary>
    public sealed class ContestPopupModel
    {
        /// <summary>How long the odds stay up if nobody taps, in seconds.</summary>
        public const float OddsSeconds = 1.8f;

        /// <summary>How long the winner stays up if nobody taps, in seconds.</summary>
        public const float ResultSeconds = 1.5f;

        /// <summary>How long the bar takes to settle on the odds, in seconds. Skipped under reduced motion.</summary>
        public const float RevealSeconds = 0.5f;

        // A stalled frame (a background tab) must not skip several popups at once.
        private const float MaxStep = 0.25f;

        private readonly Queue<ContestResult> _pending = new Queue<ContestResult>();
        private ContestResult _current;
        private int _shown;
        private int _total;
        private float _timer;
        private int _turn;
        private bool _wasOver;

        /// <summary>When true the bar does not animate. The numbers are still shown and timed the same.</summary>
        public bool ReducedMotion { get; set; }

        public bool IsVisible { get; private set; }

        public ContestStep Step { get; private set; }

        /// <summary>Contests still waiting behind the one showing.</summary>
        public int PendingCount => _pending.Count;

        public ContestResult Current => _current;

        /// <summary>Raised when anything the popup shows changed.</summary>
        public event Action Changed;

        /// <summary>"Tackle on d5".</summary>
        public string Title => IsVisible ? TitleOf(_current) : string.Empty;

        /// <summary>"1 of 2" when a kick rolled more than one contest, else empty.</summary>
        public string CountText => IsVisible && _total > 1 ? $"{_shown} of {_total}" : string.Empty;

        public ContestSideText Home => Side(Team.Home);

        public ContestSideText Away => Side(Team.Away);

        /// <summary>
        /// The whole odds as one sentence, for the screen reader and the tests:
        /// "Tackle on d5: Home Strength 5 vs Away Strength 5, Home 50% / Away 50%".
        /// </summary>
        public string OddsText => IsVisible ? OddsSentence(_current) : string.Empty;

        /// <summary>Who won, or empty during the odds step.</summary>
        public string ResultText => IsVisible && Step == ContestStep.Result ? ResultSentence(_current) : string.Empty;

        /// <summary>"Tap to skip" while there is more to show, else "Tap to dismiss".</summary>
        public string HintText => !IsVisible
            ? string.Empty
            : Step == ContestStep.Odds || _pending.Count > 0 ? "Tap to skip" : "Tap to dismiss";

        /// <summary>
        /// Where the Home segment of the bar ends, 0 to 1 from the left. Starts at half and settles
        /// on Home's share during the odds step. Under reduced motion it is Home's share at once.
        /// </summary>
        public float HomeBarShare
        {
            get
            {
                if (!IsVisible)
                    return 0.5f;

                float target = Side(Team.Home).Percent / 100f;
                if (ReducedMotion || Step == ContestStep.Result)
                    return target;

                float t = Math.Min(1f, _timer / RevealSeconds);
                float smooth = t * t * (3f - 2f * t);
                return 0.5f + (target - 0.5f) * smooth;
            }
        }

        /// <summary>
        /// A new turn or the end of the match drops everything still queued. Call with the match
        /// state before <see cref="Enqueue"/> and again on every change.
        /// </summary>
        public void Sync(int turnNumber, bool matchOver)
        {
            bool newTurn = turnNumber != _turn;
            bool nowOver = matchOver && !_wasOver;
            _turn = turnNumber;
            _wasOver = matchOver;
            if (newTurn || nowOver)
                Clear();
        }

        /// <summary>Queues contests in the order they were rolled. Shows the first at once if idle.</summary>
        public void Enqueue(IEnumerable<ContestResult> contests)
        {
            // Once the match is over the result screen is up: no popups over it.
            if (contests == null || _wasOver)
                return;

            int added = 0;
            foreach (ContestResult contest in contests)
            {
                _pending.Enqueue(contest);
                added++;
            }

            if (added == 0)
                return;

            _total = IsVisible ? _total + added : added;
            if (!IsVisible)
            {
                _shown = 0;
                ShowNext();
            }

            Changed?.Invoke();
        }

        /// <summary>Moves on one step: odds to winner, winner to the next contest or away.</summary>
        public void Skip()
        {
            if (!IsVisible)
                return;

            Advance();
            Changed?.Invoke();
        }

        /// <summary>
        /// A press anywhere on screen. Moves the popup on and returns true if the press landed on
        /// the card, which then is for the card alone. Pass whether it landed on the card
        /// <b>before</b> the skip, because a hidden card is not there to be hit.
        /// </summary>
        public bool Press(bool overCard)
        {
            Skip();
            return overCard;
        }

        /// <summary>Drops the popup and everything queued.</summary>
        public void Clear()
        {
            if (!IsVisible && _pending.Count == 0)
                return;

            _pending.Clear();
            IsVisible = false;
            _timer = 0f;
            _shown = _total = 0;
            Changed?.Invoke();
        }

        /// <summary>Advances the timers. Call once a frame with unscaled time.</summary>
        public void Tick(float seconds)
        {
            if (!IsVisible || seconds <= 0f)
                return;

            // The bar moves every frame while it settles. After that only a step change redraws.
            bool settling = !ReducedMotion && Step == ContestStep.Odds && _timer < RevealSeconds;
            ContestStep before = Step;
            int shown = _shown;
            bool visible = IsVisible;

            _timer += Math.Min(seconds, MaxStep);
            float limit = Step == ContestStep.Odds ? OddsSeconds : ResultSeconds;
            if (_timer >= limit)
                Advance();

            if (settling || before != Step || shown != _shown || visible != IsVisible)
                Changed?.Invoke();
        }

        private void Advance()
        {
            if (Step == ContestStep.Odds)
            {
                Step = ContestStep.Result;
                _timer = 0f;
            }
            else if (_pending.Count > 0)
            {
                ShowNext();
            }
            else
            {
                IsVisible = false;
                _shown = _total = 0;
            }
        }

        private void ShowNext()
        {
            _current = _pending.Dequeue();
            _shown++;
            IsVisible = true;
            Step = ContestStep.Odds;
            _timer = 0f;
        }

        private ContestSideText Side(Team team)
        {
            ContestResult c = _current;
            bool isTaker = c.TakerTeam == team;
            int takerPercent = TakerPercent(c.TakerStat, c.DefenderStat);
            int percent = isTaker ? takerPercent : 100 - takerPercent;
            bool saveReach = isTaker ? c.TakerUsedSaveReach : c.DefenderUsedSaveReach;
            int stat = isTaker ? c.TakerStat : c.DefenderStat;
            string role = RoleOf(c.Kind, isTaker);
            bool winner = Step == ContestStep.Result && isTaker == c.TakerWon;
            return new ContestSideText(team, role, StatText(saveReach, stat), percent, winner);
        }

        /// <summary>
        /// The taker's chance in whole percent, rounded to nearest (the defender gets 100 minus
        /// it, so the two always sum to 100). 7 against 5 is 58 / 42; 1 against 10 is 9 / 91.
        /// </summary>
        public static int TakerPercent(int takerStat, int defenderStat)
        {
            int total = takerStat + defenderStat;
            if (total <= 0)
                return 50;

            return (200 * takerStat + total) / (2 * total);
        }

        public static string StatText(bool saveReach, int value) =>
            $"{(saveReach ? "Save/Reach" : "Strength")} {value}";

        public static string TitleOf(ContestResult c)
        {
            switch (c.Kind)
            {
                case ContestKind.Tackle: return $"Tackle on {c.Cell}";
                case ContestKind.Interception: return $"Interception on {c.Cell}";
                default: return $"Save on {c.Cell}";
            }
        }

        public static string RoleOf(ContestKind kind, bool isTaker)
        {
            switch (kind)
            {
                case ContestKind.Tackle: return isTaker ? "tackler" : "carrier";
                case ContestKind.Interception: return isTaker ? "interceptor" : "kicker";
                default: return isTaker ? "keeper" : "kicker";
            }
        }

        public static string OddsSentence(ContestResult c)
        {
            int takerPercent = TakerPercent(c.TakerStat, c.DefenderStat);
            string taker = HudModel.TeamName(c.TakerTeam);
            string defender = HudModel.TeamName(c.DefenderTeam);
            string takerStat = StatText(c.TakerUsedSaveReach, c.TakerStat);
            string defenderStat = StatText(c.DefenderUsedSaveReach, c.DefenderStat);

            // Home first, so the sentence reads like the bar.
            bool homeTakes = c.TakerTeam == Team.Home;
            string left = homeTakes ? $"{taker} {takerStat}" : $"{defender} {defenderStat}";
            string right = homeTakes ? $"{defender} {defenderStat}" : $"{taker} {takerStat}";
            int homePercent = homeTakes ? takerPercent : 100 - takerPercent;
            return $"{TitleOf(c)}: {left} vs {right}, Home {homePercent}% / Away {100 - homePercent}%";
        }

        public static string ResultSentence(ContestResult c)
        {
            string taker = HudModel.TeamName(c.TakerTeam);
            string defender = HudModel.TeamName(c.DefenderTeam);
            switch (c.Kind)
            {
                case ContestKind.Tackle:
                    return c.TakerWon
                        ? $"{taker} won the tackle and took the ball."
                        : $"{defender} held on to the ball.";
                case ContestKind.Interception:
                    return c.TakerWon
                        ? $"{taker} intercepted the ball at {c.Cell}."
                        : $"{taker} missed the interception. The ball goes on.";
                default:
                    return c.TakerWon
                        ? $"{taker} keeper saved it at {c.Cell} and has the ball."
                        : $"{taker} keeper failed to save it. The ball goes on.";
            }
        }
    }
}
