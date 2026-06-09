using System.Collections;
using UnityEngine;

// Juice — screen shake + hit flash + explosion on death.
public class Juice : MonoBehaviour
{
    public static Juice Instance { get; private set; }

    [Header("Shake defaults")]
    public float defaultDuration  = 0.2f;
    public float defaultMagnitude = 0.12f;

    [Header("Hit flash")]
    public float flashDuration = 0.06f;

    private Vector3 _originPos;


    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance  = this;
        _originPos = transform.localPosition;
    }

    //public API

    public static void Shake(float duration = -1f, float magnitude = -1f)
    {
        if (Instance == null) return;
        float d = duration  < 0 ? Instance.defaultDuration  : duration;
        float m = magnitude < 0 ? Instance.defaultMagnitude : magnitude;
        Instance.StopAllCoroutines(); // stop any existing shake so they don't stack and cause excessive shaking
        Instance.StartCoroutine(Instance.DoShake(d, m));
    }

    public static void Flash(SpriteRenderer sr)
    {
        if (Instance == null || sr == null) return;
        Instance.StartCoroutine(Instance.DoFlash(sr)); // doesn't need to be stored since it just lerps back to original color after a delay
    }

    // coroutines

    IEnumerator DoShake(float duration, float magnitude)
    {

        float elapsed = 0f;

        while (elapsed < duration)
        {
            // Magnitude tapers toward zero so shake eases out
            float strength = Mathf.Lerp(magnitude, 0f, elapsed / duration); // could also use an easing function here for more control
            transform.localPosition = _originPos + (Vector3)Random.insideUnitCircle * strength;
            elapsed += Time.unscaledDeltaTime;   // unscaled so it works during slow-mo
            yield return null;
        }

        transform.localPosition = _originPos;

    }

    IEnumerator DoFlash(SpriteRenderer sr)
    {
        // Swap to white then back after a short delay. (Could be extended to support other colors, or use a SpriteMask for more complex effects.)
        Color original = sr.color;
        sr.color = Color.white; // could also use a brighter version of the original color instead of pure white
        yield return new WaitForSeconds(flashDuration);
        if (sr != null) sr.color = original;
    }
}