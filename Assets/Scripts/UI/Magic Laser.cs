using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MagicLaser : MonoBehaviour
{
    [SerializeField] private float laserGrowTime = 2f;

    private bool isGrowing = true;
    private bool directionSet = false;
    private float laserRange;
    private SpriteRenderer spriteRenderer;
    private CapsuleCollider2D capsuleCollider2D;
    private MaterialPropertyBlock propBlock;
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        capsuleCollider2D = GetComponent<CapsuleCollider2D>();
    }

    public void SetDirection(Vector2 dir)
    {
        if (dir.sqrMagnitude <= 0.0001f) return;
        transform.right = dir.normalized;
        directionSet = true;
    }

    public void SetVisualStyle(float widthScale, Color? hdrColor = null, float customGrowTime = -1f)
    {
        if (widthScale > 0f)
        {
            transform.localScale = new Vector3(1f, widthScale, 1f);
        }
        if (hdrColor.HasValue && spriteRenderer != null)
        {
            spriteRenderer.color = hdrColor.Value;
            if (propBlock == null) propBlock = new MaterialPropertyBlock();
            spriteRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(ColorId, hdrColor.Value);
            spriteRenderer.SetPropertyBlock(propBlock);
        }
        if (customGrowTime > 0f)
        {
            laserGrowTime = customGrowTime;
        }
    }

    private void Start()
    {
        // Direction is set by Staff.SpawnStaffProjectileAnimEvent; only fallback to aim if not explicitly set.
        if (!directionSet && transform.right == Vector3.right && PlayerController.Instance != null)
        {
            transform.right = PlayerController.Instance.GetAimDirection();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.GetComponent<Indestructible>() && !other.isTrigger)
        {
            isGrowing = false;
        }
    }

    public void UpdateLaserRange(float laserRange)
    {
        this.laserRange = laserRange;
        StartCoroutine(IncreaseLaserLengthRoutine());
    }

    private IEnumerator IncreaseLaserLengthRoutine()
    {
        float timePassed = 0f;

        while (spriteRenderer.size.x < laserRange && isGrowing)
        {
            timePassed += Time.deltaTime;
            float linearT = timePassed / laserGrowTime;

            // sprite 
            spriteRenderer.size = new Vector2(Mathf.Lerp(1f, laserRange, linearT), 1f);

            // collider
            capsuleCollider2D.size = new Vector2(Mathf.Lerp(1f, laserRange, linearT), capsuleCollider2D.size.y);
            capsuleCollider2D.offset = new Vector2((Mathf.Lerp(1f, laserRange, linearT)) / 2, capsuleCollider2D.offset.y);

            yield return null;
        }

        StartCoroutine(GetComponent<SpriteFade>().SlowFadeRoutine());
    }
}
