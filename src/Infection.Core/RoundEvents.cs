namespace Infection.Core
{
    public enum Outcome { MimicWins, MimicKilled, SurvivorEscaped, MimicLeft }

    public enum RefuseReason { NotMimic, BadTarget, AlreadyDisguised, NotDisguised, Cooldown, NoVoiceLines }

    public abstract record RoundEvent;

    /// <summary>Tell this player only.</summary>
    public sealed record MimicPicked(ulong Player) : RoundEvent;
    public sealed record RoundSkipped : RoundEvent;
    public sealed record DisguiseStarted(ulong Mimic, ulong Target, double Until) : RoundEvent;
    public sealed record DisguiseEnded(ulong Mimic, double ReadyAt) : RoundEvent;
    public sealed record VoicePlayed(ulong Mimic, ulong Target) : RoundEvent;
    /// <summary>Tell this player only.</summary>
    public sealed record Refused(ulong Player, RefuseReason Reason) : RoundEvent;
    public sealed record RoundEnded(Outcome Outcome, ulong Mimic) : RoundEvent;
}

namespace System.Runtime.CompilerServices
{
    // Lets records compile for netstandard2.1.
    internal static class IsExternalInit { }
}
