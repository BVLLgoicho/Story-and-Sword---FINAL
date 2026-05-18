using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(HealthSystem))]
public class TrollBoss : MonoBehaviour
{
    [Header("Detection / Movement")]
    public float detectionRange = 8f;
    public float moveSpeed = 1.5f;

    [Header("Combat Spacing (edge-to-edge)")]
    public float stopDistance = 0.3f;
    public float resumeChaseDistance = 1.2f;

    [Header("Normal Attack")]
    public float attackDamage = 15f;
    public float attackRadius = 1.0f;
    public float attackCooldown = 2.0f;
    public float knockbackForce = 6f;
    public Transform attackPoint;

    [Header("Heal Ability (Windup)")]
    [Range(0f, 1f)] public float healThreshold = 0.45f;
    [Range(0f, 1f)] public float healPercent = 0.30f;
    public float healCooldown = 12f;
    public float recoveryDuration = 2.5f;
    public AudioClip healSound;

    [Header("Phase 2 (≤ 50% HP)")]
    public float phase2SpeedBonus = 0.5f;

    [Header("Targeting")]
    public LayerMask playerLayer;
    public Transform player;

    [Header("Audio")]
    public AudioClip swingSound;
    public AudioClip hitSound;
    public AudioSource aggroAudioSource;

    [Header("Animator")]
    public Animator anim;
    public SpriteRenderer spriteRenderer;

    [Header("Death Effect")]
    [Tooltip("Child GameObject (keep it DISABLED in Inspector). It will be enabled when the boss dies, playing Troll_Clib Part2 automatically.")]
    public GameObject deathEffectObject;

    // Animator parameter names
    const string SPEED        = "speed";
    const string IS_ATTACKING = "isAttacking";
    const string IS_HEALING   = "isWindingUp";
    const string IS_RECOVERING = "isRecovering";
    const string IS_DEAD      = "isDead";

    private enum State { Idle, Chase, Attack, Heal, Recovery, Dead }
    private State state = State.Idle;

    private Rigidbody2D rb;
    private HealthSystem health;
    private Collider2D myCollider;
    private Collider2D playerCollider;

    private float lastAttackEndTime = -999f;
    private float lastHealEndTime   = -999f;
    private bool  isActing;
    private bool  isPhase2;
    private bool  playerSpotted;

