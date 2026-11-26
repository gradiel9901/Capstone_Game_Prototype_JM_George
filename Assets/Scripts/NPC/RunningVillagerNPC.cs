using TMPro;
using UnityEngine;

public class RunningVillagerNPC : MonoBehaviour
{
    [Header("Sprite Animation")]
    [SerializeField] private Sprite[] runFrames;
    [SerializeField] private Sprite[] runDownFrames;
    [SerializeField] private Sprite[] runUpFrames;
    [SerializeField] private Sprite[] runLeftFrames;
    [SerializeField] private Sprite[] runRightFrames;
    [SerializeField] private float animFps = 9f;

    [Header("Smooth Human-Like Flee AI")]
    [SerializeField] private float moveSpeed = 2.45f;
    [SerializeField] private float sprintSpeed = 3.05f;
    [SerializeField] private float steeringSmoothing = 8.5f;
    [SerializeField] private float dangerRadius = 6.2f;
    [SerializeField] private Vector2 boundsMin = new Vector2(-9.5f, -5.2f);
    [SerializeField] private Vector2 boundsMax = new Vector2(11.0f, 4.6f);

    [Header("Chat Bubble")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private TextMeshPro bubbleText;
    [SerializeField] private Transform bubbleRoot;
    [SerializeField] private string[] panicLines =
    {
        "HELP!",
        "RUN!!",
        "MONSTERS!",
        "SAVE US!",
        "THEY'RE EVERYWHERE!"
    };

    private Vector2 targetPos;
    private Vector2 currentVel;
    private Vector2 animDir = Vector2.down;
    private float dirSwitchLock;
    private float animTimer;
    private int frameIdx;
    private float lineTimer;
    private int lineIdx;
    private float bobPhase;

    public static int CasualtyCount { get; private set; }

    public static void ResetCasualtyCount()
    {
        CasualtyCount = 0;
    }

    public bool IsDead { get; private set; }

    public void Die(Vector2 hitDir)
    {
        if (IsDead) return;
        IsDead = true;
        CasualtyCount++;
        currentVel = Vector2.zero;

        if (bubbleRoot != null)
            bubbleRoot.gameObject.SetActive(false);

        transform.rotation = Quaternion.Euler(0f, 0f, hitDir.x >= 0f ? -90f : 90f);
        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(0.68f, 0.32f, 0.34f, 0.95f);
            spriteRenderer.sortingOrder = -1;
        }

        var fxGo = new GameObject("VillagerBloodBurst");
        fxGo.transform.position = transform.position;
        var ps = fxGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.35f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.06f, 0.12f, 1f), new Color(0.42f, 0.02f, 0.06f, 1f));
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 0.2f;
        var psr = fxGo.GetComponent<ParticleSystemRenderer>();
        psr.sortingOrder = 6;
        var defSh = Shader.Find("Sprites/Default");
        if (defSh != null) psr.material = new Material(defSh);
        ps.Play();
        Destroy(fxGo, 1.2f);
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (bubbleRoot == null) bubbleRoot = transform.Find("ChatBubble");
        if (bubbleText == null && bubbleRoot != null)
            bubbleText = bubbleRoot.GetComponentInChildren<TextMeshPro>(true);

        bobPhase = Random.Range(0f, Mathf.PI * 2f);
        lineIdx = Random.Range(0, Mathf.Max(1, panicLines.Length));
        lineTimer = Random.Range(0.5f, 2.2f);
        PickNewTarget();
        UpdateBubbleText();
    }

    private void Update()
    {
        if (IsDead) return;

        Vector2 pos = transform.position;

        // 1. Context-based 12-direction human-like escape steering:
        //    Evaluates all nearby boars, avoids running into buildings/trees/walls,
        //    prefers open streets, and maintains momentum so humans don't zig-zag.
        float closestBoarDist = float.MaxValue;
        foreach (var boar in CorruptedBoarAI.ActiveBoars)
        {
            if (boar == null) continue;
            float d = Vector2.Distance(pos, boar.transform.position);
            if (d < closestBoarDist) closestBoarDist = d;
        }

        bool inDanger = closestBoarDist < dangerRadius;
        if (!inDanger && Vector2.Distance(pos, targetPos) < 0.7f)
        {
            PickNewTarget();
        }

        Vector2 bestDir = ChooseSmartEscapeDirection(pos, inDanger);

        // 2. Sprint when a boar is dangerously close, jog briskly otherwise
        float targetSpeed = closestBoarDist < 3.4f ? sprintSpeed : moveSpeed;
        Vector2 targetVel = bestDir * targetSpeed;
        currentVel = Vector2.Lerp(currentVel, targetVel, 1f - Mathf.Exp(-steeringSmoothing * Time.deltaTime));

        pos += currentVel * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, boundsMin.x, boundsMax.x);
        pos.y = Mathf.Clamp(pos.y, boundsMin.y, boundsMax.y);
        transform.position = new Vector3(pos.x, pos.y, 0f);

        // 4. Directional animation with hysteresis so diagonals never flicker
        if (dirSwitchLock > 0f) dirSwitchLock -= Time.deltaTime;
        if (currentVel.sqrMagnitude > 0.05f && dirSwitchLock <= 0f)
        {
            Vector2 vn = currentVel.normalized;
            bool wantHoriz = Mathf.Abs(vn.x) > Mathf.Abs(vn.y) + 0.12f;
            bool wasHoriz = Mathf.Abs(animDir.x) >= Mathf.Abs(animDir.y);

            Vector2 nextCard = wantHoriz
                ? (vn.x >= 0f ? Vector2.right : Vector2.left)
                : (vn.y >= 0f ? Vector2.up : Vector2.down);

            if (!wantHoriz && wasHoriz && Mathf.Abs(vn.y) <= Mathf.Abs(vn.x) + 0.12f)
                nextCard = animDir;

            if (nextCard != animDir)
            {
                animDir = nextCard;
                dirSwitchLock = 0.22f;
            }
        }

        Sprite[] activeFrames = runFrames;
        bool hasDirectional = (runDownFrames != null && runDownFrames.Length > 0) ||
                              (runUpFrames != null && runUpFrames.Length > 0) ||
                              (runLeftFrames != null && runLeftFrames.Length > 0) ||
                              (runRightFrames != null && runRightFrames.Length > 0);

        if (hasDirectional)
        {
            if (animDir == Vector2.right && runRightFrames != null && runRightFrames.Length > 0)
            {
                activeFrames = runRightFrames;
                if (spriteRenderer != null) spriteRenderer.flipX = false;
            }
            else if (animDir == Vector2.left && runLeftFrames != null && runLeftFrames.Length > 0)
            {
                activeFrames = runLeftFrames;
                if (spriteRenderer != null) spriteRenderer.flipX = false;
            }
            else if (animDir == Vector2.up && runUpFrames != null && runUpFrames.Length > 0)
            {
                activeFrames = runUpFrames;
                if (spriteRenderer != null) spriteRenderer.flipX = false;
            }
            else if (runDownFrames != null && runDownFrames.Length > 0)
            {
                activeFrames = runDownFrames;
                if (spriteRenderer != null) spriteRenderer.flipX = false;
            }
        }
        else if (spriteRenderer != null && Mathf.Abs(animDir.x) > 0.1f)
        {
            spriteRenderer.flipX = animDir.x < 0f;
        }

        if (spriteRenderer != null && activeFrames != null && activeFrames.Length > 0)
        {
            animTimer += Time.deltaTime;
            float frameDur = 1f / Mathf.Max(1f, animFps);
            if (animTimer >= frameDur)
            {
                animTimer -= frameDur;
                frameIdx = (frameIdx + 1) % activeFrames.Length;
            }
            spriteRenderer.sprite = activeFrames[frameIdx % activeFrames.Length];
        }

        if (bubbleRoot != null)
        {
            float bob = Mathf.Sin(Time.time * 4.5f + bobPhase) * 0.04f;
            bubbleRoot.localPosition = new Vector3(0f, 1.25f + bob, 0f);
        }

        lineTimer -= Time.deltaTime;
        if (lineTimer <= 0f)
        {
            lineTimer = Random.Range(2.2f, 3.8f);
            lineIdx = (lineIdx + 1) % Mathf.Max(1, panicLines.Length);
            UpdateBubbleText();
        }
    }

    private Vector2 ChooseSmartEscapeDirection(Vector2 pos, bool inDanger)
    {
        const int numDirs = 12;
        Vector2 prevDir = currentVel.sqrMagnitude > 0.04f ? currentVel.normalized : (targetPos - pos).normalized;
        Vector2 toCenter = (new Vector2((boundsMin.x + boundsMax.x) * 0.5f, (boundsMin.y + boundsMax.y) * 0.5f) - pos).normalized;
        Vector2 toGoal = (targetPos - pos).sqrMagnitude > 0.01f ? (targetPos - pos).normalized : prevDir;

        float bestScore = float.NegativeInfinity;
        Vector2 bestDir = prevDir;

        for (int i = 0; i < numDirs; i++)
        {
            float ang = i * (Mathf.PI * 2f / numDirs);
            Vector2 cand = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float score = 0f;

            // A. Avoid ALL nearby boars (weighted by proximity)
            foreach (var boar in CorruptedBoarAI.ActiveBoars)
            {
                if (boar == null) continue;
                Vector2 toBoar = (Vector2)boar.transform.position - pos;
                float dist = toBoar.magnitude;
                if (dist < dangerRadius && dist > 0.05f)
                {
                    float weight = (dangerRadius - dist) / dangerRadius;
                    float alignment = Vector2.Dot(cand, toBoar / dist);
                    score -= alignment * weight * 3.4f;
                }
            }

            // B. Waypoint pull when not in immediate danger
            if (!inDanger)
            {
                score += Vector2.Dot(cand, toGoal) * 1.35f;
            }

            // C. Obstacle avoidance (steer around houses, trees, and props like a real person)
            RaycastHit2D[] hits = Physics2D.CircleCastAll(pos + new Vector2(0f, 0.25f), 0.28f, cand, 1.45f);
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                if (h.collider.GetComponent<RunningVillagerNPC>() != null) continue;
                if (h.collider.GetComponent<CorruptedBoarAI>() != null) continue;
                float clearFactor = Mathf.Clamp01(1f - (h.distance / 1.45f));
                score -= (2.2f + clearFactor * 2.5f);
                break;
            }

            // D. Keep away from map edges/corners so they don't trap themselves
            Vector2 probe = pos + cand * 1.4f;
            if (probe.x < boundsMin.x + 0.5f || probe.x > boundsMax.x - 0.5f ||
                probe.y < boundsMin.y + 0.5f || probe.y > boundsMax.y - 0.5f)
            {
                score += Vector2.Dot(cand, toCenter) * 1.8f - 1.6f;
            }

            // E. Momentum commitment so movement looks natural and purposeful
            if (prevDir.sqrMagnitude > 0.01f)
            {
                score += Vector2.Dot(cand, prevDir) * 0.55f;
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestDir = cand;
            }
        }

        return bestDir;
    }

    private void PickNewTarget()
    {
        float x = Random.Range(boundsMin.x + 1.2f, boundsMax.x - 1.2f);
        float y = Random.Range(boundsMin.y + 1.2f, boundsMax.y - 1.2f);
        targetPos = new Vector2(x, y);
    }

    private void UpdateBubbleText()
    {
        if (bubbleText != null && panicLines != null && panicLines.Length > 0)
        {
            bubbleText.text = panicLines[lineIdx];
        }
    }
}
