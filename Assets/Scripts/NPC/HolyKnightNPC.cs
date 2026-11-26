using System.Collections;
using UnityEngine;

public class HolyKnightNPC : MonoBehaviour
{
    public enum KnightState { Idle, Walk, Run, Attack, Death }

    [Header("Identity")]
    [SerializeField] private string knightName = "Holy Knight";
    [SerializeField] private KnightState currentState = KnightState.Idle;
    [SerializeField] private float animFps = 6f;
    [SerializeField] private bool facingLeftByDefault = false;

    [Header("Animations")]
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Sprite[] runFrames;
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private Sprite[] deathFrames;

    private SpriteRenderer sr;
    private float animTimer;
    private int frameIdx;
    private Coroutine moveRoutine;

    public string KnightName => knightName;
    public Sprite PortraitSprite => (idleFrames != null && idleFrames.Length > 0) ? idleFrames[0] : (sr != null ? sr.sprite : null);

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        currentState = KnightState.Idle;
        if (sr != null)
        {
            sr.flipX = facingLeftByDefault;
            if (idleFrames != null && idleFrames.Length > 0)
                sr.sprite = idleFrames[0];
        }
    }

    public void SetFacing(bool faceLeft)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = faceLeft;
    }

    public void MoveToPosition(Vector3 targetPos, float speed = 2.2f, bool? endFaceLeft = null)
    {
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(MovePathRoutine(new[] { targetPos }, speed, endFaceLeft, null));
    }

    public void MoveAlongPath(Vector3[] waypoints, float speed = 2.6f, bool? endFaceLeft = null, System.Action onArrived = null)
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            onArrived?.Invoke();
            return;
        }
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(MovePathRoutine(waypoints, speed, endFaceLeft, onArrived));
    }

    private IEnumerator MovePathRoutine(Vector3[] waypoints, float speed, bool? endFaceLeft, System.Action onArrived)
    {
        SetState(KnightState.Walk);
        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector3 targetPos = waypoints[i];
            while (Vector3.Distance(transform.position, targetPos) > 0.06f)
            {
                Vector3 delta = targetPos - transform.position;
                if (Mathf.Abs(delta.x) > 0.02f) SetFacing(delta.x < 0f);
                transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);
                yield return null;
            }
            transform.position = targetPos;
        }
        SetState(KnightState.Idle);
        if (endFaceLeft.HasValue) SetFacing(endFaceLeft.Value);
        moveRoutine = null;
        onArrived?.Invoke();
    }

    public void SetState(KnightState newState)
    {
        if (currentState == newState) return;
        currentState = newState;
        frameIdx = 0;
        animTimer = 0f;
    }

    private void Update()
    {
        if (sr == null) return;

        // Calm 2-frame breathing Idle using only the first 2 front-facing idle frames
        if (currentState == KnightState.Idle)
        {
            if (idleFrames == null || idleFrames.Length == 0) return;
            int idleCount = Mathf.Min(2, idleFrames.Length);
            animTimer += Time.deltaTime;
            float idleDur = 1f / 2.2f;
            if (animTimer >= idleDur)
            {
                animTimer -= idleDur;
                frameIdx = (frameIdx + 1) % idleCount;
            }
            sr.sprite = idleFrames[frameIdx % idleCount];
            return;
        }

        Sprite[] frames = GetActiveFrames();
        if (frames == null || frames.Length == 0) return;

        animTimer += Time.deltaTime;
        float dur = 1f / Mathf.Max(1f, animFps);
        if (animTimer >= dur)
        {
            animTimer -= dur;
            if (currentState == KnightState.Death)
                frameIdx = Mathf.Min(frameIdx + 1, frames.Length - 1);
            else
                frameIdx = (frameIdx + 1) % frames.Length;
        }
        sr.sprite = frames[frameIdx % frames.Length];
    }

    private void LateUpdate()
    {
        if (sr == null || PlayerController.Instance == null) return;
        var playerSr = PlayerController.Instance.GetComponent<SpriteRenderer>();
        if (playerSr == null) return;

        sr.sortingLayerID = playerSr.sortingLayerID;
        // Keep Player at sortingOrder >= 2 so knights behind Player (order 1) stay above Foreground (-1)
        if (playerSr.sortingOrder < 2) playerSr.sortingOrder = 2;

        bool knightBehindPlayer = transform.position.y >= PlayerController.Instance.transform.position.y;
        sr.sortingOrder = knightBehindPlayer ? playerSr.sortingOrder - 1 : playerSr.sortingOrder + 1;
    }

    private Sprite[] GetActiveFrames()
    {
        switch (currentState)
        {
            case KnightState.Walk: return walkFrames;
            case KnightState.Run: return runFrames;
            case KnightState.Attack: return attackFrames;
            case KnightState.Death: return deathFrames;
            default: return idleFrames;
        }
    }
}
