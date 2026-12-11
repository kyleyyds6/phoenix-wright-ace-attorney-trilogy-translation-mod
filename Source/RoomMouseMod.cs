using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(PwaatRoomMouse.RoomMouseMod), "PWAAT Room Mouse", "1.0.0", "Codex")]
[assembly: MelonProcess("PWAAT")]
namespace PwaatRoomMouse {
    public sealed class RoomMouseMod : MelonMod {
        public override void OnInitializeMelon() {
            LoggerInstance.Msg("Room investigation mouse follow ready.");
        }
    }

    internal static class Lens {
        private static readonly Action<inspectCtrl, Vector3> move =
            (Action<inspectCtrl, Vector3>)Delegate.CreateDelegate(typeof(Action<inspectCtrl, Vector3>),
                AccessTools.Method(typeof(inspectCtrl), "UpdateTouchCursorPosition", new Type[] {typeof(Vector3)}));
        private static readonly Action<inspectCtrl> refresh =
            (Action<inspectCtrl>)Delegate.CreateDelegate(typeof(Action<inspectCtrl>),
                AccessTools.Method(typeof(inspectCtrl), "Set_InspectCursor"));

        private static bool supplyingPosition;
        private static Vector3 position;
        public static void Follow(inspectCtrl room) {
            if (!HoverPointer.TryPosition(room, out position)) return;
            supplyingPosition = true;
            try { move(room, position); }
            finally { supplyingPosition = false; }
            refresh(room);
        }

        public static Vector3 ReadPosition() {
            return supplyingPosition ? position : TouchUtility.GetTouchPosition();
        }
    }

    [HarmonyPatch(typeof(inspectCtrl), "UpdateTouchCursorPosition")]
    internal static class ReadHoverPosition {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            var read = AccessTools.Method(typeof(TouchUtility), "GetTouchPosition", Type.EmptyTypes);
            int matches = 0;
            foreach (var instruction in instructions) {
                if (instruction.Calls(read)) {
                    instruction.operand = AccessTools.Method(typeof(Lens), "ReadPosition");
                    matches++;
                }
                yield return instruction;
            }
            if (matches != 1) throw new InvalidOperationException("Unsupported investigation coordinate routine.");
        }
    }

    [HarmonyPatch]
    internal static class IdleInvestigation {
        private static readonly Type iterator = AccessTools.Inner(typeof(inspectCtrl), "<CoroutinePlay>c__Iterator0");
        private static MethodBase TargetMethod() { return AccessTools.Method(iterator, "MoveNext"); }
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            // The idle branch clears both velocity components before yielding.
            var code = new List<CodeInstruction>(instructions);
            var x = AccessTools.Field(typeof(inspectCtrl), "speed_x_");
            var y = AccessTools.Field(typeof(inspectCtrl), "speed_y_");
            var room = AccessTools.Field(iterator, "$this");
            int matches = 0;
            for (int i = 0; i < code.Count; i++) {
                yield return code[i];
                if (i < 7 || i+3 >= code.Count || code[i+1].opcode != OpCodes.Ldarg_0 ||
                    code[i+2].opcode != OpCodes.Ldnull || code[i+3].opcode != OpCodes.Stfld ||
                    !AccessTools.Field(iterator, "$current").Equals(code[i+3].operand) || code[i].opcode != OpCodes.Stfld || !y.Equals(code[i].operand) ||
                    code[i-4].opcode != OpCodes.Stfld || !x.Equals(code[i-4].operand) ||
                    code[i-1].opcode != OpCodes.Ldc_R4 || !0f.Equals(code[i-1].operand) ||
                    code[i-5].opcode != OpCodes.Ldc_R4 || !0f.Equals(code[i-5].operand) ||
                    !room.Equals(code[i-2].operand) || !room.Equals(code[i-6].operand)) continue;
                matches++;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Ldfld, room);
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Lens), "Follow"));
            }
            if (matches != 1) throw new InvalidOperationException("Unsupported room investigation loop: " + matches + " idle branches.");
        }
    }
}
