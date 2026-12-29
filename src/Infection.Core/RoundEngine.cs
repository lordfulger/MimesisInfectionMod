using System;
using System.Collections.Generic;
using System.Linq;

namespace Infection.Core
{
    /// <summary>
    /// The rules of a round. Only the host runs it. Callers report what happened, with the
    /// current time in seconds, and apply the events that come back in order.
    /// </summary>
    public sealed class RoundEngine
    {
        private enum Phase { Idle, Waiting, Active }

        private readonly InfectionSettings _settings;
        private readonly Func<int, int> _pickIndex;
        private readonly HashSet<ulong> _connected = new HashSet<ulong>();
        private readonly HashSet<ulong> _alive = new HashSet<ulong>();
        private Phase _phase = Phase.Idle;
        private ulong _target;
        private double _pickAt, _disguiseUntil, _disguiseReadyAt, _voiceReadyAt;

        /// <param name="pickIndex">Given a count, returns a random index below it.</param>
        public RoundEngine(InfectionSettings settings, Func<int, int> pickIndex)
        {
            _settings = settings;
            _pickIndex = pickIndex;
        }

        /// <summary>Stays set after the round ends, so the reveal can use it.</summary>
        public ulong? Mimic { get; private set; }
        public bool IsDisguised { get; private set; }

        public IReadOnlyList<RoundEvent> StartRound(double now, IEnumerable<ulong> players)
        {
            _connected.Clear();
            _connected.UnionWith(players);
            _alive.Clear();
            _alive.UnionWith(_connected);
            _phase = Phase.Idle;
            Mimic = null;
            IsDisguised = false;
            _disguiseReadyAt = _voiceReadyAt = now;

            if (!_settings.Enabled) return None;
            if (_connected.Count < _settings.MinPlayers) return One(new RoundSkipped());
            _pickAt = now + _settings.PickDelay;
            _phase = Phase.Waiting;
            return None;
        }

        public IReadOnlyList<RoundEvent> Tick(double now)
        {
            if (_phase != Phase.Waiting || now < _pickAt) return ExpireDisguise(now);

            if (_connected.Count < _settings.MinPlayers || _alive.Count < 2)
            {
                _phase = Phase.Idle;
                return One(new RoundSkipped());
            }
            var candidates = _alive.OrderBy(p => p).ToArray();
            Mimic = candidates[_pickIndex(candidates.Length)];
            _phase = Phase.Active;
            return One(new MimicPicked(Mimic.Value));
        }

        public IReadOnlyList<RoundEvent> RequestDisguise(double now, ulong sender, ulong target)
        {
            var events = ExpireDisguise(now);
            if (!IsActiveMimic(sender)) events.Add(new Refused(sender, RefuseReason.NotMimic));
            else if (IsDisguised) events.Add(new Refused(sender, RefuseReason.AlreadyDisguised));
            else if (target == sender || !_connected.Contains(target)) events.Add(new Refused(sender, RefuseReason.BadTarget));
            else if (now < _disguiseReadyAt) events.Add(new Refused(sender, RefuseReason.Cooldown));
            else
            {
                IsDisguised = true;
                _target = target;
                _disguiseUntil = now + _settings.DisguiseDuration;
                events.Add(new DisguiseStarted(sender, target, _disguiseUntil));
            }
            return events;
        }

        public IReadOnlyList<RoundEvent> RequestUndisguise(double now, ulong sender)
        {
            var events = ExpireDisguise(now);
            if (!IsActiveMimic(sender)) events.Add(new Refused(sender, RefuseReason.NotMimic));
            else EndDisguise(now, events);
            return events;
        }

        /// <param name="hasClips">Whether the copied player has any recorded lines.</param>
        public IReadOnlyList<RoundEvent> RequestVoice(double now, ulong sender, bool hasClips)
        {
            var events = ExpireDisguise(now);
            if (!IsActiveMimic(sender)) events.Add(new Refused(sender, RefuseReason.NotMimic));
            else if (!IsDisguised) events.Add(new Refused(sender, RefuseReason.NotDisguised));
            else if (now < _voiceReadyAt) events.Add(new Refused(sender, RefuseReason.Cooldown));
            else if (!hasClips) events.Add(new Refused(sender, RefuseReason.NoVoiceLines));
            else
            {
                _voiceReadyAt = now + _settings.VoiceCooldown;
                events.Add(new VoicePlayed(sender, _target));
            }
            return events;
        }

