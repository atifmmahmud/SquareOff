using System.Runtime.CompilerServices;

// MatchState is read-only to every other assembly; tests need to set up positions.
[assembly: InternalsVisibleTo("KickOff.Tests.EditMode")]