    void Reset()
    {
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Awake()
    {
        rb         = GetComponent<Rigidbody2D>();
        health     = GetComponent<HealthSystem>();
        myCollider = GetComponent<Collider2D>();

        if (anim == null) anim = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        rb.gravityScale   = 0f;
        rb.freezeRotation = true;

        health.doNotDestroyOnDeath = true;
        if (health.entityId == "Entity") health.entityId = "TrollBoss";
    }

    void Start()
    {
        if (player == null)
        {
            foreach (var p in GameObject.FindGameObjectsWithTag("Player"))
            {
                if (p.GetComponent<HealthSystem>() != null) { player = p.transform; break; }
            }
        }
        if (player != null)
            playerCollider = player.GetComponent<Collider2D>();

        aggroAudioSource?.Stop();
    }

    void FixedUpdate()
    {
        if (state == State.Dead) return;

        if (health.IsDead) { EnterDead(); return; }

        CheckPhaseTransition();

        if (isActing)
        {
            rb.linearVelocity = Vector2.zero;
            SetAnimSpeed(0f);
            return;
        }

        if (player == null) return;

        float centerDist = Vector2.Distance(transform.position, player.position);
        if (!playerSpotted && centerDist <= detectionRange)
        {
            playerSpotted = true;
            aggroAudioSource?.Play();
        }
        if (!playerSpotted) { DoIdle(); return; }

        float edgeDist = GetEdgeDistanceToPlayer();

        if (edgeDist <= stopDistance)
            DecideCombatAction();
        else
            DoChase();
    }

    // ---- Phase ----

    void CheckPhaseTransition()
    {
        if (!isPhase2 && health.currentHealth <= health.maxHealth * 0.5f)
            isPhase2 = true;
    }

    float CurrentSpeed => moveSpeed + (isPhase2 ? phase2SpeedBonus : 0f);

    // ---- State handlers ----

    void DoIdle()
    {
        rb.linearVelocity = Vector2.zero;
        SetAnimSpeed(0f);
    }

    void DoChase()
    {
        Vector2 dir = GetAxisAlignedDirection((Vector2)player.position - (Vector2)transform.position);
        rb.linearVelocity = dir * CurrentSpeed;
        FlipSprite(dir.x);
        SetAnimSpeed(rb.linearVelocity.magnitude);
        state = State.Chase;
    }

    void DecideCombatAction()
    {
        rb.linearVelocity = Vector2.zero;
        SetAnimSpeed(0f);
        FacePlayer();

        bool belowThreshold = health.currentHealth <= health.maxHealth * healThreshold;
        bool doHeal         = belowThreshold && CanHeal();

        if (doHeal)           TriggerHealState();
        else if (CanAttack()) StartNormalAttack();
        // else: wait in place for cooldown
    }

    bool CanAttack() => Time.time - lastAttackEndTime >= attackCooldown;
    bool CanHeal()   => Time.time - lastHealEndTime   >= healCooldown;

    void StartNormalAttack()
    {
        isActing = true;
        state    = State.Attack;
        anim?.SetBool(IS_ATTACKING, true);
        AudioManager.Instance?.PlaySFX(swingSound);
    }

    void TriggerHealState()
    {
        isActing = true;
        state    = State.Heal;
        anim?.SetBool(IS_HEALING, true);
        AudioManager.Instance?.PlaySFX(healSound);
    }

    // ---- Animation Events ----

    // Troll_Attack → hit frame
    public void DealDamage()
    {
        ApplyMeleeHit(attackDamage, attackRadius, knockbackForce);
    }

    // Troll_Attack → last frame
    public void EndAttack()
    {
        isActing = false;
        lastAttackEndTime = Time.time;
        anim?.SetBool(IS_ATTACKING, false);
        state = State.Chase;
    }

    // Troll_Windup → frame where loading begins
    public void StartHeal()
    {
        health.SetInvulnerable(true);
    }

    // Troll_Windup → frame where loading ends (boss heals and becomes vulnerable again)
    public void FinishHeal()
    {
        health.Heal(health.maxHealth * healPercent);
        health.SetInvulnerable(false);
        anim?.SetBool(IS_HEALING, false);
        lastHealEndTime = Time.time;
        EnterRecovery();
    }

    // Troll_Recovery → last frame (optional — coroutine timer also ends it)
    public void EndRecovery()
    {
        StopAllCoroutines();
        isActing = false;
        anim?.SetBool(IS_RECOVERING, false);
        state = State.Chase;
    }

    // Troll_Dead → last frame
    public void OnDeathAnimComplete()
    {
        QuestManager.Instance?.RegisterKill(health.entityId);
        Destroy(gameObject);
    }

    // ---- Recovery ----

    void EnterRecovery()
    {
        state    = State.Recovery;
        isActing = true;
        anim?.SetBool(IS_RECOVERING, true);
        StartCoroutine(RecoveryTimer());
    }

    IEnumerator RecoveryTimer()
    {
        yield return new WaitForSeconds(recoveryDuration);
        EndRecovery();
    }

    // ---- Death ----

    void EnterDead()
    {
        state    = State.Dead;
        isActing = true;
        StopAllCoroutines();
        rb.linearVelocity = Vector2.zero;
        if (myCollider != null) myCollider.enabled = false;
        health.SetInvulnerable(false);
        anim?.SetBool(IS_ATTACKING, false);
        anim?.SetBool(IS_HEALING, false);
        anim?.SetBool(IS_RECOVERING, false);
        anim?.SetBool(IS_DEAD, true);
        deathEffectObject?.SetActive(true);
    }

    // ---- Damage helper ----

    void ApplyMeleeHit(float damage, float radius, float kbForce)
    {
        Vector2 origin = attackPoint != null ? (Vector2)attackPoint.position : (Vector2)transform.position;
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, radius, playerLayer);

        if (hits.Length > 0) AudioManager.Instance?.PlaySFX(hitSound);

        foreach (var hit in hits)
        {
            var hp = hit.GetComponent<HealthSystem>();
            if (hp != null) hp.TakeDamage(damage);

            var rbHit = hit.attachedRigidbody;
            if (rbHit != null)
            {
                Vector2 dir = ((Vector2)hit.transform.position - (Vector2)transform.position).normalized;
                rbHit.AddForce(dir * kbForce, ForceMode2D.Impulse);
            }
        }
    }

    // ---- Helpers ----

    float GetEdgeDistanceToPlayer()
    {
        if (myCollider == null || playerCollider == null)
            return Vector2.Distance(transform.position, player.position);
        Vector2 closest = playerCollider.ClosestPoint(transform.position);
        return Vector2.Distance(myCollider.ClosestPoint(closest), closest);
    }

    void FacePlayer()
    {
        if (player != null) FlipSprite(player.position.x - transform.position.x);
    }

    void FlipSprite(float xDir)
    {
        if (spriteRenderer == null || Mathf.Abs(xDir) < 0.05f) return;
        spriteRenderer.flipX = xDir < 0f;
    }

    void SetAnimSpeed(float speed) => anim?.SetFloat(SPEED, speed);

    Vector2 GetAxisAlignedDirection(Vector2 delta) =>
        Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
            ? new Vector2(Mathf.Sign(delta.x), 0)
            : new Vector2(0, Mathf.Sign(delta.y));

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        if (attackPoint == null) return;
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.4f);
        Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
    }
}
