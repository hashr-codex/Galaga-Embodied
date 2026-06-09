using UnityEngine;

// Bullet — moves in a straight line, destroys itself after a few seconds, and detects collisions with player or enemies.
public class Bullet : MonoBehaviour
{
    public bool  isPlayerBullet = true; // determines direction and who it can hit; set by spawner when instantiated
    public float speed = 10f;
    public int   damage = 1;            // reserved for future per-enemy health

    private Vector2 _direction;

    void Start()
    {
        _direction = isPlayerBullet ? Vector2.up : Vector2.down;

        // Auto-destroy after 4 seconds so stray bullets don't linger
        Destroy(gameObject, 4f);
    }

    void Update()
    {
        // Move even during pause? No — check state.
        // Enemy bullets stop mid-air during pause (timeScale = 0 handles it
        // since we use Time.deltaTime here).
        transform.Translate(_direction * speed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"Hit: {other.name} | tag: {other.tag} | layer: {LayerMask.LayerToName(other.gameObject.layer)}");
        
        if (isPlayerBullet && other.CompareTag("Enemy"))
        {
            other.GetComponent<Enemy>()?.TakeHit();
            Destroy(gameObject);
        }
        else if (!isPlayerBullet && other.CompareTag("Player"))
        {
            Destroy(gameObject);
        }
    }
}
