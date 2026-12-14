using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RoadforHead.Core
{
    /// <summary>
    /// Bulletproof dual-backend input helper.
    /// Uses Legacy Input Manager API AND seamlessly merges Unity Input System Keyboard/Mouse input
    /// so controls work immediately even if Unity Editor has not yet been restarted after switching
    /// activeInputHandler to Both.
    /// </summary>
    public static class GameInput
    {
        private static bool _legacyDisabledAtRuntime;

        public static float Horizontal()
        {
            float val = 0f;

#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyDisabledAtRuntime)
            {
                try
                {
                    val = Input.GetAxisRaw("Horizontal");
                }
                catch (InvalidOperationException)
                {
                    _legacyDisabledAtRuntime = true;
                }
            }
#endif

#if ENABLE_INPUT_SYSTEM
            if (Mathf.Abs(val) < 0.05f && Keyboard.current != null)
            {
                var kb = Keyboard.current;
                float kbVal = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbVal -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbVal += 1f;
                if (Mathf.Abs(kbVal) > 0.05f) val = kbVal;
            }
#endif
            return val;
        }

        public static float Vertical()
        {
            float val = 0f;

#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyDisabledAtRuntime)
            {
                try
                {
                    val = Input.GetAxisRaw("Vertical");
                }
                catch (InvalidOperationException)
                {
                    _legacyDisabledAtRuntime = true;
                }
            }
#endif

#if ENABLE_INPUT_SYSTEM
            if (Mathf.Abs(val) < 0.05f && Keyboard.current != null)
            {
                var kb = Keyboard.current;
                float kbVal = 0f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbVal -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbVal += 1f;
                if (Mathf.Abs(kbVal) > 0.05f) val = kbVal;
            }
#endif
            return val;
        }

        public static bool JumpDown()
        {
            bool pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= SafeLegacy(() => Input.GetKeyDown(KeyCode.Space));
#endif
#if ENABLE_INPUT_SYSTEM
            pressed |= Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#endif
            return pressed;
        }

        public static bool EchoStrikeDown()
        {
            bool pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= SafeLegacy(() => Input.GetKeyDown(KeyCode.Q));
#endif
#if ENABLE_INPUT_SYSTEM
            pressed |= Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#endif
            return pressed;
        }

        public static bool JumpHeld()
        {
            bool held = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            held |= SafeLegacy(() => Input.GetKey(KeyCode.Space));
#endif
#if ENABLE_INPUT_SYSTEM
            held |= Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
#endif
            return held;
        }

        public static bool JumpUp()
        {
            bool released = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            released |= SafeLegacy(() => Input.GetKeyUp(KeyCode.Space));
#endif
#if ENABLE_INPUT_SYSTEM
            released |= Keyboard.current != null && Keyboard.current.spaceKey.wasReleasedThisFrame;
#endif
            return released;
        }

        public static bool AttackDown()
        {
            bool pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= SafeLegacy(() => Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Z) || Input.GetMouseButtonDown(0));
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                pressed |= Keyboard.current.jKey.wasPressedThisFrame || Keyboard.current.zKey.wasPressedThisFrame;
            if (Mouse.current != null)
                pressed |= Mouse.current.leftButton.wasPressedThisFrame;
#endif
            return pressed;
        }

        public static bool AttackHeld()
        {
            bool held = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            held |= SafeLegacy(() => Input.GetKey(KeyCode.J) || Input.GetKey(KeyCode.Z) || Input.GetMouseButton(0));
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                held |= Keyboard.current.jKey.isPressed || Keyboard.current.zKey.isPressed;
            if (Mouse.current != null)
                held |= Mouse.current.leftButton.isPressed;
#endif
            return held;
        }

        public static bool AttackUp()
        {
            bool released = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            released |= SafeLegacy(() => Input.GetKeyUp(KeyCode.J) || Input.GetKeyUp(KeyCode.Z) || Input.GetMouseButtonUp(0));
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                released |= Keyboard.current.jKey.wasReleasedThisFrame || Keyboard.current.zKey.wasReleasedThisFrame;
            if (Mouse.current != null)
                released |= Mouse.current.leftButton.wasReleasedThisFrame;
#endif
            return released;
        }

        public static bool TetherDown()
        {
            bool pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= SafeLegacy(() => Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.X) || Input.GetMouseButtonDown(1));
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                pressed |= Keyboard.current.kKey.wasPressedThisFrame || Keyboard.current.xKey.wasPressedThisFrame;
            if (Mouse.current != null)
                pressed |= Mouse.current.rightButton.wasPressedThisFrame;
#endif
            return pressed;
        }

        public static bool DashDown()
        {
            bool pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= SafeLegacy(() => Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.C));
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                pressed |= Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame;
#endif
            return pressed;
        }

        public static bool ParryDown()
        {
            bool pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= SafeLegacy(() => Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F));
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                pressed |= Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame;
#endif
            return pressed;
        }

        public static bool InteractDown()
        {
            bool pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= SafeLegacy(() => Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow));
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                pressed |= Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame ||
                           Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame;
#endif
            return pressed;
        }

        public static bool SkipCutsceneDown()
        {
            bool pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= SafeLegacy(() => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return));
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                pressed |= Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame;
#endif
            return pressed;
        }

        public static bool FocusHealHeld()
        {
            bool held = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            held |= SafeLegacy(() => Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.V));
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                held |= Keyboard.current.qKey.isPressed || Keyboard.current.vKey.isPressed;
#endif
            return held;
        }

        public static int DevTeleportKeyDown()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (SafeLegacy(() => Input.GetKeyDown(KeyCode.F1))) return 1;
            if (SafeLegacy(() => Input.GetKeyDown(KeyCode.F2))) return 2;
            if (SafeLegacy(() => Input.GetKeyDown(KeyCode.F3))) return 3;
            if (SafeLegacy(() => Input.GetKeyDown(KeyCode.F4))) return 4;
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.f1Key.wasPressedThisFrame) return 1;
                if (Keyboard.current.f2Key.wasPressedThisFrame) return 2;
                if (Keyboard.current.f3Key.wasPressedThisFrame) return 3;
                if (Keyboard.current.f4Key.wasPressedThisFrame) return 4;
            }
#endif
            return 0;
        }

        private static bool SafeLegacy(Func<bool> check)
        {
            if (_legacyDisabledAtRuntime) return false;
            try
            {
                return check();
            }
            catch (InvalidOperationException)
            {
                _legacyDisabledAtRuntime = true;
                return false;
            }
        }
    }
}
