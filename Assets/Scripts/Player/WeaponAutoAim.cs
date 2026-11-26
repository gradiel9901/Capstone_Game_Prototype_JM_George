using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared closest-target & lightweight reticle indicator for auto-aiming ranged weapons (Bow & Staff).
/// Prioritizes living combat targets (EnemyHealth, DummyTarget, IEnemy, Dummy tag) over breakables (Destructible).
/// </summary>
public static class WeaponAutoAim
{
    public enum TargetKind
    {
        None,
        Enemy,
        Breakable
    }

    private static readonly HashSet<Transform> SeenRoots = new HashSet<Transform>();
    private static AutoAimReticle indicator;
    private static object indicatorOwner;

    public static Transform FindClosestTarget(Vector2 origin, float radius, Transform ignoreRoot = null)
    {
        return FindClosestTarget(origin, radius, out _, ignoreRoot);
    }

    public static Transform FindClosestTarget(Vector2 origin, float radius, out TargetKind targetKind, Transform ignoreRoot = null)
    {
        targetKind = TargetKind.None;
        if (radius <= 0f) return null;

        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, radius);
        if (hits == null || hits.Length == 0) return null;

        SeenRoots.Clear();

        Transform closestEnemyClear = null;
        float closestEnemyClearDistSq = float.MaxValue;
        Transform closestEnemyAny = null;
        float closestEnemyAnyDistSq = float.MaxValue;

