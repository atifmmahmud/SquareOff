using System;

namespace KickOff.Core
{
    /// <summary>
    /// The six stats of a piece (RULES.md 2.3). default(PlayerStats) is all zeros and not a legal piece.
    /// </summary>
    [Serializable]
    public readonly struct PlayerStats : IEquatable<PlayerStats>
    {
        public static PlayerStats DefaultOutfield => new PlayerStats(1, 2, 5, 5, 5, 0);
        public static PlayerStats DefaultGoalkeeper => new PlayerStats(2, 1, 7, 3, 5, 7);

        public PlayerStats(
            int maxSideMovement,
            int maxForwardMovement,
            int shotPower,
            int kickAccuracy,
            int strength,
            int saveReach)
        {
            MaxSideMovement = Checked(maxSideMovement, 1, 3, nameof(maxSideMovement));
            MaxForwardMovement = Checked(maxForwardMovement, 1, 3, nameof(maxForwardMovement));
            ShotPower = Checked(shotPower, 1, 10, nameof(shotPower));
            KickAccuracy = Checked(kickAccuracy, 1, 10, nameof(kickAccuracy));
            Strength = Checked(strength, 1, 10, nameof(strength));
            SaveReach = Checked(saveReach, 0, 10, nameof(saveReach));
        }

        /// <summary>1 to 3 cells.</summary>
        public byte MaxSideMovement { get; }

        /// <summary>1 to 3 cells.</summary>
        public byte MaxForwardMovement { get; }

        /// <summary>1 to 10.</summary>
        public byte ShotPower { get; }

        /// <summary>1 to 10.</summary>
        public byte KickAccuracy { get; }

        /// <summary>1 to 10.</summary>
        public byte Strength { get; }

        /// <summary>1 to 10 for a goalkeeper, 0 for an outfield piece.</summary>
        public byte SaveReach { get; }

        public bool Equals(PlayerStats other) =>
            MaxSideMovement == other.MaxSideMovement
            && MaxForwardMovement == other.MaxForwardMovement
            && ShotPower == other.ShotPower
            && KickAccuracy == other.KickAccuracy
            && Strength == other.Strength
            && SaveReach == other.SaveReach;

        public override bool Equals(object obj) => obj is PlayerStats other && Equals(other);

        public override int GetHashCode() =>
            MaxSideMovement
            | MaxForwardMovement << 2
            | ShotPower << 4
            | KickAccuracy << 8
            | Strength << 12
            | SaveReach << 16;

        private static byte Checked(int value, int min, int max, string name)
        {
            if (value < min || value > max)
                throw new ArgumentOutOfRangeException(name, value, $"Stat must be {min} to {max}.");
            return (byte)value;
        }
    }
}
