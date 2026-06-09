using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;

// UIManager — manages UI panels (title, HUD, pause, game over) and handles input for navigating the title source picker and pause menu. It provides a static API for updating score/lives display and refreshing the UI when the game state changes.
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Panels")]
    public GameObject titlePanel;
    public GameObject hudPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;

    [Header("HUD")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI livesText;

    [Header("Title")]
    public TextMeshProUGUI inputSourceLabel;

    [Header("Game Over")]
    public TextMeshProUGUI finalScoreText;

    [Header("Pause options (size 3: Resume / Restart / Quit)")]
    public TextMeshProUGUI[] pauseOptions;
    public Color normalColor   = Color.white;
    public Color selectedColor = Color.yellow;

    private int  _pauseSelected = 0;

    // edge detection for pause menu navigation (supports keyboard/gamepad and custom panel buttons)
    private bool _upLast, _downLast, _pushLast, _resetLast;
    private bool _menuUpLast, _menuDownLast;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start() => Refresh();

    public void Refresh() // call this whenever the game state changes or score/lives update to refresh the UI display
    {
        var state = GameManager.Instance?.State ?? GameManager.GameState.Title;

        SetActive(titlePanel,    state == GameManager.GameState.Title);
        SetActive(hudPanel,      state == GameManager.GameState.Playing ||
                                 state == GameManager.GameState.Paused);
        SetActive(pausePanel,    state == GameManager.GameState.Paused);
        SetActive(gameOverPanel, state == GameManager.GameState.GameOver);

        if (scoreText != null && GameManager.Instance != null)
            scoreText.text = "Score: " + GameManager.Instance.Score;
        if (livesText != null && GameManager.Instance != null)
            livesText.text = "Lives: " + GameManager.Instance.Lives;
        if (finalScoreText != null && GameManager.Instance != null)
            finalScoreText.text = "Final Score: " + GameManager.Instance.Score;

        if (state == GameManager.GameState.Paused)
        {
            _pauseSelected = 0;
            HighlightPause();
        }
    }

    void Update()
    {
        UpdateTitleSourcePicker();
        UpdatePauseMenu();
    }

    // Title source picker

    void UpdateTitleSourcePicker()
    {
        if (GameManager.Instance?.State != GameManager.GameState.Title) return;
        if (inputSourceLabel == null) return;

        var gi = FindFirstObjectByType<GameInput>();
        if (gi == null) return;

        // Read Up/Down from keyboard or gamepad directly here
        // because GameInput.source might be what we're changing
        bool up   = false;
        bool down = false;

        var kb = Keyboard.current;
        var gp = Gamepad.current;

        if (kb != null)
        {
            up   = kb.upArrowKey.isPressed   || kb.wKey.isPressed;
            down = kb.downArrowKey.isPressed || kb.sKey.isPressed;
        }
        if (gp != null)
        {
            up   = up   || gp.dpad.up.isPressed   || gp.leftStick.y.ReadValue() >  0.5f;
            down = down || gp.dpad.down.isPressed  || gp.leftStick.y.ReadValue() < -0.5f;
        }

        int delta = GalagaController.ConsumeEncoderDelta();

        if (delta > 0 || (down && !_menuDownLast)) CycleSource(+1, gi);
        if (delta < 0 || (up   && !_menuUpLast))   CycleSource(-1, gi);

        _menuUpLast   = up;
        _menuDownLast = down;

        inputSourceLabel.text = "Input: " + gi.source;
    }

    void CycleSource(int dir, GameInput gi)
    {
        int count   = System.Enum.GetValues(typeof(InputSource)).Length;
        int current = (int)gi.source;
        gi.source   = (InputSource)(((current + dir) % count + count) % count);
    }

    // Pause menu 

    void UpdatePauseMenu()
    {
        if (GameManager.Instance?.State != GameManager.GameState.Paused) return;

        // Read navigation from GameInput — works for keyboard, gamepad, and panel without needing any source-specific code here, which is the main point of having GameInput as an abstraction layer. We just read the current input state and react to it, without caring where it came from.
        // Up/Down from keyboard or gamepad (read raw here because timeScale = 0
        // may affect GameInput.Update ordering — raw reads are always safe)
        bool up   = false;
        bool down = false;

        var kb = Keyboard.current;
        var gp = Gamepad.current;

        if (kb != null)
        {
            up   = kb.upArrowKey.isPressed   || kb.wKey.isPressed;
            down = kb.downArrowKey.isPressed || kb.sKey.isPressed;
        }
        if (gp != null)
        {
            up   = up   || gp.dpad.up.isPressed   || gp.leftStick.y.ReadValue() >  0.5f;
            down = down || gp.dpad.down.isPressed  || gp.leftStick.y.ReadValue() < -0.5f;
        }

        // Also support custom panel Up/Down buttons for navigation, which is important since the player might be using the panel and won't have a keyboard/gamepad connected. The panel's API is designed to be thread-safe and always provide the current state of its buttons, so we can just read it directly here without worrying about timing issues or missing input changes.
        bool panelUp   = GalagaController.Up;
        bool panelDown = GalagaController.Down;
        up   = up   || panelUp;
        down = down || panelDown;

        // Encoder rotation for navigation as well, which is nice for quick and intuitive menu navigation on the panel. The encoder delta is accumulated in the GalagaController and we can just consume it here to get the total change since the last frame, which allows for smooth and responsive navigation without needing to worry about timing issues or missing input changes.
        int delta = GalagaController.ConsumeEncoderDelta();

        // Navigate selection (edge-triggered so holding doesn't spam)
        if (delta > 0 || (down && !_downLast))
        {
            _pauseSelected = (_pauseSelected + 1) % 3;
            HighlightPause();
        }
        if (delta < 0 || (up && !_upLast))
        {
            _pauseSelected = (_pauseSelected - 1 + 3) % 3;
            HighlightPause();
        }

        _upLast   = up;
        _downLast = down;

        // Confirm — Space / Enter / gamepad A / encoder push / Reset button
        bool confirmKb = false;
        bool confirmGp = false;

        if (kb != null) confirmKb = kb.spaceKey.wasPressedThisFrame ||
                                    kb.enterKey.wasPressedThisFrame;
        if (gp != null) confirmGp = gp.aButton.wasPressedThisFrame ||
                                    gp.buttonSouth.wasPressedThisFrame;

        bool push  = GalagaController.EncoderPush;
        bool reset = GalagaController.Reset;

        bool confirm = confirmKb
                    || confirmGp
                    || (push  && !_pushLast)
                    || (reset && !_resetLast);

        if (confirm) ConfirmPause();

        _pushLast  = push;
        _resetLast = reset;
    }

    void HighlightPause() // updates the visual highlight on the pause menu options based on the current selection index. This is called whenever the selection changes to refresh the display. It simply iterates through the options and sets their color based on whether they are selected or not.
    {
        if (pauseOptions == null) return;
        for (int i = 0; i < pauseOptions.Length; i++)
        {
            if (pauseOptions[i] != null)
                pauseOptions[i].color = (i == _pauseSelected) ? selectedColor : normalColor;
        }
    }

    void ConfirmPause() // executes the currently selected pause menu option. This is called when the player confirms their selection (e.g. by pressing Enter, gamepad A, or the panel's confirm button). It checks the current selection index and calls the corresponding method on the GameManager to perform the action (resume, restart, or quit to title).
    {
        if (GameManager.Instance == null) return;
        switch (_pauseSelected)
        {
            case 0: GameManager.Instance.ResumeGame();  break;
            case 1: GameManager.Instance.RestartGame(); break;
            case 2: GameManager.Instance.QuitToTitle(); break;
        }
    }

    static void SetActive(GameObject go, bool active) // utility method to safely set a GameObject active or inactive, with a null check to avoid errors if the reference is missing. This is used throughout the UIManager to show/hide different panels based on the game state.
    {
        if (go != null) go.SetActive(active);
    }
}