        Transform closestBreakableClear = null;
        float closestBreakableClearDistSq = float.MaxValue;
        Transform closestBreakableAny = null;
        float closestBreakableAnyDistSq = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null || !hit.enabled) continue;
            if (ignoreRoot != null && (hit.transform == ignoreRoot || hit.transform.IsChildOf(ignoreRoot))) continue;

            if (!TryResolveTargetRoot(hit, out Transform targetRoot, out TargetKind kind)) continue;
            if (!SeenRoots.Add(targetRoot)) continue;

            Vector2 aimPoint = GetTargetAimPoint(targetRoot, hit);
            float distSq = (aimPoint - origin).sqrMagnitude;
            if (distSq > radius * radius) continue;

            bool clearLos = HasLineOfSight(origin, aimPoint, targetRoot);

            if (kind == TargetKind.Enemy)
            {
                if (distSq < closestEnemyAnyDistSq)
                {
                    closestEnemyAnyDistSq = distSq;
                    closestEnemyAny = targetRoot;
                }
                if (clearLos && distSq < closestEnemyClearDistSq)
                {
                    closestEnemyClearDistSq = distSq;
                    closestEnemyClear = targetRoot;
                }
            }
            else if (kind == TargetKind.Breakable)
            {
                if (distSq < closestBreakableAnyDistSq)
                {
                    closestBreakableAnyDistSq = distSq;
                    closestBreakableAny = targetRoot;
                }
                if (clearLos && distSq < closestBreakableClearDistSq)
                {
                    closestBreakableClearDistSq = distSq;
                    closestBreakableClear = targetRoot;
                }
            }
        }

        SeenRoots.Clear();

        if (closestEnemyClear != null) { targetKind = TargetKind.Enemy; return closestEnemyClear; }
        if (closestEnemyAny != null) { targetKind = TargetKind.Enemy; return closestEnemyAny; }
        if (closestBreakableClear != null) { targetKind = TargetKind.Breakable; return closestBreakableClear; }
        if (closestBreakableAny != null) { targetKind = TargetKind.Breakable; return closestBreakableAny; }

        return null;
    }

    public static bool IsValidTarget(Transform target)
    {
        if (target == null || !target.gameObject.activeInHierarchy) return false;

        EnemyHealth enemyHealth = target.GetComponent<EnemyHealth>();
        if (enemyHealth != null && enemyHealth.currentHealth <= 0) return false;

        return true;
    }

    public static Vector2 GetTargetAimPoint(Transform target, Collider2D fallbackCollider = null)
    {
        if (target == null) return Vector2.zero;

        Collider2D[] cols = target.GetComponentsInChildren<Collider2D>(false);
        for (int i = 0; i < cols.Length; i++)
        {
            Collider2D c = cols[i];
            if (c != null && c.enabled && !c.isTrigger && c.bounds.size.sqrMagnitude > 0.0001f)
            {
                return c.bounds.center;
            }
        }

        if (fallbackCollider != null && fallbackCollider.enabled && fallbackCollider.bounds.size.sqrMagnitude > 0.0001f)
        {
            return fallbackCollider.bounds.center;
        }

        return target.position;
    }

    public static void UpdateIndicator(object owner, Transform target, Color? tint = null)
    {
        if (target == null || !IsValidTarget(target))
        {
            HideIndicatorFor(owner);
            return;
        }

        if (indicator == null)
        {
            GameObject go = new GameObject("AutoAimReticle");
            if (Application.isPlaying) Object.DontDestroyOnLoad(go);
            indicator = go.AddComponent<AutoAimReticle>();
        }

        indicatorOwner = owner;
        indicator.AttachTo(target, tint ?? new Color(1f, 0.88f, 0.35f, 0.92f));
    }

    public static void HideIndicatorFor(object owner)
    {
        if (indicatorOwner == owner || owner == null)
        {
            indicatorOwner = null;
            if (indicator != null)
            {
                indicator.Hide();
            }
        }
    }

    private static bool TryResolveTargetRoot(Collider2D hit, out Transform root, out TargetKind kind)
    {
        EnemyHealth enemyHealth = hit.GetComponentInParent<EnemyHealth>();
        if (enemyHealth != null)
        {
            // Ignore secondary trigger zones (e.g. aggro/attack triggers) unless the collider sits on the enemy root itself.
            if (hit.isTrigger && hit.GetComponent<EnemyHealth>() == null)
            {
                root = null;
                kind = TargetKind.None;
                return false;
            }
            if (!enemyHealth.gameObject.activeInHierarchy || enemyHealth.currentHealth <= 0)
            {
                root = null;
                kind = TargetKind.None;
                return false;
            }
            root = enemyHealth.transform;
            kind = TargetKind.Enemy;
            return true;
        }

        DummyTarget dummy = hit.GetComponentInParent<DummyTarget>();
        if (dummy != null)
        {
            if (hit.isTrigger && hit.GetComponent<DummyTarget>() == null)
            {
                root = null;
                kind = TargetKind.None;
                return false;
            }
            if (!dummy.gameObject.activeInHierarchy)
            {
                root = null;
                kind = TargetKind.None;
                return false;
            }
            root = dummy.transform;
            kind = TargetKind.Enemy;
            return true;
        }

        IEnemy enemyInterface = hit.GetComponentInParent<IEnemy>();
        if (enemyInterface is Component enemyComp)
        {
            if (hit.isTrigger && hit.GetComponent<IEnemy>() == null)
            {
                root = null;
                kind = TargetKind.None;
                return false;
            }
            if (!enemyComp.gameObject.activeInHierarchy)
            {
                root = null;
                kind = TargetKind.None;
                return false;
            }
            root = enemyComp.transform;
            kind = TargetKind.Enemy;
            return true;
        }

        if (hit.CompareTag("Dummy"))
        {
            if (!hit.gameObject.activeInHierarchy)
            {
                root = null;
                kind = TargetKind.None;
                return false;
            }
            root = hit.transform;
            kind = TargetKind.Enemy;
            return true;
        }

        Destructible destructible = hit.GetComponentInParent<Destructible>();
        if (destructible != null)
        {
            if (!destructible.gameObject.activeInHierarchy)
            {
                root = null;
                kind = TargetKind.None;
                return false;
            }
            root = destructible.transform;
            kind = TargetKind.Breakable;
            return true;
        }

        root = null;
        kind = TargetKind.None;
        return false;
    }

    private static bool HasLineOfSight(Vector2 origin, Vector2 aimPoint, Transform targetRoot)
    {
        RaycastHit2D[] hits = Physics2D.LinecastAll(origin, aimPoint);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D c = hits[i].collider;
            if (c == null || c.isTrigger) continue;
            if (c.transform == targetRoot || c.transform.IsChildOf(targetRoot)) continue;

            if (c.GetComponentInParent<Indestructible>() != null)
            {
                return false;
            }
        }
        return true;
    }

    private sealed class AutoAimReticle : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Transform currentTarget;
        private float baseScale = 1f;

        private void Awake()
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = BuildCornerBracketSprite();
            sr.sortingOrder = 25;
            sr.enabled = false;
        }

        public void AttachTo(Transform target, Color color)
        {
            if (sr == null) return;
            currentTarget = target;
            sr.color = color;
            sr.enabled = true;

            Collider2D col = target.GetComponentInChildren<Collider2D>();
            float extent = col != null ? Mathf.Max(col.bounds.size.x, col.bounds.size.y) : 1f;
            baseScale = Mathf.Clamp(extent * 0.9f, 0.85f, 2.0f);
            UpdateTransform();
        }

        public void Hide()
        {
            currentTarget = null;
            if (sr != null) sr.enabled = false;
        }

        private void LateUpdate()
        {
            if (currentTarget == null || !IsValidTarget(currentTarget))
            {
                Hide();
                return;
            }
            UpdateTransform();
        }

        private void UpdateTransform()
        {
            Vector2 center = GetTargetAimPoint(currentTarget);
            transform.position = new Vector3(center.x, center.y, 0f);
            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 8f);
            transform.localScale = Vector3.one * (baseScale * pulse);
        }

        private static Sprite BuildCornerBracketSprite()
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = new Color(0.08f, 0.06f, 0.1f, 0.85f);
            Color core = Color.white;

            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            void SetCorner(int cx, int cy, int dx, int dy)
            {
                // Draw 4px corner L-bracket with subtle outer shadow
                for (int step = 0; step < 4; step++)
                {
                    int hx = cx + dx * step;
                    int hy = cy;
                    int vx = cx;
                    int vy = cy + dy * step;

                    if (hx >= 0 && hx < size && hy >= 0 && hy < size) pixels[hy * size + hx] = core;
                    if (vx >= 0 && vx < size && vy >= 0 && vy < size) pixels[vy * size + vx] = core;

                    int ox = hx;
                    int oy = cy - dy;
                    if (ox >= 0 && ox < size && oy >= 0 && oy < size && pixels[oy * size + ox].a == 0f)
                        pixels[oy * size + ox] = outline;

                    int ox2 = cx - dx;
                    int oy2 = vy;
                    if (ox2 >= 0 && ox2 < size && oy2 >= 0 && oy2 < size && pixels[oy2 * size + ox2].a == 0f)
                        pixels[oy2 * size + ox2] = outline;
                }
            }

            SetCorner(1, 1, 1, 1);
            SetCorner(14, 1, -1, 1);
            SetCorner(1, 14, 1, -1);
            SetCorner(14, 14, -1, -1);

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
