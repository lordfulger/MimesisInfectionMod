using System;
using System.Collections.Generic;
using System.Linq;
using Dissonance.Integrations.FishNet;
using Infection.Core;
using MelonLoader;
using Mimic.Audio;
using Mimic.InputSystem;
using Mimic.Voice.SpeechSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using InputAction = Mimic.InputSystem.InputAction;

namespace Infection.Plugin
{
    /// <summary>Runs for every player: follows the host's messages, plays voice lines and draws the mimic's controls.</summary>
    internal static class ClientSession
    {
        private static readonly List<ulong> Choices = new List<ulong>();
        private static readonly HashSet<ulong> Seen = new HashSet<ulong>();
        private static uint _round;
        private static ulong _mimic, _target;
        private static bool _iAmMimic, _menuOpen, _muted, _micWasMuted;
        private static int _choice;
        private static double _readyAt, _noticeUntil;
        private static string _notice = "";
        private static bool? _lobbyMode;
        private static GUIStyle? _text, _title;

        private static double Now => Time.realtimeSinceStartupAsDouble;

        internal static bool TryGetDisguise(ulong player, out ulong target)
        {
            target = _target;
            return _target != 0 && player == _mimic;
        }

        internal static void Receive(WireMessage message)
        {
            ulong me = GameAccess.MySteamId;
            switch (message.Type)
            {
                // Repeated by the host during the round, so someone who reconnects catches up.
                case MessageType.YouAreMimic when message.Round != _round && GameAccess.InDungeon:
                    LeaveRound();
                    _round = message.Round;
                    if (message.A != me) break;
                    _iAmMimic = true;
                    Notify("You are the mimic. Take out everyone else before the tram leaves.", 10);
                    WarnAboutKeys();
                    break;
                case MessageType.DisguiseStarted when message.Round == _round:
                    _mimic = message.A;
                    _target = message.B;
                    if (_mimic == me)
                    {
                        _menuOpen = false;
                        Mute(true);
                    }
                    break;
                case MessageType.DisguiseEnded when message.Round == _round:
                    DropDisguise();
                    _readyAt = Now + message.B;
                    break;
                case MessageType.VoicePlayed when message.Round == _round:
                    PlayLine(message.A, unchecked((long)message.B));
                    break;
                case MessageType.Refused when message.A == me:
                    Notify(Explain((RefuseReason)message.B), 3);
                    break;
                case MessageType.RoundSkipped:
                    LeaveRound();
                    Notify((SkipReason)message.A == SkipReason.MissingMod
                        ? $"No mimic this round: {GameAccess.Name(message.B)} needs the same version of the Infection mod."
                        : "No mimic this round: not enough players.", 10);
                    break;
                case MessageType.RoundEnded:
                    LeaveRound();
                    Notify(Explain((Outcome)message.A, GameAccess.Name(message.B)), 12);
                    break;
            }
        }

        /// <summary>The host's mode, repeated with every hello.</summary>
        internal static void LobbyMode(bool infection)
        {
            if (_lobbyMode == infection) return;
            bool first = _lobbyMode == null;
            _lobbyMode = infection;
            if (infection || !first) Notify(infection ? "Game mode: Infection" : "Game mode: Normal", 6);
        }

        internal static void LeaveLobby()
        {
            _lobbyMode = null;
            LeaveRound();
        }

        internal static void LeaveRound()
        {
            DropDisguise();
            _iAmMimic = _menuOpen = false;
            _round = 0;
            _readyAt = 0;
            Seen.Clear();
        }

        internal static void DropDisguise()
        {
            _target = 0;
            Mute(false);
        }

