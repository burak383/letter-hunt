using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LetterHunt
{
    /// <summary>Klavye, fare, gamepad ve dokunmatik girdisini tek yerde toplar.</summary>
    public class GameInput
    {
        // Dokunmatik arayüz bu alanları doldurur (bkz. TouchControls)
        public Vector2 TouchMove, TouchLook;
        public bool TouchSneak, TouchSprint, TouchJump, TouchUse, TouchCatch, TouchAbility, TouchSecond, TouchBoost;
        public int TouchEmote;

        public Vector2 Move, Look;
        public bool Sneak, Shoulder, Overview, Sprint, Jump, Use, Catch, Ability, Second, Boost, Board, Menu, Enter, Backspace;
        public bool UsePressed;
        public int Emote;
        bool usedBefore;
        public string Typed = "";

#if ENABLE_INPUT_SYSTEM
        string buffer = "";
        Keyboard hooked;
        void OnText(char c) { buffer += c; }

        public void Dispose() { if (hooked != null) hooked.onTextInput -= OnText; hooked = null; }

        public void Poll()
        {
            var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
            if (k != hooked)
            {
                if (hooked != null) hooked.onTextInput -= OnText;
                hooked = k;
                if (k != null) k.onTextInput += OnText;
            }
            Clear();
            Typed = buffer; buffer = "";
            if (k != null)
            {
                Move.x += (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                Move.y += (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
                Sprint |= k.leftShiftKey.isPressed;
                Sneak |= k.leftCtrlKey.isPressed || k.cKey.isPressed;
                Shoulder |= k.vKey.wasPressedThisFrame;
                Overview |= k.mKey.wasPressedThisFrame;
                Jump |= k.spaceKey.wasPressedThisFrame;
                Use |= k.eKey.isPressed;
                Ability |= k.qKey.wasPressedThisFrame;
                Second |= k.rKey.wasPressedThisFrame;
                Boost |= k.fKey.wasPressedThisFrame;
                Board |= k.tabKey.wasPressedThisFrame;
                Menu |= k.escapeKey.wasPressedThisFrame;
                Enter |= k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
                Backspace |= k.backspaceKey.wasPressedThisFrame;
            }
            if (m != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Look += m.delta.ReadValue() * 0.11f;
                Catch |= m.leftButton.wasPressedThisFrame;
            }
            if (g != null)
            {
                Move += g.leftStick.ReadValue();
                Look += g.rightStick.ReadValue() * (Time.deltaTime * 170f);
                Sprint |= g.leftTrigger.isPressed || g.leftStickButton.isPressed;
                Sneak |= g.leftShoulder.isPressed;
                Shoulder |= g.rightStickButton.wasPressedThisFrame;
                Jump |= g.buttonSouth.wasPressedThisFrame;
                Use |= g.buttonWest.isPressed;
                Catch |= g.rightTrigger.wasPressedThisFrame;
                Ability |= g.buttonNorth.wasPressedThisFrame;
                Second |= g.buttonEast.wasPressedThisFrame;
                Boost |= g.rightShoulder.wasPressedThisFrame;
                Board |= g.selectButton.wasPressedThisFrame;
                Menu |= g.startButton.wasPressedThisFrame;
            }
            Touch();
        }
#else
        public void Dispose() { }

        public void Poll()
        {
            Clear();
            Typed = Input.inputString;
            Move += new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            Sprint |= Input.GetKey(KeyCode.LeftShift);
            Sneak |= Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
            Shoulder |= Input.GetKeyDown(KeyCode.V);
            Overview |= Input.GetKeyDown(KeyCode.M);
            Jump |= Input.GetKeyDown(KeyCode.Space);
            Use |= Input.GetKey(KeyCode.E);
            Ability |= Input.GetKeyDown(KeyCode.Q);
            Second |= Input.GetKeyDown(KeyCode.R);
            Boost |= Input.GetKeyDown(KeyCode.F);
            Board |= Input.GetKeyDown(KeyCode.Tab);
            Menu |= Input.GetKeyDown(KeyCode.Escape);
            Enter |= Input.GetKeyDown(KeyCode.Return);
            Backspace |= Input.GetKeyDown(KeyCode.Backspace);
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Look += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 2.2f;
                Catch |= Input.GetMouseButtonDown(0);
            }
            Touch();
        }
#endif

        void Clear()
        {
            Move = Look = Vector2.zero;
            Sneak = Shoulder = Overview = Sprint = Jump = Use = Catch = Ability = Second = Boost = Board = Menu = Enter = Backspace = false;
        }

        void Touch()
        {
            Move = Vector2.ClampMagnitude(Move + TouchMove, 1f);
            Look += TouchLook; TouchLook = Vector2.zero;
            Sprint |= TouchSprint || TouchMove.magnitude > 0.97f;
            Sneak |= TouchSneak;
            Use |= TouchUse;
            Jump |= TouchJump; TouchJump = false;
            Catch |= TouchCatch; TouchCatch = false;
            Ability |= TouchAbility; TouchAbility = false;
            Second |= TouchSecond; TouchSecond = false;
            Boost |= TouchBoost; TouchBoost = false;
            UsePressed = Use && !usedBefore; usedBefore = Use;
            Emote = TouchEmote; TouchEmote = 0;
            foreach (char c in Typed) if (c >= '1' && c <= '6') Emote = c - '0';
        }
    }
}
