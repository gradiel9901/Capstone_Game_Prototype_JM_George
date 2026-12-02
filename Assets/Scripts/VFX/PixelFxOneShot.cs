using UnityEngine;

/// <summary>
/// Attached automatically to non-looping PixelFX prefabs so one-shot VFX clean themselves up
/// as soon as their clip finishes playing.
/// </summary>
public class PixelFxOneShot : MonoBehaviour
{
    [SerializeField] private float lifetime = 1f;
    [SerializeField] private bool destroyOnFinish = true;

    private float elapsed;

    public void Configure(float durationSeconds, bool autoDestroy = true)
    {
        lifetime = Mathf.Max(0.05f, durationSeconds);
        destroyOnFinish = autoDestroy;
    }

    private void Update()
    {
        if (!destroyOnFinish) return;
        elapsed += Time.deltaTime;
        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
