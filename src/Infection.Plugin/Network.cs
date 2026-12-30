using System.Collections.Generic;
using System.Text;
using Infection.Core;
using MelonLoader;
using Steamworks;
using UnityEngine;

namespace Infection.Plugin
{
    /// <summary>
    /// Sends messages through Steam lobby chat, which the game does not use. Steam confirms who sent
    /// each one. Every member receives every message, so private ones carry the player they are for.
    /// </summary>
    internal static class Network
    {
        private const float HelloEvery = 8f;

        private static readonly byte[] Buffer = new byte[4096];
        private static readonly Dictionary<ulong, ulong> Versions = new Dictionary<ulong, ulong>();
        private static Callback<LobbyChatMsg_t>? _callback;
        private static CSteamID _lobby = CSteamID.Nil;
        private static float _nextHello;

        internal static void Update()
        {
            var lobby = GameAccess.Lobby;
            if (lobby != _lobby)
            {
                _lobby = lobby;
                Versions.Clear();
                ClientSession.LeaveLobby();
                _nextHello = 0;
            }
            if (!lobby.IsValid()) return;
            _callback ??= Callback<LobbyChatMsg_t>.Create(OnMessage);
            if (Time.realtimeSinceStartup < _nextHello) return;
            _nextHello = Time.realtimeSinceStartup + HelloEvery;
            // Only the lobby owner's mode counts.
            bool hosting = SteamMatchmaking.GetLobbyOwner(lobby) == SteamUser.GetSteamID();
            Transmit(new WireMessage(MessageType.Hello, 0, InfectionMod.LobbyVersion, hosting && Preferences.InfectionMode ? 1ul : 0ul));
            if (hosting) ClientSession.LobbyMode(Preferences.InfectionMode);
        }

        internal static bool HasMod(ulong steamId)
            => steamId == GameAccess.MySteamId || (Versions.TryGetValue(steamId, out var v) && v == InfectionMod.LobbyVersion);

        /// <summary>From the host to everyone, itself included.</summary>
        internal static void Broadcast(WireMessage message)
        {
            Transmit(message);
            ClientSession.Receive(message);
        }

        /// <summary>From any player to the host.</summary>
        internal static void AskHost(WireMessage message)
        {
            if (HostSession.IsRunning) HostSession.Receive(GameAccess.MySteamId, message);
            else Transmit(message);
        }

        private static void Transmit(WireMessage message)
        {
            var lobby = GameAccess.Lobby;
            if (!lobby.IsValid()) return;
            var bytes = Encoding.UTF8.GetBytes(message.Encode());
            if (!SteamMatchmaking.SendLobbyChatMsg(lobby, bytes, bytes.Length))
                MelonLogger.Warning($"[Mimesis Infection] Steam did not accept a {message.Type} message.");
        }

        private static void OnMessage(LobbyChatMsg_t raw) => InfectionMod.Guard(() =>
        {
            var lobby = new CSteamID(raw.m_ulSteamIDLobby);
            if (lobby != GameAccess.Lobby) return;
            int length = SteamMatchmaking.GetLobbyChatEntry(lobby, (int)raw.m_iChatID, out CSteamID sender, Buffer, Buffer.Length, out _);
            if (length <= 0 || sender == SteamUser.GetSteamID()) return;
            if (!WireMessage.TryDecode(Encoding.UTF8.GetString(Buffer, 0, length).TrimEnd('\0'), out var message)) return;
            if (!message!.IsAllowedFrom(SteamMatchmaking.GetLobbyOwner(lobby) == sender)) return;

            switch (message.Type)
            {
                case MessageType.Hello:
                    Versions[sender.m_SteamID] = message.A;
                    if (SteamMatchmaking.GetLobbyOwner(lobby) == sender) ClientSession.LobbyMode(message.B == 1);
                    break;
                case MessageType.AskDisguise:
                case MessageType.AskUndisguise:
                case MessageType.AskVoice:
                    HostSession.Receive(sender.m_SteamID, message);
                    break;
                default:
                    // The host applies its own messages directly and takes orders from nobody.
                    if (!HostSession.IsRunning) ClientSession.Receive(message);
                    break;
            }
        });
    }
}
