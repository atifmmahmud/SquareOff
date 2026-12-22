namespace KickOff.Core
{
    /// <summary>How a finished match ended (RULES.md 9.4). No extra time, so equal scores are a draw.</summary>
    public enum MatchResult : byte
    {
        HomeWin = 0,
        AwayWin = 1,
        Draw = 2
    }
}
