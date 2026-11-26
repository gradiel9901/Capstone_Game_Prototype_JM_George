using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 22f;
    [SerializeField] private GameObject particleOnHitPrefabVFX;
    [SerializeField] private bool isEnemyProjectile = false;
    [SerializeField] private float projectileRange = 10f;
    [SerializeField] private float spinSpeed = 0f;

    private Vector3 startPosition;
    private Vector3 moveDirection = Vector3.right;
    private bool isPiercing = false;
    private bool hasCustomVfxColor = false;
    private Color customVfxColor = Color.white;
    private readonly HashSet<Collider2D> hitColliders = new HashSet<Collider2D>();

    private void Start()
    {
        startPosition = transform.position;
        moveDirection = transform.right.sqrMagnitude > 0.0001f ? transform.right.normalized : Vector3.right;
    }

    private void Update()
    {
        MoveProjectile();
        DetectFireDistance();
    }

    public void UpdateProjectileRange(float projectileRange)
    {
        this.projectileRange = projectileRange;
    }

    public void UpdateMoveSpeed(float moveSpeed)
    {
        this.moveSpeed = moveSpeed;
    }

    public void SetPiercing(bool piercing)
    {
        isPiercing = piercing;
    }

    public void SetCustomVfxColor(Color color)
    {
        customVfxColor = color;
        hasCustomVfxColor = true;
    }

    private void SpawnHitVFX()
    {
        if (particleOnHitPrefabVFX == null) return;
        GameObject vfx = Instantiate(particleOnHitPrefabVFX, transform.position, transform.rotation);
        if (!hasCustomVfxColor) return;

        foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.startColor = customVfxColor;
        }
        foreach (var sr in vfx.GetComponentsInChildren<SpriteRenderer>(true))
        {
            sr.color = customVfxColor;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        EnemyHealth enemyHealth = other.gameObject.GetComponent<EnemyHealth>();
        Indestructible indestructible = other.gameObject.GetComponent<Indestructible>();
        PlayerHealth player = other.gameObject.GetComponent<PlayerHealth>();
        ShadowSoldier shadow = other.gameObject.GetComponent<ShadowSoldier>();

        if (!other.isTrigger && (enemyHealth || indestructible || player || shadow))
        {
            if (shadow && isEnemyProjectile)
            {
                shadow.TakeShadowDamage(1);
                SpawnHitVFX();
                Destroy(gameObject);
                return;
            }
            if ((player && isEnemyProjectile) || (enemyHealth && !isEnemyProjectile))
            {
                if (isPiercing && !isEnemyProjectile)
                {
                    if (!hitColliders.Add(other)) return;
                    SpawnHitVFX();
                    return;
                }
                player?.TakeDamage(1, transform);
                SpawnHitVFX();
                Destroy(gameObject);
            }
            else if (!other.isTrigger && indestructible)
            {
                SpawnHitVFX();
                Destroy(gameObject);
            }
        }
    }

    private void DetectFireDistance()
    {
        if (Vector3.Distance(transform.position, startPosition) > projectileRange)
        {
            Destroy(gameObject);
        }
    }

    private void MoveProjectile()
    {
        if (spinSpeed != 0f)
        {
            transform.position += moveDirection * (Time.deltaTime * moveSpeed);
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
        }
        else
        {
            transform.Translate(Vector3.right * Time.deltaTime * moveSpeed);
        }
    }
}
