using UnityEngine;

namespace PwaatRoomMouse {
    public sealed class HoverPointer : MonoBehaviour {
        private inspectCtrl room;
        private bool hidingArrow;
        private Vector3 lastPosition;
        private float lastRoomTick;

        private static bool OverRoom(inspectCtrl room, Vector3 position) {
            if (!Application.isFocused || !room || !room.active || !room.is_play ||
                room.select_animation_playing || bgCtrl.instance.is_slider ||
                autoPlayCtrl.instance.isStoryMode() || (optionCtrl.instance && optionCtrl.instance.is_open) ||
                (fadeCtrl.instance && !fadeCtrl.instance.is_end)) return false;
            var system = systemCtrl.instance;
            var uv = system.ScreenToViewportPoint(position);
            if (uv.x < 0 || uv.x >= 1 || uv.y < 0 || uv.y >= 1) return false;
            float guideStart = system.ScreenWidth - keyGuideCtrl.instance.GetGuideWidth() - keyGuideCtrl.instance.guide_space;
            return uv.x * system.ScreenWidth < guideStart || (uv.y - 0.5f) * system.ScreenHeight >= -400f;
        }
        public static bool TryPosition(inspectCtrl room, out Vector3 position) {
            position = Input.mousePosition;
            if (!OverRoom(room, position)) return false;
            var pointer = room.GetComponent<HoverPointer>();
            if (!pointer) {
                pointer = room.gameObject.AddComponent<HoverPointer>();
                pointer.room = room;
            }
            pointer.lastRoomTick = Time.unscaledTime;
            bool reposition = !pointer.hidingArrow || position != pointer.lastPosition;
            pointer.lastPosition = position;
            pointer.hidingArrow = true;
            if (Cursor.visible) Cursor.visible = false;
            return reposition && !Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0) && !Input.GetMouseButton(1);
        }
        private void LateUpdate() {
            if (!hidingArrow) return;
            if (!OverRoom(room, Input.mousePosition) || Time.unscaledTime - lastRoomTick > 0.35f) {
                Release();
                return;
            }
            // The game's cursor monitor can show the OS pointer again after mouse movement.
            if (Cursor.visible) Cursor.visible = false;
        }
        private void Release() {
            if (!hidingArrow) return;
            hidingArrow = false;
            Cursor.visible = true;
        }
        private void OnApplicationFocus(bool focused) { if (!focused) Release(); }
        private void OnDisable() { Release(); }
        private void OnDestroy() { Release(); }
    }
}
