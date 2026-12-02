using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : Singleton<PlayerController>
{
    public bool FacingLeft { get { return facingLeft; } }
    public Vector2 FacingDirection { get { return facingDirection; } }

    [SerializeField] private float moveSpeed = 1f;
    [SerializeField] private float dashSpeed = 4f;
    [SerializeField] private float moveAcceleration = 32f;
    [SerializeField] private float moveDeceleration = 26f;
    [SerializeField] private TrailRenderer myTrailRenderer;
    [SerializeField] private Transform weaponCollider;

    public int CurrentScene;
    private PlayerControls playerControls;
    private Vector2 movement;
    private Vector2 currentMoveVelocity;
    private Rigidbody2D rb;
    private Animator myAnimator;
    private SpriteRenderer mySpriteRender;
    private Knockback knockback;
    private float startingMoveSpeed;

    private bool facingLeft = false;
    private Vector2 facingDirection = Vector2.right;
    private float attackFacingLockTimer = 0f;
    private RuntimeAnimatorController baseAnimatorController;
    private bool isDashing = false;
    private float dashSpeedMultiplier = 1f;
    private float bonusMoveSpeedMultiplier = 1f;
    private bool canMove = true; // Movement toggle

    public void SetBonusMoveSpeedMultiplier(float multiplier)
    {
        bonusMoveSpeedMultiplier = Mathf.Clamp(multiplier, 0.2f, 2.5f);
    }
    private Vector2 attackLungeVelocity = Vector2.zero;
    private Coroutine attackLungeRoutine;
    private bool isBloodBathSubmerged = false;
    private Coroutine bloodBathRoutine;
    public bool IsSubmergedBloodBath => isBloodBathSubmerged;

    AudioManager audioManager;

    protected override void Awake()
    {
        base.Awake();
        audioManager = AudioManager.Instance;
        if (audioManager == null)
        {
            GameObject audioObj = GameObject.FindGameObjectWithTag("Audio");
            if (audioObj != null) audioManager = audioObj.GetComponent<AudioManager>();
            if (audioManager == null) audioManager = FindAnyObjectByType<AudioManager>();
        }
        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        myAnimator = GetComponent<Animator>();
        if (myAnimator != null) baseAnimatorController = myAnimator.runtimeAnimatorController;
        mySpriteRender = GetComponent<SpriteRenderer>();
        knockback = GetComponent<Knockback>();
        if (GetComponent<PlayerEnergy>() == null) gameObject.AddComponent<PlayerEnergy>();
    }

    private void Start()
    {
        playerControls.Combat.Dash.performed += _ => Dash();
        startingMoveSpeed = moveSpeed;
        UpdateAnimatorFacing(facingDirection);

        ActiveInventory.Instance.EquipStartingWeapon();
    }

    private void OnEnable()
    {
        if (playerControls == null) playerControls = new PlayerControls();
        playerControls.Enable();
    }

    private void OnDisable()
    {
        try
        {
            playerControls?.Disable();
        }
        catch (System.Exception)
        {
            // Suppress exception during teardown or scene unload
        }
    }

    private void Update()
    {
        if (attackFacingLockTimer > 0f)
        {
            attackFacingLockTimer -= Time.deltaTime;
        }

        if (!canMove)
        {
            movement = Vector2.zero;
            currentMoveVelocity = Vector2.zero;
            myAnimator.SetFloat("moveX", 0);
            myAnimator.SetFloat("moveY", 0);
            myAnimator.SetBool("isMoving", false);
            return;
        }

        PlayerInput();
    }

    private void FixedUpdate()
    {
        if (!canMove)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        AdjustPlayerFacingDirection();
        Move();
    }

    public Transform GetWeaponCollider()
    {
        return weaponCollider;
    }

    public void SetWeaponAnimatorOverride(RuntimeAnimatorController overrideController)
    {
        if (myAnimator == null) return;
        RuntimeAnimatorController target = overrideController != null ? overrideController : baseAnimatorController;
        if (target == null || myAnimator.runtimeAnimatorController == target) return;

        float fx = myAnimator.GetFloat("faceX");
        float fy = myAnimator.GetFloat("faceY");
        myAnimator.runtimeAnimatorController = target;
        myAnimator.SetFloat("faceX", fx);
        myAnimator.SetFloat("faceY", fy);
    }

    public Vector2 GetAimDirection()
    {
        return facingDirection.sqrMagnitude > 0.0001f ? facingDirection.normalized : Vector2.right;
    }

    public void FaceDirection(Vector2 dir, float lockDuration = 0.25f)
    {
        if (dir.sqrMagnitude <= 0.0001f) return;
        facingDirection = dir.normalized;
        if (lockDuration > 0f) attackFacingLockTimer = lockDuration;
        UpdateAnimatorFacing(facingDirection);
    }

    public void TriggerAttackAnimation(int comboStep = 1, Vector2? attackDir = null)
    {
        if (attackDir.HasValue && attackDir.Value.sqrMagnitude > 0.0001f)
        {
            FaceDirection(attackDir.Value, 0.26f);
        }
        if (myAnimator == null) return;
        myAnimator.SetInteger("ComboStep", comboStep);
        myAnimator.SetTrigger("Attack");
    }

    public void TriggerSkillQAnimation(Vector2? attackDir = null)
    {
        if (attackDir.HasValue && attackDir.Value.sqrMagnitude > 0.0001f)
        {
            FaceDirection(attackDir.Value, 0.36f);
        }
        if (myAnimator == null) return;
        myAnimator.SetTrigger("SkillQ");
    }

    public void SetWhirlwindAnimation(bool active)
    {
        if (myAnimator == null) return;
        myAnimator.SetBool("IsWhirlwind", active);
    }

    public void TriggerSkillEAnimation(Vector2? attackDir = null)
    {
        if (attackDir.HasValue && attackDir.Value.sqrMagnitude > 0.0001f)
        {
            FaceDirection(attackDir.Value, 0.25f);
        }
        if (myAnimator == null) return;
        myAnimator.SetTrigger("SkillE");
    }

    public void TeleportTo(Vector2 targetPos)
    {
        currentMoveVelocity = Vector2.zero;
        attackLungeVelocity = Vector2.zero;
        if (rb != null) rb.position = targetPos;
        transform.position = new Vector3(targetPos.x, targetPos.y, transform.position.z);
    }

    public void ApplyAttackLunge(float speed, float duration, Vector2? lungeDir = null)
    {
        if (!canMove || isDashing || speed <= 0f || duration <= 0f) return;
        if (knockback != null && knockback.GettingKnockedBack) return;
        if (PlayerHealth.Instance != null && PlayerHealth.Instance.isDead) return;

        Vector2 dir = (lungeDir.HasValue && lungeDir.Value.sqrMagnitude > 0.0001f)
            ? lungeDir.Value.normalized
            : (facingDirection.sqrMagnitude > 0.0001f ? facingDirection.normalized : Vector2.right);

        if (attackLungeRoutine != null) StopCoroutine(attackLungeRoutine);
        attackLungeRoutine = StartCoroutine(AttackLungeRoutine(speed, duration, dir));
    }

    private IEnumerator AttackLungeRoutine(float speed, float duration, Vector2 dir)
    {
        attackLungeVelocity = dir * speed;
        yield return new WaitForSeconds(duration);
        attackLungeVelocity = Vector2.zero;
        attackLungeRoutine = null;
    }

    private void PlayerInput()
    {
        movement = playerControls.Movement.Move.ReadValue<Vector2>();
        if (movement.sqrMagnitude > 1f)
        {
            movement.Normalize();
        }
        if (movement.sqrMagnitude > 0.001f && attackFacingLockTimer <= 0f)
        {
            facingDirection = movement.normalized;
        }
        myAnimator.SetFloat("moveX", movement.x);
        myAnimator.SetFloat("moveY", movement.y);
        myAnimator.SetBool("isMoving", movement.sqrMagnitude > 0.001f);
    }

    private void Move()
    {
        if (knockback.GettingKnockedBack || PlayerHealth.Instance.isDead) { return; }

        Vector2 desiredDir = movement;
        if ((dashSpeedMultiplier > 1.05f || isBloodBathSubmerged) && desiredDir.sqrMagnitude < 0.001f && facingDirection.sqrMagnitude > 0.001f)
        {
            desiredDir = facingDirection.normalized;
        }

        Vector2 targetVel = desiredDir * (startingMoveSpeed * dashSpeedMultiplier * bonusMoveSpeedMultiplier);
        if (dashSpeedMultiplier > 1.05f && !isBloodBathSubmerged)
        {
            currentMoveVelocity = targetVel;
        }
        else
        {
            float rate = isBloodBathSubmerged
                ? moveAcceleration * 1.45f
                : (desiredDir.sqrMagnitude > 0.001f ? moveAcceleration : moveDeceleration);
            currentMoveVelocity = Vector2.MoveTowards(currentMoveVelocity, targetVel, rate * Time.fixedDeltaTime);
        }

        rb.MovePosition(rb.position + (currentMoveVelocity + attackLungeVelocity) * Time.fixedDeltaTime);
    }

    private void AdjustPlayerFacingDirection()
    {
        if (attackFacingLockTimer > 0f) return;
        if (movement.sqrMagnitude > 0.001f)
        {
            UpdateAnimatorFacing(movement.normalized);
        }
    }

    private void UpdateAnimatorFacing(Vector2 dir)
    {
        if (dir.sqrMagnitude <= 0.0001f) return;
        float absX = Mathf.Abs(dir.x);
        float absY = Mathf.Abs(dir.y);

        float faceX;
        float faceY;
        if (absY > absX + 0.05f)
        {
            faceX = 0f;
            faceY = dir.y > 0f ? 1f : -1f;
            if (mySpriteRender != null) mySpriteRender.flipX = false;
            if (absX > 0.01f) facingLeft = dir.x < 0f;
        }
        else
        {
            faceX = 1f;
            faceY = 0f;
            if (absX > 0.01f)
            {
                facingLeft = dir.x < 0f;
                if (mySpriteRender != null) mySpriteRender.flipX = facingLeft;
            }
        }

        if (myAnimator != null)
        {
            myAnimator.SetFloat("faceX", faceX);
            myAnimator.SetFloat("faceY", faceY);
        }
    }

    private void Dash()
    {
        if (!canMove || isDashing || isBloodBathSubmerged) return;

        if (ActiveWeapon.Instance != null && ActiveWeapon.Instance.CurrentActiveWeapon is Bow activeBow && activeBow.TryActivateBloodBathDash())
        {
            return;
        }

        if (Stamina.Instance.CurrentStamina > 0)
        {
            audioManager.PlaySFX(audioManager.dash);
            Stamina.Instance.UseStamina();
            isDashing = true;
            if (myAnimator != null) myAnimator.SetTrigger("Dash");
            myTrailRenderer.emitting = true;
            StartCoroutine(EndDashRoutine());
        }
    }

    public void BeginBloodBathSubmerge(float duration, float speedMultiplier, System.Action<Vector2> onUpdatePos, System.Action onEmerge)
    {
        if (bloodBathRoutine != null) StopCoroutine(bloodBathRoutine);
        bloodBathRoutine = StartCoroutine(BloodBathSubmergeRoutine(duration, speedMultiplier, onUpdatePos, onEmerge));
    }

    public void CancelBloodBathSubmerge()
    {
        if (bloodBathRoutine != null)
        {
            StopCoroutine(bloodBathRoutine);
            bloodBathRoutine = null;
        }
        if (isBloodBathSubmerged)
        {
            isBloodBathSubmerged = false;
            dashSpeedMultiplier = 1f;
            transform.localScale = Vector3.one;
            if (mySpriteRender != null)
            {
                mySpriteRender.enabled = true;
                mySpriteRender.color = Color.white;
            }
            PlayerHealth.Instance?.SetBloodBathSubmerged(false);
        }
    }

    private IEnumerator BloodBathSubmergeRoutine(float duration, float speedMultiplier, System.Action<Vector2> onUpdatePos, System.Action onEmerge)
    {
        isBloodBathSubmerged = true;
        dashSpeedMultiplier = Mathf.Max(1.1f, speedMultiplier);
        if (myTrailRenderer != null) myTrailRenderer.emitting = false;
        PlayerHealth.Instance?.SetBloodBathSubmerged(true);

        // Quick fluid sink-into-blood-pool transition (0.10s)
        float sinkDur = 0.10f;
        float dur = Mathf.Max(0.25f, duration);
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            if (mySpriteRender != null)
            {
                if (elapsed < sinkDur)
                {
                    float s = 1f - Mathf.Clamp01(elapsed / sinkDur);
                    mySpriteRender.enabled = true;
                    mySpriteRender.color = Color.Lerp(new Color(0.85f, 0.05f, 0.12f, 0.25f), Color.white, s);
                    transform.localScale = new Vector3(1f + (1f - s) * 0.18f, Mathf.Max(0.18f, s), 1f);
                }
                else
                {
                    mySpriteRender.enabled = false;
                    transform.localScale = Vector3.one;
                }
            }
            onUpdatePos?.Invoke(transform.position);
            yield return null;
        }

        isBloodBathSubmerged = false;
        dashSpeedMultiplier = 1f;
        transform.localScale = Vector3.one;
        if (mySpriteRender != null)
        {
            mySpriteRender.enabled = true;
            mySpriteRender.color = Color.white;
        }
        PlayerHealth.Instance?.SetBloodBathSubmerged(false);
        TriggerSkillEAnimation(facingDirection);
        bloodBathRoutine = null;
        onEmerge?.Invoke();
    }

    private IEnumerator EndDashRoutine()
    {
        float dashTime = 0.22f;
        float dashCD = 0.23f;
        float elapsed = 0f;

        while (elapsed < dashTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dashTime);
            // Smooth ease-in-out curve: fast launch -> peak -> smooth glide back to run speed
            float curve = t < 0.2f
                ? Mathf.SmoothStep(0.35f, 1.0f, t / 0.2f)
                : Mathf.SmoothStep(1.0f, 0.0f, (t - 0.2f) / 0.8f);
            dashSpeedMultiplier = Mathf.Lerp(1f, dashSpeed, curve);
            yield return null;
        }

        dashSpeedMultiplier = 1f;
        moveSpeed = startingMoveSpeed;
        myTrailRenderer.emitting = false;
        yield return new WaitForSeconds(dashCD);
        isDashing = false;
    }

    public void DisableMovement()
    {
        canMove = false;
        rb.linearVelocity = Vector2.zero;
    }

    public void EnableMovement()
    {
        canMove = true;
    }
}
