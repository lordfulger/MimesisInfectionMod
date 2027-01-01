using System;
using MelonLoader;

[assembly: MelonInfo(typeof(Infection.Plugin.InfectionMod), "Mimesis Infection", Infection.Plugin.InfectionMod.VersionText, "Lordfulger", "https://github.com/lordfulger/MimesisInfectionMod")]
[assembly: MelonGame("ReLUGames", "MIMESIS")]

namespace Infection.Plugin
{
    public sealed class InfectionMod : MelonMod
    {
        public const string VersionText = "0.1.0";

        /// <summary>Everyone in a lobby must have the same number. Raise it when messages or rules change.</summary>
        internal const ulong LobbyVersion = 1;

        private static float _nextErrorLog;

        // MelonLoader applies the Harmony patches in this assembly by itself.
        public override void OnInitializeMelon() => Preferences.Initialize();

        public override void OnUpdate()
        {
            Guard(Network.Update);
            Guard(HostSession.Update);
            Guard(ClientSession.Update);
        }

        public override void OnGUI() => Guard(ClientSession.Draw);

        /// <summary>Keeps a fault in this mod from reaching the game, without flooding the log.</summary>
        internal static void Guard(Action action)
        {
            try { action(); }
            catch (Exception e) { LogError(e); }
        }

        internal static void LogError(Exception e)
        {
            float now = UnityEngine.Time.realtimeSinceStartup;
            if (now < _nextErrorLog) return;
            _nextErrorLog = now + 5f;
            MelonLogger.Error($"[Mimesis Infection] {e}");
        }
    }
}
