using System.Linq;
using Infection.Core;
using Xunit;

public class RoundEngineTests
{
    // Players 1-4; the picker always takes index 0, so player 1 is the mimic.
    internal static RoundEngine Active(InfectionSettings? s = null)
    {
        var e = new RoundEngine(s ?? new InfectionSettings(), _ => 0);
        e.StartRound(0, new ulong[] { 1, 2, 3, 4 });
        e.Tick(30);
        return e;
    }

    [Fact]
    public void Picks_one_mimic_after_thirty_seconds_and_only_once()
    {
        var e = new RoundEngine(new InfectionSettings(), n => n - 1);
        Assert.Empty(e.StartRound(0, new ulong[] { 1, 2, 3 }));
        Assert.Empty(e.Tick(29.9));
        Assert.Equal(new RoundEvent[] { new MimicPicked(3) }, e.Tick(30));
        Assert.Empty(e.Tick(31));
        Assert.Equal(3ul, e.Mimic);
    }

    [Fact]
    public void Dead_players_are_not_picked()
    {
        var e = new RoundEngine(new InfectionSettings(), _ => 0);
        e.StartRound(0, new ulong[] { 1, 2, 3 });
        e.PlayerDied(5, 1);
        Assert.Equal(new RoundEvent[] { new MimicPicked(2) }, e.Tick(30));
    }

    [Fact]
    public void Too_few_players_skips_the_round()
    {
        var e = new RoundEngine(new InfectionSettings(), _ => 0);
        Assert.Equal(new RoundEvent[] { new RoundSkipped() }, e.StartRound(0, new ulong[] { 1, 2 }));
        Assert.Empty(e.Tick(60));
    }

    [Fact]
    public void Dropping_below_the_minimum_before_the_pick_skips_the_round()
    {
        var e = new RoundEngine(new InfectionSettings(), _ => 0);
        e.StartRound(0, new ulong[] { 1, 2, 3 });
        e.PlayerLeft(10, 3);
        Assert.Equal(new RoundEvent[] { new RoundSkipped() }, e.Tick(30));
    }

    [Fact]
    public void One_living_player_at_the_pick_skips_the_round()
    {
        var e = new RoundEngine(new InfectionSettings(), _ => 0);
        e.StartRound(0, new ulong[] { 1, 2, 3 });
        e.PlayerDied(5, 1);
        e.PlayerDied(6, 2);
        Assert.Equal(new RoundEvent[] { new RoundSkipped() }, e.Tick(30));
    }

    [Fact]
    public void Disabled_mode_does_nothing()
    {
        var e = new RoundEngine(new InfectionSettings { Enabled = false }, _ => 0);
        Assert.Empty(e.StartRound(0, new ulong[] { 1, 2, 3 }));
        Assert.Empty(e.Tick(60));
    }

    [Fact]
    public void Disguise_lasts_45_seconds_then_cools_down_for_30()
    {
        var e = Active();
        Assert.Equal(new RoundEvent[] { new DisguiseStarted(1, 2, 85) }, e.RequestDisguise(40, 1, 2));
        Assert.Empty(e.Tick(84.9));
        Assert.Equal(new RoundEvent[] { new DisguiseEnded(1, 115) }, e.Tick(85));
        Assert.Equal(new RoundEvent[] { new Refused(1, RefuseReason.Cooldown) }, e.RequestDisguise(114, 1, 2));
        Assert.IsType<DisguiseStarted>(e.RequestDisguise(115, 1, 2).Single());
    }

    [Fact]
    public void Disguise_can_end_early_and_can_copy_the_dead()
    {
        var e = Active();
        e.PlayerDied(35, 3);
        Assert.IsType<DisguiseStarted>(e.RequestDisguise(40, 1, 3).Single());
        Assert.Equal(new RoundEvent[] { new DisguiseEnded(1, 80) }, e.RequestUndisguise(50, 1));
    }

    [Fact]
    public void Bad_disguise_requests_are_refused()
    {
        var e = Active();
        Assert.Equal(new RoundEvent[] { new Refused(2, RefuseReason.NotMimic) }, e.RequestDisguise(40, 2, 3));
        Assert.Equal(new RoundEvent[] { new Refused(1, RefuseReason.BadTarget) }, e.RequestDisguise(40, 1, 1));
        Assert.Equal(new RoundEvent[] { new Refused(1, RefuseReason.BadTarget) }, e.RequestDisguise(40, 1, 99));
        e.RequestDisguise(40, 1, 2);
        Assert.Equal(new RoundEvent[] { new Refused(1, RefuseReason.AlreadyDisguised) }, e.RequestDisguise(41, 1, 3));
    }

    [Fact]
    public void Disguise_ends_if_the_copied_player_leaves()
    {
        var e = Active();
        e.RequestDisguise(40, 1, 2);
        Assert.Equal(new RoundEvent[] { new DisguiseEnded(1, 80) }, e.PlayerLeft(50, 2));
    }

