using UnityEngine;

// GameManager — manages game state, player lives, score, and scene transitions. Provides a simple API for other scripts to interact with the game state (e.g. adding score, handling player death) without needing to manage the details of scene management or UI updates.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState { Title, Playing, Paused, GameOver }
    public GameState State { get; private set; } = GameState.Title;

    [Header("Player")]
    public GameObject playerPrefab;
    public Transform  spawnPoint;
    public int        startingLives = 3;

    [Header("Runtime")]
    public int Score { get; private set; }
    public int Lives { get; private set; }

    private GameObject _currentPlayer;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        Lives = startingLives;
        EnterTitle();
    }

    void Update()
    {
        switch (State)
        {
            case GameState.Title:
                // Any "confirm" input starts the game (Enter key, gamepad A, panel fire button, etc.), no need for a separate "Press Start" button which can be awkward to implement across different input methods, and this way the player can just use whatever input they prefer to start the game without needing to navigate a menu first.
                if (GameInput.FireDown || GameInput.ResetPressed)
                    StartGame();
                break;

            case GameState.Playing:
                if (GameInput.PausePressed)
                    EnterPaused();
                break;

            case GameState.Paused:
                // PauseMenu handles its own navigation.
                // Pause button again = quick resume.
                if (GameInput.PausePressed)
                    ResumeGame();
                break;

            case GameState.GameOver:
                // Any confirm input restarts
                if (GameInput.FireDown || GameInput.ResetPressed)
                    RestartGame();
                break;
        }
    }

    //state transitions 

    void EnterTitle()
    {
        State = GameState.Title;
        Time.timeScale = 1f;
        ClearScene();
        Score = 0;
        Lives = startingLives;
        UIManager.Instance?.Refresh();
    }

    public void StartGame()
    {
        State = GameState.Playing;
        Time.timeScale = 1f;
        Score = 0;
        Lives = startingLives;
        SpawnPlayer();
        EnemySpawner.Instance?.SpawnWave();
        UIManager.Instance?.Refresh();
    }

    public void ResumeGame()
    {
        State = GameState.Playing;
        Time.timeScale = 1f;
        UIManager.Instance?.Refresh();
    }

    void EnterPaused()
    {
        State = GameState.Paused;
        Time.timeScale = 0f;
        UIManager.Instance?.Refresh();
    }

    void EnterGameOver()
    {
        State = GameState.GameOver;
        Time.timeScale = 1f;
        UIManager.Instance?.Refresh();
    }

    public void RestartGame()
    {
        ClearScene();
        StartGame();
    }

    public void QuitToTitle()
    {
        Time.timeScale = 1f;
        EnterTitle();
    }

    // player lifecycle

    void SpawnPlayer()
    {
        if (_currentPlayer != null) Destroy(_currentPlayer);
        _currentPlayer = Instantiate(playerPrefab, spawnPoint.position, Quaternion.identity);
    }

    public void PlayerDied()
    {
        Lives--;
        UIManager.Instance?.Refresh();

        if (_currentPlayer != null) Destroy(_currentPlayer);

        if (Lives > 0)
            Invoke(nameof(SpawnPlayer), 1.5f);
        else
            EnterGameOver();
    }

    //scoring 

    public void AddScore(int amount)
    {
        Score += amount;
        UIManager.Instance?.Refresh();
    }

    //utility

    void ClearScene()
    {
        if (_currentPlayer != null) { Destroy(_currentPlayer); _currentPlayer = null; }
        CancelInvoke(nameof(SpawnPlayer));

        foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None)) // could optimize by keeping track of alive enemies instead of searching each frame, but this is simpler and performance is fine for small numbers
            Destroy(e.gameObject);
        foreach (var b in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
            Destroy(b.gameObject);
    }
}
