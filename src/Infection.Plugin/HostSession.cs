using System;
using System.Collections.Generic;
using System.Linq;
using Infection.Core;
using MelonLoader;
using Mimic.Voice.SpeechSystem;
using UnityEngine;

namespace Infection.Plugin
{
    internal enum SkipReason { TooFewPlayers, MissingMod }

    /// <summary>Runs only on the host. Watches the dungeon, feeds the rules and announces what they decide.</summary>
    internal static class HostSession
    {
        private static readonly System.Random Random = new System.Random();
        private static readonly HashSet<ulong> Present = new HashSet<ulong>();
        private static readonly HashSet<ulong> Dead = new HashSet<ulong>();
        private static DungeonRoom? _room;
        private static uint _round;
        private static ulong _target;
        private static long _lastClip;
        private static double _nextReminder;

        internal static bool IsRunning => _room != null;

        /// <summary>The rules while a mimic is in play, otherwise null.</summary>
        internal static RoundEngine? Active => Engine is { IsActive: true } ? Engine : null;
        private static RoundEngine? Engine { get; set; }

        private static double Now => Time.realtimeSinceStartupAsDouble;

        internal static void Begin(DungeonRoom room)
        {
            if (_room == room || !Preferences.InfectionMode) return;
            if (GameAccess.State(room) is DungeonState.Success or DungeonState.Failed) return;
            var players = GameAccess.Players(room);
            _room = room;
            _round = unchecked((uint)Random.Next(1, int.MaxValue));
            _target = 0;
            _lastClip = 0;
            Present.Clear();
            Present.UnionWith(players.Select(p => p.SteamID));
            Dead.Clear();
            Engine = new RoundEngine(Preferences.HostSettings(), Random.Next);
            Apply(Engine.StartRound(Now, Present));
        }

        internal static void Update()
        {
            if (_room == null || Engine == null) return;
            if (!GameAccess.InDungeon)
            {
                Stop();
                return;
            }

            var players = GameAccess.Players(_room);
            WatchPlayers(players);

            // Deaths above are counted before the result, because both can land on one frame.
            var state = GameAccess.State(_room);
            if (state == DungeonState.Success || state == DungeonState.Failed)
            {
                Apply(Engine.TramDeparted(Now, players.Where(p => !p.Wasted).Select(p => p.SteamID)));
                Stop();
                return;
            }

            if (Engine.IsPickDue(Now) && !Preferences.AllowPlayersWithoutMod)
            {
                ulong missing = Present.FirstOrDefault(p => !Network.HasMod(p));
                if (missing != 0)
                {
                    Engine.Cancel();
                    MelonLogger.Warning($"[Mimesis Infection] Round skipped: {GameAccess.Name(missing)} does not have this version of the mod.");
                    Send(MessageType.RoundSkipped, (ulong)SkipReason.MissingMod, missing);
                    return;
                }
            }
            Apply(Engine.Tick(Now));
            Remind();
        }

        /// <summary>Repeats the current state, which does nothing for players who already know it.</summary>
        private static void Remind()
        {
            if (Active == null || Active.Mimic == null || Now < _nextReminder) return;
            _nextReminder = Now + 5;
            Send(MessageType.YouAreMimic, Active.Mimic.Value, 0);
            if (Active.IsDisguised) Send(MessageType.DisguiseStarted, Active.Mimic.Value, _target);
        }

        internal static void Receive(ulong sender, WireMessage message)
        {
            if (Engine == null || message.Round != _round) return;
            switch (message.Type)
            {
                case MessageType.AskDisguise:
                    Apply(Engine.RequestDisguise(Now, sender, message.A));
                    break;
                case MessageType.AskUndisguise:
                    Apply(Engine.RequestUndisguise(Now, sender));
                    break;
                case MessageType.AskVoice:
                    Apply(Engine.RequestVoice(Now, sender, Clips(_target).Count > 0));
                    break;
            }
        }

        private static void Stop()
        {
            _room = null;
            Engine = null;
        }

        private static void WatchPlayers(List<VPlayer> players)
        {
            var here = new HashSet<ulong>(players.Select(p => p.SteamID));
            // The mimic goes first, so dying together counts as a survivor win.
            foreach (var id in Present.Except(here).OrderByDescending(id => id == Engine!.Mimic).ToList())
            {
                Present.Remove(id);
                Dead.Remove(id);
                Apply(Engine!.PlayerLeft(Now, id));
            }
            foreach (var player in players.OrderByDescending(p => p.SteamID == Engine!.Mimic))
            {
                ulong id = player.SteamID;
                if (Present.Add(id)) Apply(Engine!.PlayerJoined(Now, id));
                bool dead = player.LifeCycle is VCreatureLifeCycle.Dying or VCreatureLifeCycle.ForceDying or VCreatureLifeCycle.Dead;
                if (dead && Dead.Add(id)) Apply(Engine!.PlayerDied(Now, id));
                else if (!dead && Dead.Remove(id)) Apply(Engine!.PlayerRevived(Now, id));
            }
        }

        private static void Apply(IReadOnlyList<RoundEvent> events)
        {
            foreach (var e in events)
            {
                switch (e)
                {
                    case MimicPicked picked:
                        Send(MessageType.YouAreMimic, picked.Player, 0);
                        break;
                    case RoundSkipped _:
                        Send(MessageType.RoundSkipped, (ulong)SkipReason.TooFewPlayers, 0);
                        break;
                    case DisguiseStarted started:
                        _target = started.Target;
                        RefreshMonsters(started.Mimic);
                        Send(MessageType.DisguiseStarted, started.Mimic, started.Target);
                        break;
                    case DisguiseEnded ended:
                        RefreshMonsters(ended.Mimic);
                        Send(MessageType.DisguiseEnded, ended.Mimic, (ulong)Math.Ceiling(Math.Max(0, ended.ReadyAt - Now)));
                        break;
                    case VoicePlayed played:
                        var clips = Clips(played.Target);
                        if (clips.Count > 1) clips.RemoveAll(c => c.Id == _lastClip);
                        _lastClip = clips[Random.Next(clips.Count)].Id;
                        Send(MessageType.VoicePlayed, played.Target, unchecked((ulong)_lastClip));
                        break;
                    case Refused refused:
                        Send(MessageType.Refused, refused.Player, (ulong)refused.Reason);
                        break;
                    case RoundEnded over:
                        Send(MessageType.RoundEnded, (ulong)over.Outcome, over.Mimic);
                        break;
                }
            }
        }

        private static void Send(MessageType type, ulong a, ulong b) => Network.Broadcast(new WireMessage(type, _round, a, b));

        /// <summary>Makes nearby monsters look at the mimic again, the way the game does for invisibility.</summary>
        private static void RefreshMonsters(ulong mimic)
        {
            var player = _room == null ? null : GameAccess.Players(_room).FirstOrDefault(p => p.SteamID == mimic);
            player?.IterateAroundActors(actor =>
            {
                if (GameAccess.IsMonster(actor)) actor.AIControlUnit?.OnChangeVisible(player);
            });
        }

        private static List<SpeechEvent> Clips(ulong steamId)
        {
            var voice = GameAccess.Voice;
            if (steamId == 0 || voice == null || !voice.TryGetSpeechEventArchiveBySteamID(steamId, out var archive)) return new List<SpeechEvent>();
            return archive.GetWarmedUpSpeechEvents().Where(c => c.GameData.Area != SpeechType_Area.DeathMatch).ToList();
        }
    }
}
