using UnityEngine;

// PlayerController — handles player movement, firing, and collisions. Reads input from GameInput and moves/fires accordingly. On collision with enemy or enemy bullet, notifies GameManager of player death.
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 6f;

    [Header("Firing")]
    public GameObject bulletPrefab;
    public Transform  firePoint;
    public float      fireCooldown = 0.2f;   // seconds between shots, controls fire rate

    private float _fireCooldownTimer;

    void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameManager.GameState.Playing) return;

        Move();
        HandleFire();
    }

    void Move()
    {
        float x = GameInput.MoveX;
        float y = GameInput.MoveY;

        if (x == 0 && y == 0) return;

        Vector3 dir = new Vector3(x, y, 0f).normalized;
        transform.Translate(dir * speed * Time.deltaTime, Space.World);

        // Clamp to camera bounds with a small margin (2% of screen) so player can't get stuck on edges and can still see their ship when fully at the edge. This is a bit hacky but simple and effective for now could be improved by using colliders or calculating bounds based on sprite size, but this works well enough for a simple arcade-style game where precise edge behavior isn't critical.
        Vector3 pos = transform.position;
        Vector3 min = Camera.main.ViewportToWorldPoint(new Vector3(0.02f, 0.02f, 0f));
        Vector3 max = Camera.main.ViewportToWorldPoint(new Vector3(0.98f, 0.98f, 0f));
        pos.x = Mathf.Clamp(pos.x, min.x, max.x);
        pos.y = Mathf.Clamp(pos.y, min.y, max.y);
        transform.position = pos;
    }

    void HandleFire()
    {
        _fireCooldownTimer -= Time.deltaTime;

        if (GameInput.FireHeld && _fireCooldownTimer <= 0f)
        {
            if (bulletPrefab != null && firePoint != null)
            {
                Instantiate(bulletPrefab, firePoint.position, Quaternion.identity); // could add object pooling later for better performance, but this is simpler and fine for a small number of bullets
                _fireCooldownTimer = fireCooldown;
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Die if hit by an enemy bullet or an enemy itself (assuming enemies have colliders and can collide with the player, which is common in Galaga-style games; if not, we could just check for enemy bullets here)
        if (other.CompareTag("EnemyBullet") || other.CompareTag("Enemy"))
        {
            Die();
        }
    }

    void Die()
    {
        GameManager.Instance?.PlayerDied();
        // GameManager will Destroy this GameObject after calling PlayerDied
        // so no self-destroy needed here — but guard just in case
        Destroy(gameObject);
    }
}