        public IReadOnlyList<RoundEvent> PlayerDied(double now, ulong player)
        {
            _alive.Remove(player);
            return AfterLoss(now, player, Outcome.MimicKilled);
        }

        public IReadOnlyList<RoundEvent> PlayerRevived(double now, ulong player)
        {
            if (_connected.Contains(player)) _alive.Add(player);
            return ExpireDisguise(now);
        }

        public IReadOnlyList<RoundEvent> PlayerLeft(double now, ulong player)
        {
            _connected.Remove(player);
            _alive.Remove(player);
            return AfterLoss(now, player, Outcome.MimicLeft);
        }

        /// <summary>Someone came back after losing their connection.</summary>
        public IReadOnlyList<RoundEvent> PlayerJoined(double now, ulong player)
        {
            if (_phase != Phase.Idle)
            {
                _connected.Add(player);
                _alive.Add(player);
            }
            return ExpireDisguise(now);
        }

        public bool IsActive => _phase == Phase.Active;

        public bool IsPickDue(double now) => _phase == Phase.Waiting && now >= _pickAt;

        /// <summary>Drops the round without a result.</summary>
        public void Cancel()
        {
            _phase = Phase.Idle;
            IsDisguised = false;
        }

        /// <param name="aboard">Everyone on the tram as it leaves. The dead do not count.</param>
        public IReadOnlyList<RoundEvent> TramDeparted(double now, IEnumerable<ulong> aboard)
        {
            var events = ExpireDisguise(now);
            if (_phase == Phase.Waiting) _phase = Phase.Idle;
            if (_phase != Phase.Active) return events;
            bool escaped = aboard.Any(p => p != Mimic && _alive.Contains(p));
            EndRound(now, escaped ? Outcome.SurvivorEscaped : Outcome.MimicWins, events);
            return events;
        }

        public bool MonstersIgnore(ulong player) => IsActiveMimic(player) && IsDisguised;

        /// <summary>Damage a monster may really do. Pass long.MaxValue for instant kills.</summary>
        public long LimitMonsterDamage(ulong victim, long health, long damage)
            => IsActiveMimic(victim) ? Math.Min(damage, Math.Max(0, health - 1)) : damage;

        /// <summary>Whether this mode adds damage between two players.</summary>
        public bool AllowsPlayerDamage(ulong attacker, ulong victim)
            => _phase == Phase.Active && attacker != victim
               && (_settings.SurvivorsCanHurtEachOther || attacker == Mimic || victim == Mimic);

        private static IReadOnlyList<RoundEvent> None => Array.Empty<RoundEvent>();
        private static IReadOnlyList<RoundEvent> One(RoundEvent e) => new[] { e };

        private bool IsActiveMimic(ulong player) => _phase == Phase.Active && player == Mimic;

        private List<RoundEvent> ExpireDisguise(double now)
        {
            var events = new List<RoundEvent>();
            if (IsDisguised && now >= _disguiseUntil) EndDisguise(_disguiseUntil, events);
            return events;
        }

        private void EndDisguise(double at, List<RoundEvent> events)
        {
            if (!IsDisguised) return;
            IsDisguised = false;
            _disguiseReadyAt = at + _settings.DisguiseCooldown;
            events.Add(new DisguiseEnded(Mimic!.Value, _disguiseReadyAt));
        }

        private List<RoundEvent> AfterLoss(double now, ulong player, Outcome ifMimic)
        {
            var events = ExpireDisguise(now);
            if (_phase != Phase.Active) return events;
            if (player == Mimic) EndRound(now, ifMimic, events);
            else if (!_alive.Any(p => p != Mimic)) EndRound(now, Outcome.MimicWins, events);
            else if (IsDisguised && !_connected.Contains(_target)) EndDisguise(now, events);
            return events;
        }

        private void EndRound(double now, Outcome outcome, List<RoundEvent> events)
        {
            EndDisguise(now, events);
            _phase = Phase.Idle;
            events.Add(new RoundEnded(outcome, Mimic!.Value));
        }
    }
}