    [Fact]
    public void Voice_needs_a_disguise_clips_and_a_four_second_gap()
    {
        var e = Active();
        Assert.Equal(new RoundEvent[] { new Refused(1, RefuseReason.NotDisguised) }, e.RequestVoice(39, 1, true));
        e.RequestDisguise(40, 1, 2);
        Assert.Equal(new RoundEvent[] { new Refused(1, RefuseReason.NoVoiceLines) }, e.RequestVoice(41, 1, false));
        Assert.Equal(new RoundEvent[] { new VoicePlayed(1, 2) }, e.RequestVoice(41, 1, true));
        Assert.Equal(new RoundEvent[] { new Refused(1, RefuseReason.Cooldown) }, e.RequestVoice(44, 1, true));
        Assert.IsType<VoicePlayed>(e.RequestVoice(45, 1, true).Single());
        Assert.Equal(new RoundEvent[] { new Refused(2, RefuseReason.NotMimic) }, e.RequestVoice(50, 2, true));
    }

    [Fact]
    public void Mimic_wins_when_every_survivor_is_dead_and_victims_never_turn()
    {
        var e = Active();
        Assert.Empty(e.PlayerDied(40, 2));
        Assert.Empty(e.PlayerDied(41, 3));
        Assert.Equal(new RoundEvent[] { new RoundEnded(Outcome.MimicWins, 1) }, e.PlayerDied(42, 4));
        Assert.Equal(1ul, e.Mimic);
    }

    [Fact]
    public void Revived_survivors_count_as_alive()
    {
        var e = Active();
        e.PlayerDied(40, 2);
        e.PlayerRevived(41, 2);
        e.PlayerDied(42, 3);
        Assert.Empty(e.PlayerDied(43, 4));
    }

    [Fact]
    public void Killing_the_mimic_ends_the_disguise_and_the_round()
    {
        var e = Active();
        e.RequestDisguise(40, 1, 2);
        Assert.Equal(new RoundEvent[] { new DisguiseEnded(1, 80), new RoundEnded(Outcome.MimicKilled, 1) }, e.PlayerDied(50, 1));
        Assert.False(e.IsDisguised);
        Assert.Empty(e.PlayerDied(51, 2));
    }

    [Fact]
    public void Mimic_leaving_ends_the_round_without_a_replacement()
    {
        var e = Active();
        Assert.Equal(new RoundEvent[] { new RoundEnded(Outcome.MimicLeft, 1) }, e.PlayerLeft(40, 1));
        Assert.Empty(e.Tick(100));
    }

    [Theory]
    [InlineData(new ulong[] { 1, 2 }, Outcome.SurvivorEscaped)]
    [InlineData(new ulong[] { 1 }, Outcome.MimicWins)]
    [InlineData(new ulong[] { 3 }, Outcome.MimicWins)] // 3 is dead, so a body aboard is no escape
    public void Tram_departure_decides_the_round(ulong[] aboard, Outcome expected)
    {
        var e = Active();
        e.PlayerDied(40, 3);
        Assert.Equal(new RoundEvent[] { new RoundEnded(expected, 1) }, e.TramDeparted(50, aboard));
    }

    [Fact]
    public void A_new_round_resets_everything()
    {
        var e = Active();
        e.RequestDisguise(40, 1, 2);
        e.PlayerDied(50, 1);
        e.StartRound(51, new ulong[] { 1, 2, 3 });
        Assert.Null(e.Mimic);
        e.Tick(81);
        Assert.IsType<DisguiseStarted>(e.RequestDisguise(81, 1, 2).Single());
    }

    [Fact]
    public void Leaving_before_the_pick_cancels_it()
    {
        var e = new RoundEngine(new InfectionSettings(), _ => 0);
        e.StartRound(0, new ulong[] { 1, 2, 3 });
        Assert.Empty(e.TramDeparted(10, new ulong[] { 1, 2, 3 }));
        Assert.Empty(e.Tick(60));
    }

    [Fact]
    public void A_reconnected_survivor_counts_again()
    {
        var e = Active();
        e.PlayerLeft(40, 2);
        e.PlayerJoined(45, 2);
        e.PlayerDied(50, 3);
        Assert.Empty(e.PlayerDied(51, 4));
        Assert.IsType<DisguiseStarted>(e.RequestDisguise(52, 1, 2).Single());
    }

    [Fact]
    public void Cancel_stops_a_waiting_round()
    {
        var e = new RoundEngine(new InfectionSettings(), _ => 0);
        e.StartRound(0, new ulong[] { 1, 2, 3 });
        Assert.False(e.IsPickDue(29));
        Assert.True(e.IsPickDue(30));
        e.Cancel();
        Assert.False(e.IsPickDue(30));
        Assert.Empty(e.Tick(31));
    }

    [Fact]
    public void Cancel_stops_an_active_round_and_its_rules()
    {
        var e = Active();
        e.RequestDisguise(40, 1, 2);
        e.Cancel();
        Assert.False(e.MonstersIgnore(1));
        Assert.False(e.AllowsPlayerDamage(1, 2));
        Assert.Empty(e.Tick(200));
    }
}
