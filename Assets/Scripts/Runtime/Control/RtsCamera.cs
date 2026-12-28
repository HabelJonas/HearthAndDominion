using UnityEngine;
using UnityEngine.InputSystem;

namespace HearthAndDominion
{
    /// <summary>Move with WASD, arrows or the screen edge, zoom with the wheel. Turn with Q and E, tilt with Page Up and Page Down, or do both with the middle mouse button held down. With Shift that button pulls the land along.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RtsCamera : MonoBehaviour
    {
        public float MinDistance = 32, MaxDistance = 210; public bool EdgeScroll = true;
        Vector3 pivot, wantedPivot; float yaw = 25, wantedYaw = 25, distance = 95, wantedDistance = 95; Vector2 lastMouse; float tilt, wantedTilt; bool swings;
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
        /// <summary>How much flatter (below 0) or steeper than usual the camera looks down, in degrees.</summary>
        public float Tilt => tilt;
        /// <summary>How steeply it looks down right now. Close to the ground it may look almost along it, from far above not, because then half of the world would be in the picture.</summary>
        public float Pitch => PitchFor(distance, tilt); const float Steepest = 82;
        static float Near(float distance, float close, float far) => Mathf.Lerp(close, far, Mathf.InverseLerp(32, 210, distance));
        static float Usual(float distance) => Near(distance, 36, 56); static float Flattest(float distance) => Near(distance, 9, 24);
        static float PitchFor(float distance, float tilt) => Mathf.Clamp(Usual(distance) + tilt, Flattest(distance), Steepest);
        /// <summary>Turns by so many degrees, softly.</summary>
        public void Turn(float degrees) => wantedYaw += degrees;
        /// <summary>Turns the shortest way until this direction is at the top of the screen: 0 is north, 90 east.</summary>
        public void Face(float direction) => wantedYaw = yaw + Mathf.DeltaAngle(yaw, direction);
        /// <summary>Flatter or steeper. What goes beyond the limits is forgotten, so that the way back begins at once.</summary>
        public void Lean(float degrees) => wantedTilt = Mathf.Clamp(wantedTilt + degrees, Flattest(wantedDistance) - Usual(wantedDistance), Steepest - Usual(wantedDistance));
        /// <summary>The camera as it was at the beginning.</summary>
        public void Straighten() { Face(25); wantedTilt = 0; }

        public void Focus(Vector3 p, bool instant = false) { p.y = 0; wantedPivot = Clamp(p); if (instant) { pivot = wantedPivot; Apply(); } }
        public void Look(float newYaw, float newDistance, float newTilt = 0) { yaw = wantedYaw = newYaw; distance = wantedDistance = newDistance; tilt = wantedTilt = newTilt; Apply(); }
        static Vector3 Clamp(Vector3 p) { float e = IslandMap.Half - 20; return new Vector3(Mathf.Clamp(p.x, -e, e), 0, Mathf.Clamp(p.z, -e, e)); }

        void LateUpdate()
        {
            HoldPointer(); float dt = Time.unscaledDeltaTime; var k = Keyboard.current; var m = Mouse.current;
            if (Free && m != null) { lastMouse = m.position.ReadValue(); swings = false; } // the wheel scrolls the list and letters are typed
            else if (k != null && m != null)
            {
                Vector2 move = default, mouse = m.position.ReadValue();
                if (k.wKey.isPressed || k.upArrowKey.isPressed) move.y++; if (k.sKey.isPressed || k.downArrowKey.isPressed) move.y--;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) move.x++; if (k.aKey.isPressed || k.leftArrowKey.isPressed) move.x--;
                bool inside = mouse.x >= 0 && mouse.y >= 0 && mouse.x <= Screen.width && mouse.y <= Screen.height;
                float edge = Mathf.Max(6, Screen.height * .007f); if (EdgeScroll && Settings.EdgeScroll && Application.isFocused && !Free && Time.timeScale > 0 && !m.middleButton.isPressed) { if (mouse.x < edge) move.x--; if (mouse.x > Screen.width - 1 - edge) move.x++; if (mouse.y < edge) move.y--; if (mouse.y > Screen.height - 1 - edge) move.y++; }
                var turn = Quaternion.Euler(0, yaw, 0); wantedPivot += turn * new Vector3(move.x, 0, move.y) * (distance * Mathf.Lerp(.45f, 1.65f, Settings.CameraSpeed) * dt);
                if (m.middleButton.wasPressedThisFrame) swings = !k.shiftKey.isPressed; if (!m.middleButton.isPressed) swings = false; else if (!m.middleButton.wasPressedThisFrame) { var d = mouse - lastMouse; if (swings) { Turn(d.x * 200 / Screen.height); Lean(-d.y * 75 / Screen.height); } else wantedPivot -= turn * new Vector3(d.x, 0, d.y * 1.3f) * (distance / Screen.height * 1.1f); }
                lastMouse = mouse;
                if (k.qKey.isPressed) Turn(95 * dt); if (k.eKey.isPressed) Turn(-95 * dt); if (k.pageUpKey.isPressed) Lean(45 * dt); if (k.pageDownKey.isPressed) Lean(-45 * dt); if (k.homeKey.wasPressedThisFrame) Straighten();
                float scroll = m.scroll.ReadValue().y; if (inside && Mathf.Abs(scroll) > .01f) wantedDistance = Mathf.Clamp(wantedDistance * Mathf.Exp(-Mathf.Sign(scroll) * .13f), MinDistance, MaxDistance);
                wantedPivot = Clamp(wantedPivot);
            }
            float blend = 1 - Mathf.Exp(-12 * dt); pivot = Vector3.Lerp(pivot, wantedPivot, blend); yaw = Mathf.Lerp(yaw, wantedYaw, blend); distance = Mathf.Lerp(distance, wantedDistance, blend); tilt = Mathf.Lerp(tilt, wantedTilt, blend); Apply();
        }

        /// <summary>So far above the ground the camera stays at least.</summary>
        const float Clear = 3.5f;
        void Apply()
        {
            var p = pivot; var map = Game.Current ? Game.Current.Map : null; if (map != null) p.y = Mathf.Max(0, map.HeightAt(p)) * .6f;
            var rotation = Quaternion.Euler(Pitch, yaw, 0); var eye = p - rotation * Vector3.forward * distance; if (map != null) { float low = Mathf.Max(0, map.HeightAt(eye)) + Clear; if (eye.y < low) { eye.y = low; rotation = Quaternion.LookRotation(p - eye); } } // a hill behind the camera lifts it, and it still looks at the same place
            transform.SetPositionAndRotation(eye, rotation);
        }
    }
}
