using System.Collections;
using UnityEngine;

// EnemySpawner — spawns waves of enemies in formation, triggers dive-bombs, and scales difficulty each wave.
public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner Instance { get; private set; }

    [Header("Prefabs (row 0 = top row enemy type)")]
    public GameObject[] enemyPrefabs;

    [Header("Formation")] // configurable formation parameters for easy tweaking without needing to change the prefab positions
    public int     rows      = 3;
    public int     columns   = 6;
    public float   xSpacing  = 1.8f;
    public float   ySpacing  = 1.4f;
    public Vector3 topLeft   = new Vector3(-4.5f, 3.5f, 0f);

    [Header("Formation parent (keeps Hierarchy clean)")] // optional parent for spawned enemies; if null, they spawn at root level
    public Transform enemyParent;

    [Header("Dive settings")]
    public float diveInterval    = 4f;    // seconds between dive triggers
    public int   maxSimultaneous = 1;     // max enemies diving at once

    private int   _wave     = 0;
    private float _diveTimer; //    counts down to next dive trigger; reset on wave spawn and after each trigger
    private bool  _spawning;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Update()
    {
        if (GameManager.Instance?.State != GameManager.GameState.Playing) return;

        // Auto-spawn next wave when all enemies cleared
        Enemy[] alive = FindObjectsByType<Enemy>(FindObjectsSortMode.None); // could optimize by keeping track of alive enemies instead of searching each frame, but this is simpler and performance is fine for small numbers
        if (alive.Length == 0 && !_spawning)
        {
            _wave++;
            SpawnWave(); // spawns asynchronously via coroutine so we can add delays and effects if desired
        }

        // Dive trigger counts down independently of wave spawning, so enemies can dive during the wave instead of all at once at the start
        _diveTimer -= Time.deltaTime;
        if (_diveTimer <= 0f)
        {
            TriggerDive();
            _diveTimer = Mathf.Max(1f, diveInterval - (_wave * 0.3f));
        }
    }

    public void SpawnWave()
    {
        StartCoroutine(SpawnRoutine()); // separate routine so we can add delays and effects if desired without blocking the main update loop
    }

    IEnumerator SpawnRoutine()
    {
        _spawning = true;

        // Clear any survivors
        foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None)) // could optimize by keeping track of alive enemies instead of searching each frame, but this is simpler and performance is fine for small numbers
            Destroy(e.gameObject);

        yield return null;   // let destroys process

        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
        {
            Debug.LogWarning("[EnemySpawner] No enemy prefabs assigned."); // safety check
            _spawning = false;
            yield break;
        }

        // Wave scaling
        float shootMult = 1f + (_wave * 0.12f);   // enemies shoot faster each wave
        float driftMult = 1f + (_wave * 0.10f);
        int   cols      = Mathf.Min(columns + (_wave / 2), 8);   // extra column every 2 waves, max 8

        // Update max simultaneous dives from wave 3
        maxSimultaneous = _wave >= 3 ? 2 : 1;

        for (int row = 0; row < rows; row++)
        {
            int prefabIdx = Mathf.Min(row, enemyPrefabs.Length - 1);
            GameObject prefab = enemyPrefabs[prefabIdx];
            if (prefab == null) continue; // safety check

            for (int col = 0; col < cols; col++)
            {
                // Centre the formation
                float totalWidth = (cols - 1) * xSpacing; // total width of the current row based on number of columns
                Vector3 pos = topLeft
                    + new Vector3(col * xSpacing - totalWidth * 0.5f + 4.5f,
                                  -row * ySpacing, 0f);

                GameObject go = Instantiate(prefab, pos, Quaternion.identity, enemyParent); // parented for cleaner Hierarchy; prefab should have localPosition = (0,0,0) so it spawns at the correct world position

                Enemy e = go.GetComponent<Enemy>();
                if (e != null)
                {
                    e.shootInterval = Mathf.Max(0.8f, e.shootInterval / shootMult);
                    e.driftSpeed    = e.driftSpeed * driftMult;
                }

                // Small stagger so enemies don't all appear at once — adds polish and also makes it easier to see the formation shape when they spawn
                yield return new WaitForSeconds(0.04f); // adjust delay as needed; could also add a random element to it for more natural effect
            }
        }

        _diveTimer = diveInterval;
        _spawning  = false;
    }

    void TriggerDive()
    {
        Enemy[] alive = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        if (alive.Length == 0) return;

        // Count how many are already diving
        int divingCount = 0;
        foreach (var e in alive)
        {
            // Check state via reflection-free approach — Enemy exposes IsDiving property that checks its internal state, so we don't need to access private fields or use GetComponent multiple times.
            if (e.IsDiving) divingCount++;
        }

        if (divingCount >= maxSimultaneous) return; // respect max simultaneous dives to avoid overwhelming the player, especially in early waves when they have fewer bullets and power-ups

        // Pick a random idle enemy
        System.Collections.Generic.List<Enemy> idle = new();
        foreach (var e in alive)
            if (!e.IsDiving) idle.Add(e);

        if (idle.Count == 0) return;

        Enemy diver = idle[Random.Range(0, idle.Count)];
        diver.TriggerDive(); // Enemy handles its own state change and dive behavior, so we just call this method to trigger it without needing to manage the details here.
    }
}
