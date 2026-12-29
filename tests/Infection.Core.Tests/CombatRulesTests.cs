using Infection.Core;
using Xunit;

public class CombatRulesTests
{
    [Fact]
    public void Monsters_ignore_the_mimic_only_while_disguised()
    {
        var e = RoundEngineTests.Active();
        Assert.False(e.MonstersIgnore(1));
        e.RequestDisguise(40, 1, 2);
        Assert.True(e.MonstersIgnore(1));
        Assert.False(e.MonstersIgnore(2));
        e.RequestUndisguise(50, 1);
        Assert.False(e.MonstersIgnore(1));
    }

    [Theory]
    [InlineData(100, 30, 30)]
    [InlineData(100, 100, 99)]
    [InlineData(100, long.MaxValue, 99)] // instant-kill grab
    [InlineData(1, 50, 0)]
    [InlineData(0, 50, 0)]
    public void Monsters_hurt_but_never_kill_the_mimic(long health, long damage, long expected)
        => Assert.Equal(expected, RoundEngineTests.Active().LimitMonsterDamage(1, health, damage));

    [Fact]
    public void Survivors_and_finished_rounds_take_full_monster_damage()
    {
        var e = RoundEngineTests.Active();
        Assert.Equal(500, e.LimitMonsterDamage(2, 100, 500));
        e.TramDeparted(50, new ulong[] { 2 });
        Assert.Equal(500, e.LimitMonsterDamage(1, 100, 500));
    }

    [Fact]
    public void Everyone_can_hurt_everyone_by_default_once_a_mimic_exists()
    {
        var waiting = new RoundEngine(new InfectionSettings(), _ => 0);
        waiting.StartRound(0, new ulong[] { 1, 2, 3 });
        Assert.False(waiting.AllowsPlayerDamage(1, 2));
        var e = RoundEngineTests.Active();
        Assert.True(e.AllowsPlayerDamage(1, 2));
        Assert.True(e.AllowsPlayerDamage(2, 1));
        Assert.True(e.AllowsPlayerDamage(2, 3));
    }

    [Fact]
    public void Host_can_turn_off_survivor_on_survivor_damage()
    {
        var e = RoundEngineTests.Active(new InfectionSettings { SurvivorsCanHurtEachOther = false });
        Assert.False(e.AllowsPlayerDamage(2, 3));
        Assert.True(e.AllowsPlayerDamage(1, 2));
        Assert.True(e.AllowsPlayerDamage(2, 1));
    }
}
