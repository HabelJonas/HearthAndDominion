using UnityEngine;
using UnityEngine.InputSystem;

namespace HearthAndDominion
{
    /// <summary>Pan with WASD, arrows, middle mouse drag or the screen edge, rotate with Q and E, zoom with the wheel.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RtsCamera : MonoBehaviour
    {
        public float MinDistance = 32, MaxDistance = 210; public bool EdgeScroll = true;
        Vector3 pivot, wantedPivot; float yaw = 25, wantedYaw = 25, distance = 95, wantedDistance = 95; Vector2 lastMouse;
        /// <summary>The pointer stays inside the window while a match is running, so the screen edge always moves the camera.</summary>
        public bool LockPointer = true; bool locked; float relock;
        public bool PointerLocked => locked;
        void HoldPointer()
        {
            var game = Game.Current; bool want = LockPointer && Settings.LockPointer && Application.isFocused && game && game.Running && Time.timeScale > 0 && !Free; relock -= Time.unscaledDeltaTime;
            if (want == locked && !(want && Cursor.lockState != CursorLockMode.Confined && relock < 0)) return; locked = want; relock = .5f; Cursor.lockState = want ? CursorLockMode.Confined : CursorLockMode.None; Cursor.visible = true;
        }
        /// <summary>Menus and the end screen let the pointer go.</summary>
        [System.NonSerialized] public bool Free;
        void OnApplicationFocus(bool focus) { if (focus) { locked = false; relock = 0; } } // window managers drop the lock when another window is used
        void OnDisable() { Cursor.lockState = CursorLockMode.None; locked = false; }

        public Vector3 Pivot => pivot;
        public float Yaw => yaw;
        public float Distance => distance;

        public void Focus(Vector3 p, bool instant = false) { p.y = 0; wantedPivot = Clamp(p); if (instant) { pivot = wantedPivot; Apply(); } }
        public void Look(float newYaw, float newDistance) { yaw = wantedYaw = newYaw; distance = wantedDistance = newDistance; Apply(); }
        static Vector3 Clamp(Vector3 p) { float e = IslandMap.Half - 20; return new Vector3(Mathf.Clamp(p.x, -e, e), 0, Mathf.Clamp(p.z, -e, e)); }

        void LateUpdate()
        {
            HoldPointer(); float dt = Time.unscaledDeltaTime; var k = Keyboard.current; var m = Mouse.current;
            if (Free && m != null) lastMouse = m.position.ReadValue(); // the wheel scrolls the list and letters are typed
            else if (k != null && m != null)
            {
                Vector2 move = default, mouse = m.position.ReadValue();
                if (k.wKey.isPressed || k.upArrowKey.isPressed) move.y++; if (k.sKey.isPressed || k.downArrowKey.isPressed) move.y--;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) move.x++; if (k.aKey.isPressed || k.leftArrowKey.isPressed) move.x--;
                bool inside = mouse.x >= 0 && mouse.y >= 0 && mouse.x <= Screen.width && mouse.y <= Screen.height;
                float edge = Mathf.Max(6, Screen.height * .007f); if (EdgeScroll && Settings.EdgeScroll && Application.isFocused && !Free && Time.timeScale > 0 && !m.middleButton.isPressed) { if (mouse.x < edge) move.x--; if (mouse.x > Screen.width - 1 - edge) move.x++; if (mouse.y < edge) move.y--; if (mouse.y > Screen.height - 1 - edge) move.y++; }
                var turn = Quaternion.Euler(0, yaw, 0); wantedPivot += turn * new Vector3(move.x, 0, move.y) * (distance * Mathf.Lerp(.45f, 1.65f, Settings.CameraSpeed) * dt);
                if (m.middleButton.isPressed) { var d = mouse - lastMouse; wantedPivot -= turn * new Vector3(d.x, 0, d.y * 1.3f) * (distance / Screen.height * 1.1f); }
                lastMouse = mouse;
                if (k.qKey.isPressed) wantedYaw += 95 * dt; if (k.eKey.isPressed) wantedYaw -= 95 * dt;
                float scroll = m.scroll.ReadValue().y; if (inside && Mathf.Abs(scroll) > .01f) wantedDistance = Mathf.Clamp(wantedDistance * Mathf.Exp(-Mathf.Sign(scroll) * .13f), MinDistance, MaxDistance);
                wantedPivot = Clamp(wantedPivot);
            }
            float blend = 1 - Mathf.Exp(-12 * dt); pivot = Vector3.Lerp(pivot, wantedPivot, blend); yaw = Mathf.Lerp(yaw, wantedYaw, blend); distance = Mathf.Lerp(distance, wantedDistance, blend); Apply();
        }

        void Apply()
        {
            float pitch = Mathf.Lerp(36, 56, Mathf.InverseLerp(MinDistance, MaxDistance, distance)); var p = pivot; var map = Game.Current ? Game.Current.Map : null; if (map != null) p.y = Mathf.Max(0, map.HeightAt(p)) * .6f;
            var rotation = Quaternion.Euler(pitch, yaw, 0); transform.SetPositionAndRotation(p - rotation * Vector3.forward * distance, rotation);
        }
    }
}
