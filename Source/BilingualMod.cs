using System;
using HarmonyLib;
using MelonLoader;

[assembly: MelonInfo(typeof(PwaatBilingual.BilingualMod), "PWAAT Bilingual Dialogue", "1.0.0", "Codex")]
[assembly: MelonProcess("PWAAT")]
namespace PwaatBilingual {
    public sealed class BilingualMod : MelonMod {
        public override void OnInitializeMelon() {
            LoggerInstance.Msg("Dialogue toggle ready: F8 or left-stick click.");
        }
        public override void OnSceneWasInitialized(int index, string name) {
            var board = messageBoardCtrl.instance;
            if (board) Toggle.Attach(board);
        }
    }

    [HarmonyPatch(typeof(messageBoardCtrl), "Awake")]
    internal static class AttachDisplay {
        private static void Postfix(messageBoardCtrl __instance) {
            Toggle.Attach(__instance);
        }
    }

    [HarmonyPatch(typeof(MessageSystem), "SetCharacter", new Type[] { typeof(MessageWork) })]
    internal static class TrackDialogue {
        private static void Prefix(MessageWork __0) {
            Toggle.Printed(__0);
        }
    }
}
