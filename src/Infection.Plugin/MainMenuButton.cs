using HarmonyLib;
using MelonLoader;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Infection.Plugin
{
    /// <summary>Adds a game mode button to the main menu by copying one of the game's own, so it matches.</summary>
    [HarmonyPatch(typeof(UIPrefab_MainMenu), "Start")]
    internal static class MainMenuButton
    {
        private const string Name = "InfectionGameMode";

        private static void Postfix(UIPrefab_MainMenu __instance) => InfectionMod.Guard(() => Add(__instance));

        private static void Add(UIPrefab_MainMenu menu)
        {
            var first = menu.UE_UI_MenuTextButton_Start;
            var second = menu.UE_UI_MenuTextButton_SteamInventory;
            var model = menu.UE_UI_MenuTextButton_Settings;
            if (first == null || second == null || model == null)
            {
                MelonLogger.Warning("[Mimesis Infection] Main menu buttons not found. Set GameMode in UserData/MelonPreferences.cfg instead.");
                return;
            }
            var parent = first.transform.parent;
            if (parent.Find(Name) != null) return;

            var button = Object.Instantiate(model, parent);
            button.name = Name;
            // A new event drops the copied button's click action.
            button.onClick = new Button.ButtonClickedEvent();
            // This component would put the original translated label back.
            foreach (var translator in button.GetComponentsInChildren<UIApplyL10N>(true)) Object.DestroyImmediate(translator);
            if (parent.GetComponent<LayoutGroup>() != null)
            {
                button.transform.SetSiblingIndex(first.transform.GetSiblingIndex());
            }
            else
            {
                // Without automatic layout, sit one step above the first button.
                var top = (RectTransform)first.transform;
                var next = (RectTransform)second.transform;
                var mine = (RectTransform)button.transform;
                mine.anchorMin = top.anchorMin;
                mine.anchorMax = top.anchorMax;
                mine.pivot = top.pivot;
                mine.anchoredPosition = top.anchoredPosition + (top.anchoredPosition - next.anchoredPosition);
            }

            var label = button.GetComponentInChildren<TMP_Text>(true);
            Show(label);
            button.onClick.AddListener(() => InfectionMod.Guard(() =>
            {
                Preferences.InfectionMode = !Preferences.InfectionMode;
                Show(label);
            }));
        }

        private static void Show(TMP_Text label)
        {
            if (label != null) label.text = Preferences.InfectionMode ? "MODE: INFECTION" : "MODE: NORMAL";
        }
    }
}
