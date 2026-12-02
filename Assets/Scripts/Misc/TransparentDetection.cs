using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TransparentDetection : MonoBehaviour
{
    [Range(0, 1)]
    [SerializeField] private float transparencyAmount = 0.45f;
    [SerializeField] private float fadeTime = 0.25f;

    private SpriteRenderer spriteRenderer;
    private Tilemap tilemap;
    private TilemapCollider2D tilemapCollider;
    private Coroutine fadeRoutine;
    private bool playerInsideTilemap = false;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        tilemap = GetComponent<Tilemap>();
        tilemapCollider = GetComponent<TilemapCollider2D>();
    }

    private void Update()
    {
        // Fast O(1) cell lookup for Tilemaps without needing an expensive TilemapCollider2D on thousands of tiles
        if (tilemap == null || spriteRenderer != null) return;
        if (tilemapCollider != null && tilemapCollider.enabled) return;

        var player = PlayerController.Instance;
        if (player == null) return;

        Vector3 p = player.transform.position;
        bool inside = tilemap.HasTile(tilemap.WorldToCell(p))
                   || tilemap.HasTile(tilemap.WorldToCell(p + new Vector3(0f, 0.45f, 0f)));

        if (inside != playerInsideTilemap)
        {
            playerInsideTilemap = inside;
            StartTilemapFade(inside ? transparencyAmount : 1f);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.GetComponent<PlayerController>())
        {
            if (spriteRenderer)
            {
                StartSpriteFade(transparencyAmount);
            }
            else if (tilemap)
            {
                playerInsideTilemap = true;
                StartTilemapFade(transparencyAmount);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.GetComponent<PlayerController>())
        {
            if (spriteRenderer)
            {
                StartSpriteFade(1f);
            }
            else if (tilemap)
            {
                playerInsideTilemap = false;
                StartTilemapFade(1f);
            }
        }
    }

    private void StartSpriteFade(float targetAlpha)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(spriteRenderer, fadeTime, spriteRenderer.color.a, targetAlpha));
    }

    private void StartTilemapFade(float targetAlpha)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(tilemap, fadeTime, tilemap.color.a, targetAlpha));
    }

    private IEnumerator FadeRoutine(SpriteRenderer sr, float duration, float startValue, float targetTransparency)
    {
        float elapsedTime = 0f;
        float dur = Mathf.Max(0.01f, duration);
        while (elapsedTime < dur)
        {
            elapsedTime += Time.deltaTime;
            float newAlpha = Mathf.Lerp(startValue, targetTransparency, elapsedTime / dur);
            sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, newAlpha);
            yield return null;
        }
        sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, targetTransparency);
        fadeRoutine = null;
    }

    private IEnumerator FadeRoutine(Tilemap tm, float duration, float startValue, float targetTransparency)
    {
        float elapsedTime = 0f;
        float dur = Mathf.Max(0.01f, duration);
        while (elapsedTime < dur)
        {
            elapsedTime += Time.deltaTime;
            float newAlpha = Mathf.Lerp(startValue, targetTransparency, elapsedTime / dur);
            tm.color = new Color(tm.color.r, tm.color.g, tm.color.b, newAlpha);
            yield return null;
        }
        tm.color = new Color(tm.color.r, tm.color.g, tm.color.b, targetTransparency);
        fadeRoutine = null;
    }
}
