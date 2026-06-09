using UnityEngine;
using UnityEngine.InputSystem;

// GameInput — handles input from multiple sources (keyboard, gamepad, custom Arduino panel) and provides a unified static API for the rest of the game to read the current input state without needing to worry about where it comes from. It also auto-detects gamepad input when in Auto mode, so you can plug in a controller mid-session and have it take over without needing to restart the game or change settings.

public enum InputSource { Auto, Keyboard, Gamepad, CustomPanel }

public class GameInput : MonoBehaviour
{
    [Header("Input source")]
    [Tooltip("Leave as Auto for keyboard/gamepad auto-detection. Set to CustomPanel when Arduino is connected.")]
    public InputSource source = InputSource.Auto;

    [Header("Serial reader (CustomPanel only)")]
    public GalagaController panel;

    // static API — current input state for the rest of the game to read each frame without needing to manage the source or worry about timing issues. FireDown is true only on the frame the button is pressed, so it's safe to trigger single-fire actions without needing extra state management.
    public static int  MoveX        { get; private set; }
    public static int  MoveY        { get; private set; }
    public static bool FireHeld     { get; private set; }
    public static bool FireDown     { get; private set; }
    public static bool PausePressed { get; private set; }
    public static bool ResetPressed { get; private set; }

    // what source is actually active this frame (after resolution) 
    public static InputSource ActiveSource { get; private set; }

    private bool _prevFire, _prevPause, _prevReset;

    void Update()
    {
        int  moveX = 0, moveY = 0;
        bool fire = false, pause = false, reset = false;

        InputSource resolved = Resolve();
        ActiveSource = resolved;

        switch (resolved)
        {
            case InputSource.Keyboard:
                ReadKeyboard(ref moveX, ref moveY, ref fire, ref pause, ref reset);
                break;

            case InputSource.Gamepad:
                ReadGamepad(ref moveX, ref moveY, ref fire, ref pause, ref reset);
                break;

            case InputSource.CustomPanel:
                ReadPanel(ref moveX, ref moveY, ref fire, ref pause, ref reset);
                break;
        }

        MoveX        = moveX;
        MoveY        = moveY;
        FireHeld     = fire;
        FireDown     = fire  && !_prevFire;
        PausePressed = pause && !_prevPause;
        ResetPressed = reset && !_prevReset;

        _prevFire  = fire;
        _prevPause = pause;
        _prevReset = reset;
    }

    //  source resolution, determines which input source to read from based on the current setting and input activity. In Auto mode, it prefers gamepad if one is connected and has any input, otherwise falls back to keyboard. Manual override modes always return their respective source.

    InputSource Resolve()
    {
        // Manual override always wins
        if (source == InputSource.CustomPanel) return InputSource.CustomPanel;
        if (source == InputSource.Keyboard)    return InputSource.Keyboard;
        if (source == InputSource.Gamepad)     return InputSource.Gamepad;

        // Auto: prefer gamepad if one is connected and has any input,
        // otherwise fall back to keyboard.
        // We check for actual button/stick activity so plugging in a
        // dormant gamepad doesn't override the keyboard mid-session.
        if (Gamepad.current != null && GamepadHasInput())
            return InputSource.Gamepad;

        return InputSource.Keyboard;
    }

    bool GamepadHasInput() // checks if any gamepad input is active beyond a small deadzone threshold; used in Auto mode to detect if the player is using the gamepad without needing a separate "Activate Gamepad" button, allowing for seamless hot-plugging and switching between input methods.
    {
        var gp = Gamepad.current;
        if (gp == null) return false;
        return gp.leftStick.ReadValue().magnitude > 0.1f
            || gp.dpad.ReadValue().magnitude      > 0.1f
            || gp.aButton.isPressed
            || gp.bButton.isPressed
            || gp.startButton.isPressed
            || gp.rightTrigger.ReadValue()        > 0.1f;
    }

    // per-source readers Each of these reads input from its respective source and updates the provided ref parameters with the current input state. The main Update loop calls the appropriate reader based on the resolved active source, allowing for clean separation of input handling logic for each source.

    void ReadKeyboard(ref int mx, ref int my, ref bool fire, ref bool pause, ref bool reset)
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.leftArrowKey.isPressed  || kb.aKey.isPressed) mx -= 1;
        if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) mx += 1;
        if (kb.upArrowKey.isPressed    || kb.wKey.isPressed) my += 1;
        if (kb.downArrowKey.isPressed  || kb.sKey.isPressed) my -= 1;

        fire  = kb.spaceKey.isPressed;
        pause = kb.escapeKey.isPressed;
        reset = kb.rKey.isPressed;
    }

    void ReadGamepad(ref int mx, ref int my, ref bool fire, ref bool pause, ref bool reset)
    {
        var gp = Gamepad.current;
        if (gp == null) return;

        float h = gp.leftStick.x.ReadValue();
        float v = gp.leftStick.y.ReadValue();

        if (gp.dpad.left.isPressed  || h < -0.5f) mx -= 1;
        if (gp.dpad.right.isPressed || h >  0.5f) mx += 1;
        if (gp.dpad.up.isPressed    || v >  0.5f) my += 1;
        if (gp.dpad.down.isPressed  || v < -0.5f) my -= 1;

        fire  = gp.aButton.isPressed || gp.rightTrigger.ReadValue() > 0.3f;
        pause = gp.startButton.isPressed;
        reset = gp.selectButton.isPressed;
    }

    void ReadPanel(ref int mx, ref int my, ref bool fire, ref bool pause, ref bool reset) // reads input from the custom Arduino panel via the GalagaController component, which handles the serial communication and parsing. This method just reads the latest state from the panel's public API and maps it to the expected input variables. The panel's API is designed to be thread-safe and provide the current state of all controls, so i can read it directly without needing to worry about timing issues or missing input changes.
    {
        if (panel == null) return;

        if (GalagaController.Left)  mx -= 1;
        if (GalagaController.Right) mx += 1;
        if (GalagaController.Up)    my += 1;
        if (GalagaController.Down)  my -= 1;

        fire  = panel.FirePressed();
        pause = GalagaController.Pause;
        reset = GalagaController.Reset;
    }
}
