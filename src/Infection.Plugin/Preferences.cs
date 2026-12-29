using System;
using Infection.Core;
using MelonLoader;
using UnityEngine.InputSystem;

namespace Infection.Plugin
{
    /// <summary>Saved in UserData/MelonPreferences.cfg.</summary>
    internal static class Preferences
    {
        private static MelonPreferences_Category _host = null!;
        private static MelonPreferences_Entry<string> _mode = null!;
        private static MelonPreferences_Entry<bool> _survivorDamage = null!, _allowWithoutMod = null!;
        private static MelonPreferences_Entry<int> _minPlayers = null!;
        private static MelonPreferences_Entry<float> _pickDelay = null!, _disguise = null!, _disguiseCooldown = null!, _voiceCooldown = null!;
        private static MelonPreferences_Entry<string> _disguiseKey = null!, _voiceKey = null!;

        internal static void Initialize()
        {
            var host = _host = MelonPreferences.CreateCategory("Infection_Host", "Infection (host only)");
            _mode = host.CreateEntry("GameMode", "Normal", "Game mode", "Normal or Infection. The main menu button changes this. Only the host's choice counts.");
            _minPlayers = host.CreateEntry("MinPlayers", 3, "Minimum players", "Rounds with fewer players run as normal. At least 2.");
            _pickDelay = host.CreateEntry("PickDelaySeconds", 30f, "Pick delay", "Seconds in the dungeon before the mimic is picked. At least 15.");
            _disguise = host.CreateEntry("DisguiseSeconds", 45f, "Disguise time", "How long a disguise lasts.");
            _disguiseCooldown = host.CreateEntry("DisguiseCooldownSeconds", 30f, "Disguise cooldown", "Wait after a disguise ends.");
            _voiceCooldown = host.CreateEntry("VoiceCooldownSeconds", 4f, "Voice cooldown", "Wait between voice lines.");
            _survivorDamage = host.CreateEntry("SurvivorsCanHurtEachOther", true, "Survivors can hurt each other", "If off, taking damage from a player gives the mimic away.");
            _allowWithoutMod = host.CreateEntry("AllowPlayersWithoutMod", false, "Allow players without the mod", "For testing only. Players without the mod can't be a working mimic or hear voice lines.");

            var mine = MelonPreferences.CreateCategory("Infection_Keys", "Infection (your keys)");
            _disguiseKey = mine.CreateEntry("DisguiseKey", "F", "Disguise key", "A key name such as F, G or F6.");
            _voiceKey = mine.CreateEntry("VoiceKey", "V", "Voice key", "A key name such as V, B or F7.");
        }

        internal static bool InfectionMode
        {
            get => string.Equals(_mode.Value, "Infection", StringComparison.OrdinalIgnoreCase);
            set
            {
                _mode.Value = value ? "Infection" : "Normal";
                _host.SaveToFile(false);
            }
        }

        internal static bool AllowPlayersWithoutMod => _allowWithoutMod.Value;
        internal static Key DisguiseKey => ParseKey(_disguiseKey.Value, Key.F);
        internal static Key VoiceKey => ParseKey(_voiceKey.Value, Key.V);

        internal static InfectionSettings HostSettings() => new InfectionSettings
        {
            MinPlayers = Math.Max(2, _minPlayers.Value),
            PickDelay = Math.Max(15, _pickDelay.Value),
            DisguiseDuration = Math.Max(1, _disguise.Value),
            DisguiseCooldown = Math.Max(0, _disguiseCooldown.Value),
            VoiceCooldown = Math.Max(0, _voiceCooldown.Value),
            SurvivorsCanHurtEachOther = _survivorDamage.Value,
        };

        private static Key ParseKey(string text, Key fallback)
            => Enum.TryParse(text, true, out Key key) && Enum.IsDefined(typeof(Key), key) && key != Key.None ? key : fallback;
    }
}
