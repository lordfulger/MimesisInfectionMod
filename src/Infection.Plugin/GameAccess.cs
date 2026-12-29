using System.Collections.Generic;
using HarmonyLib;
using Mimic.Actors;
using Mimic.InputSystem;
using Steamworks;
using UnityEngine;

namespace Infection.Plugin
{
    /// <summary>Every non-public game member the mod reads. A game update that breaks the mod usually breaks here.</summary>
    internal static class GameAccess
    {
        private static readonly AccessTools.FieldRef<Hub, Hub.PersistentData> PData = AccessTools.FieldRefAccess<Hub, Hub.PersistentData>("pdata");
        private static readonly AccessTools.FieldRef<Hub, SteamInviteDispatcher> Invites = AccessTools.FieldRefAccess<Hub, SteamInviteDispatcher>("steamInviteDispatcher");
        private static readonly System.Func<Hub, VoiceManager> VoiceManagerOf = Getter<VoiceManager>("voiceman");
        private static readonly System.Func<Hub, DataManager> DataOf = Getter<DataManager>("dataman");
        private static readonly System.Func<Hub, InputManager> InputManagerOf = Getter<InputManager>("inputman");
        private static readonly AccessTools.FieldRef<DungeonRoom, DungeonState> StateOf = AccessTools.FieldRefAccess<DungeonRoom, DungeonState>("_state");
        private static readonly AccessTools.FieldRef<VProjectileObject, VCreature> ShooterOf = AccessTools.FieldRefAccess<VProjectileObject, VCreature>("_parentActor");
        private static readonly AccessTools.FieldRef<ProtoActor, AudioSource> SpareVoiceOf = AccessTools.FieldRefAccess<ProtoActor, AudioSource>("_voiceAudioSource");

        private static System.Func<Hub, T> Getter<T>(string property)
            => AccessTools.MethodDelegate<System.Func<Hub, T>>(AccessTools.PropertyGetter(typeof(Hub), property));

        internal static bool Ready => Hub.s != null && PData(Hub.s) != null;
        internal static GameMainBase? Main => Ready ? PData(Hub.s).main : null;
        internal static bool InDungeon => Main is GamePlayScene;
        internal static VoiceManager? Voice => Hub.s != null ? VoiceManagerOf(Hub.s) : null;
        internal static InputManager? Input => Hub.s != null ? InputManagerOf(Hub.s) : null;
        internal static long MaxContamination => DataOf(Hub.s).ExcelDataManager.Consts.C_MaxContaValue;
        internal static ulong MySteamId => SteamUser.GetSteamID().m_SteamID;

        internal static CSteamID Lobby
        {
            get
            {
                var invites = Hub.s != null ? Invites(Hub.s) : null;
                return invites != null ? invites.joinedLobbyID : CSteamID.Nil;
            }
        }

        internal static DungeonState State(DungeonRoom room) => StateOf(room);
        internal static AudioSource? SpareVoice(ProtoActor actor) => SpareVoiceOf(actor);

        internal static ProtoActor? Actor(ulong steamId)
        {
            var main = Main;
            return main != null ? main.GetActorBySteamID(steamId) : null;
        }

        internal static string Name(ulong steamId)
        {
            var main = Main;
            return main != null ? main.ResolveNickName(steamId.ToString(), "Unknown") : "Unknown";
        }

        /// <summary>Who is really behind an attack: the shooter of a projectile, the caster of an area effect.</summary>
        internal static VActor? Source(VActor? actor) => actor switch
        {
            VProjectileObject shot => ShooterOf(shot),
            FieldSkillObject area => area.CasterActor,
            _ => actor,
        };

        /// <summary>Monsters, AI mimics and summoned creatures. Traps and the environment are not.</summary>
        internal static bool IsMonster(VActor? actor) => Source(actor) is VCreature and not VPlayer;

        internal static List<VPlayer> Players(DungeonRoom room)
        {
            var players = new List<VPlayer>();
            room.IterateAllPlayer(players.Add);
            return players;
        }
    }
}