        internal static void Update()
        {
            if (_round != 0 && !GameAccess.InDungeon) LeaveRound();
            var main = GameAccess.Main;
            if (!_iAmMimic || main == null) return;
            foreach (var player in main.GetAllPlayers())
                if (player.steamID != 0 && player.steamID != GameAccess.MySteamId) Seen.Add(player.steamID);

            // The cursor is free while a game menu or text box is open, so leave the keys alone then.
            var keyboard = Keyboard.current;
            if (keyboard == null || GameAccess.Input == null || !GameAccess.Input.IsCapturing()) return;

            if (keyboard[Preferences.DisguiseKey].wasPressedThisFrame)
            {
                if (_target != 0) Ask(MessageType.AskUndisguise, 0);
                else if (_menuOpen) _menuOpen = false;
                else if (Now < _readyAt) Notify($"Your next disguise is ready in {Math.Ceiling(_readyAt - Now)} seconds.", 2);
                else OpenMenu();
            }
            else if (_menuOpen && Choices.Count > 0)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame) _choice = (_choice + Choices.Count - 1) % Choices.Count;
                if (keyboard.downArrowKey.wasPressedThisFrame) _choice = (_choice + 1) % Choices.Count;
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    _menuOpen = false;
                    Ask(MessageType.AskDisguise, Choices[_choice]);
                }
            }
            if (keyboard[Preferences.VoiceKey].wasPressedThisFrame) Ask(MessageType.AskVoice, 0);
        }

        internal static void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            _text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _title ??= new GUIStyle(_text) { fontStyle = FontStyle.Bold };
            float unit = Screen.height / 1080f;
            _text.fontSize = Mathf.Max(12, Mathf.RoundToInt(22 * unit));
            _title.fontSize = Mathf.Max(13, Mathf.RoundToInt(26 * unit));
            float line = 36 * unit, width = 760 * unit, left = (Screen.width - width) / 2;

            if (Now < _noticeUntil) Panel(new Rect(left, 110 * unit, width, line * 2), _notice, _title);
            if (!_iAmMimic || !GameAccess.InDungeon) return;

            Panel(new Rect(left, 60 * unit, width, line), Status(), _text);
            if (!_menuOpen) return;
            float top = 220 * unit;
            Panel(new Rect(left, top, width, line), $"Mimic who?  Up/Down to choose, Enter to confirm, {Preferences.DisguiseKey} to close", _text);
            for (int i = 0; i < Choices.Count; i++)
                Panel(new Rect(left, top + line * (i + 1), width, line), (i == _choice ? "> " : "") + GameAccess.Name(Choices[i]), i == _choice ? _title : _text);
        }

        private static string Status()
        {
            if (_target != 0) return $"Mimicking {GameAccess.Name(_target)}   |   {Preferences.VoiceKey}: voice line   |   {Preferences.DisguiseKey}: stop";
            if (Now < _readyAt) return $"You are the mimic   |   Next disguise in {Math.Ceiling(_readyAt - Now)}";
            return $"You are the mimic   |   {Preferences.DisguiseKey}: mimic a player";
        }

        private static void Panel(Rect area, string text, GUIStyle style)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.65f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
            style.Draw(area, text, false, false, false, false);
            GUI.color = old;
        }

        private static void OpenMenu()
        {
            Choices.Clear();
            Choices.AddRange(Seen.OrderBy(GameAccess.Name));
            _choice = 0;
            _menuOpen = Choices.Count > 0;
            if (!_menuOpen) Notify("There is nobody to mimic.", 3);
        }

        private static void Ask(MessageType type, ulong target) => Network.AskHost(new WireMessage(type, _round, target, 0));

        private static void Notify(string text, double seconds)
        {
            _notice = text;
            _noticeUntil = Now + seconds;
        }

        /// <summary>
        /// Uses the voice source each player carries for replays. Live speech has its own source, which must stay untouched.
        /// </summary>
        private static void PlayLine(ulong speaker, long clipId)
        {
            var actor = GameAccess.Actor(_mimic);
            var source = actor != null ? GameAccess.SpareVoice(actor) : null;
            var voice = GameAccess.Voice;
            if (source == null || voice == null || !voice.TryGetSpeechEventArchiveBySteamID(speaker, out var archive))
            {
                MelonLogger.Warning("[Mimesis Infection] Could not play a voice line: no voice source or recordings.");
                return;
            }
            var line = archive.GetSpeechEventPool().FirstOrDefault(e => e.Id == clipId);
            var clip = line == null ? null : VoiceManager.CreateAudioClip(line);
            if (clip == null)
            {
                MelonLogger.Warning("[Mimesis Infection] Could not play a voice line: this recording has not reached you.");
                return;
            }
            if (source.TryGetComponent<AudioSourceFilterController>(out var filters))
            {
                filters.Set3DEffect(true);
                filters.PlayAudioClip(clip, false);
                return;
            }
            source.spatialBlend = 1;
            source.loop = false;
            source.clip = clip;
            source.Play();
        }

        /// <summary>Mutes the mimic's own microphone, then puts back whatever it was before.</summary>
        private static void Mute(bool on)
        {
            if (on == _muted) return;
            var network = DissonanceFishNetComms.Instance;
            var comms = network != null ? network.Comms : null;
            if (comms == null)
            {
                _muted = false;
                return;
            }
            if (on) _micWasMuted = comms.IsMuted;
            comms.IsMuted = on || _micWasMuted;
            _muted = on;
        }

        private static void WarnAboutKeys()
        {
            var input = GameAccess.Input;
            if (input == null) return;
            foreach (var key in new[] { Preferences.DisguiseKey, Preferences.VoiceKey })
                foreach (InputAction action in Enum.GetValues(typeof(InputAction)))
                {
                    string? bound = null;
                    try { bound = input.GetKeyBind(action); }
                    catch (NullReferenceException) { } // The game has no entry for this action.
                    if (bound == null || !bound.Split(',', ';', '/', ' ').Any(b => b.Equals(key.ToString(), StringComparison.OrdinalIgnoreCase))) continue;
                    MelonLogger.Warning($"[Mimesis Infection] The {key} key is also used by the game for {action}. Change it under Infection_Keys in UserData/MelonPreferences.cfg.");
                }
        }

        private static string Explain(RefuseReason reason) => reason switch
        {
            RefuseReason.BadTarget => "You can't mimic that player.",
            RefuseReason.AlreadyDisguised => "You are already disguised.",
            RefuseReason.NotDisguised => "Mimic someone first.",
            RefuseReason.Cooldown => "Not ready yet.",
            RefuseReason.NoVoiceLines => "No voice lines from this player yet.",
            _ => "You can't do that right now.",
        };

        private static string Explain(Outcome outcome, string mimic) => outcome switch
        {
            Outcome.MimicWins => $"The mimic wins. It was {mimic}.",
            Outcome.MimicKilled => $"Survivors win. {mimic} was the mimic.",
            Outcome.SurvivorEscaped => $"Survivors escaped and win. {mimic} was the mimic.",
            _ => $"The mimic left the game. It was {mimic}.",
        };
    }
}
