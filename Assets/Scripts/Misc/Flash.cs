using System.Collections;
using UnityEngine;

public class Flash : MonoBehaviour
{
    [SerializeField] private Material whiteFlashMat;
    [SerializeField] private float restoreDefaultMatTime = 0.16f;

    private Material defaultMat;
    private SpriteRenderer spriteRenderer;
    private Color defaultColor = Color.white;
    private bool isFlashing = false;

    public Material WhiteFlashMat => whiteFlashMat;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            defaultMat = spriteRenderer.material;
            defaultColor = spriteRenderer.color;
        }
    }

    public float GetRestoreMatTime()
    {
        return restoreDefaultMatTime;
    }

    public IEnumerator FlashRoutine()
    {
        if (spriteRenderer == null) yield break;

        // Avoid swapping to null (pink missing-material box) or legacy GUI/Text Shader (breaks Sprite Atlases in URP 2D).
        // Use a crisp color hit-flash directly on the SpriteRenderer so multi-sprite atlases never glitch or turn pink.
        if (!isFlashing)
        {
            defaultColor = spriteRenderer.color;
        }
        isFlashing = true;

        spriteRenderer.color = new Color(1f, 0.38f, 0.38f, defaultColor.a);
        yield return new WaitForSeconds(restoreDefaultMatTime);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = defaultColor;
            if (defaultMat != null && spriteRenderer.material != defaultMat)
                spriteRenderer.material = defaultMat;
        }
        isFlashing = false;
    }
}
