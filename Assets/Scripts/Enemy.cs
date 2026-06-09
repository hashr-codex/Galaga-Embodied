using System.Collections;
using UnityEngine;

// Enemy — formation behaviour + dive-bombing + juice.
public class Enemy : MonoBehaviour
{
    [Header("Shooting")]
    public GameObject bulletPrefab;
    public Transform  firePoint;
    public float      shootInterval = 3f;

    [Header("Scoring")]
    public int scoreValue = 10;

    [Header("Drift (idle)")]
    public float driftSpeed    = 0.4f;
    public float driftDistance = 1.2f;

    [Header("Dive")]
    public float diveSpeed     = 6f;
    public float returnSpeed   = 4f;
    public float diveShootRate = 0.6f;

    [Header("Explosion color")]
    public Color explosionColor = Color.red;

    //runtime variables
    private enum State { Idle, Diving, Returning }
    private State _state = State.Idle;

    public bool IsDiving => _state == State.Diving || _state == State.Returning;

    private Vector3        _formationPos;
    private float          _shootTimer;
    private float          _driftDir = 1f;
    private SpriteRenderer _sr;

    void Start()
    {
        _formationPos = transform.position;
        _shootTimer   = Random.Range(0f, shootInterval);
        _sr           = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameManager.GameState.Playing) return;

        if (_state == State.Idle) UpdateIdle();
    }

    // idle

    void UpdateIdle()
    {
        Drift();

        _shootTimer -= Time.deltaTime;
        if (_shootTimer <= 0f)
        {
            Shoot();
            _shootTimer = shootInterval + Random.Range(0f, 2f);
        }
    }

    void Drift()
    {
        if (driftSpeed == 0f) return;
        transform.Translate(Vector2.right * _driftDir * driftSpeed * Time.deltaTime);
        if (Mathf.Abs(transform.position.x - _formationPos.x) >= driftDistance)
            _driftDir *= -1f;
    }

    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null) return;
        Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
    }

    //dive

    public void TriggerDive()
    {
        if (_state != State.Idle) return;
        _state = State.Diving;
        StartCoroutine(DiveRoutine());
    }

    System.Collections.IEnumerator DiveRoutine()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) { _state = State.Idle; yield break; }

        Vector3 target = player.transform.position
                       + new Vector3(Random.Range(-1f, 1f), -1.5f, 0f);

        float diveShootTimer = diveShootRate;

        // Phase 1 — swoop toward player
        while (Vector3.Distance(transform.position, target) > 0.3f)
        {
            if (GameManager.Instance?.State != GameManager.GameState.Playing)
            { _state = State.Idle; yield break; }

            transform.position = Vector3.MoveTowards(
                transform.position, target, diveSpeed * Time.deltaTime);

            diveShootTimer -= Time.deltaTime;
            if (diveShootTimer <= 0f)
            {
                Shoot();
                diveShootTimer = diveShootRate;
            }

            // Rotate toward movement direction
            Vector3 dir = (target - transform.position).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Lerp(
                transform.rotation, Quaternion.Euler(0, 0, angle), 8f * Time.deltaTime);

            yield return null;
        }

        

        // Phase 2 — return to formation
        _state = State.Returning;

        while (Vector3.Distance(transform.position, _formationPos) > 0.1f)
        {
            if (GameManager.Instance?.State != GameManager.GameState.Playing)
            { _state = State.Idle; yield break; }

            transform.position = Vector3.MoveTowards(
                transform.position, _formationPos, returnSpeed * Time.deltaTime);

            transform.rotation = Quaternion.Lerp(
                transform.rotation, Quaternion.identity, 6f * Time.deltaTime);

            yield return null;
        }

        transform.position = _formationPos;
        transform.rotation = Quaternion.identity;
        _state = State.Idle;
    }

    //hit by player bullet

    public void TakeHit()
    {
        Juice.Shake(0.15f, 0.1f);
        Juice.Flash(_sr);
        // Explosion.Spawn(transform.position, explosionColor);  ← comment this out
        GameManager.Instance?.AddScore(scoreValue);
        Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            GameManager.Instance?.PlayerDied();
    }
}
