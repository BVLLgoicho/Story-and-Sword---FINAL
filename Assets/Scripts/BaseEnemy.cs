using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(HealthSystem))]
public abstract class BaseEnemy : MonoBehaviour
{
    [Header("Detection")]
    public float detectionRange = 5f;
    public float loseAggroRange = 9f;

    [Header("Movement")]
    public float moveSpeed = 2f;

    [Header("Patrol")]
    public float patrolRadius = 3f;
    public float patrolWaitTime = 2f;

    [Header("Combat Spacing")]
    public float stopDistance = 0.15f;
    public float resumeChaseDistance = 0.5f;

    [Header("Attack")]
    public float attackDamage = 10f;
    public float attackHitRadius = 0.6f;
    public float attackCooldown = 1.5f;
    public float knockbackForce = 4f;
    public bool skipKnockbackOnPlayer = true;
    public Transform attackPoint;

    [Header("Targeting")]
    public LayerMask playerLayer;
    public Transform player;

    [Header("Audio")]
    public AudioClip attackSwingSound;
    public AudioClip attackHitSound;

    [Header("Refs")]
    public Animator anim;
    public SpriteRenderer spriteRenderer;

    protected enum State { Patrol, Chase, Attack, Cooldown }
    protected State state = State.Patrol;

    protected Rigidbody2D rb;
    protected HealthSystem health;
    protected Collider2D myCollider;
    protected Collider2D playerCollider;
    protected HealthSystem playerHealth;

    protected Vector2 patrolOrigin;
    protected Vector2 patrolTarget;
    protected float patrolWaitTimer;
    protected float lastAttackEndTime = -999f;
    protected bool isAttacking;
    protected bool playerSpotted;

    float patrolStuckTimer;
    Vector2 patrolPrevPosition;

    Vector2 lastFramePosition;
    Vector2 currentMoveDirection = Vector2.right;
    int stuckFrameCount;
    float stuckThreshold = 0.01f;

    protected virtual void Reset()
    {
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<HealthSystem>();
        myCollider = GetComponent<Collider2D>();

        if (anim == null) anim = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (health != null && health.entityId == "Entity")
            health.entityId = GetType().Name.Replace("AI", "");

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        patrolOrigin = transform.position;
        PickNewPatrolTarget();
        patrolPrevPosition = transform.position;
    }

    protected virtual void Start()
    {
        RefreshPlayerReference();
    }

    protected virtual void FixedUpdate()
    {
        if (health == null || health.IsDead)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (player == null || playerHealth == null || playerCollider == null)
            RefreshPlayerReference();

        if (player == null)
            return;

        if (isAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            SetAnimSpeed(0f);
            return;
        }

        float centerDist = Vector2.Distance(transform.position, player.position);

        if (!playerSpotted && centerDist <= detectionRange)
            playerSpotted = true;
        else if (playerSpotted && centerDist > loseAggroRange)
        {
            playerSpotted = false;
            state = State.Patrol;
        }

        float edgeDist = GetEdgeDist();

        if (playerSpotted)
            DecideCombatState(edgeDist);
        else if (state != State.Patrol)
            state = State.Patrol;

        switch (state)
        {
            case State.Patrol:
                DoPatrol();
                break;

            case State.Chase:
                DoChase();
                break;

            case State.Attack:
                DoAttack();
                break;

            case State.Cooldown:
                DoCooldown();
                break;
        }
    }

    protected void RefreshPlayerReference()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject == null)
        {
            player = null;
            playerCollider = null;
            playerHealth = null;
            return;
        }

        player = playerObject.transform;
        playerCollider = playerObject.GetComponent<Collider2D>();
        playerHealth = playerObject.GetComponent<HealthSystem>();
    }

    protected float GetEdgeDist()
    {
        if (player == null)
            return Mathf.Infinity;

        if (myCollider == null || playerCollider == null)
            return Vector2.Distance(transform.position, player.position);

        Vector2 closest = playerCollider.ClosestPoint(transform.position);
        return Vector2.Distance(myCollider.ClosestPoint(closest), closest);
    }

    protected virtual void DecideCombatState(float edgeDist)
    {
        if (state == State.Attack || state == State.Cooldown)
        {
            if (edgeDist > resumeChaseDistance)
                state = State.Chase;

            return;
        }

        state = edgeDist <= stopDistance ? (CanAttack() ? State.Attack : State.Cooldown) : State.Chase;
    }

    protected bool CanAttack()
    {
        return Time.time - lastAttackEndTime >= attackCooldown;
    }

    protected void DoPatrol()
    {
        if (patrolWaitTimer > 0f)
        {
            patrolWaitTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = Vector2.zero;
            SetAnimSpeed(0f);
            patrolStuckTimer = 0f;
            patrolPrevPosition = transform.position;
            return;
        }

        Vector2 toTarget = patrolTarget - (Vector2)transform.position;

        if (toTarget.sqrMagnitude < 0.05f)
        {
            patrolWaitTimer = patrolWaitTime;
            patrolStuckTimer = 0f;
            PickNewPatrolTarget();
            return;
        }

        patrolStuckTimer += Time.fixedDeltaTime;

        if (patrolStuckTimer >= 1f)
        {
            float moved = Vector2.Distance((Vector2)transform.position, patrolPrevPosition);

            if (moved < 0.05f)
            {
                PickNewPatrolTarget();
                patrolWaitTimer = patrolWaitTime;
                rb.linearVelocity = Vector2.zero;
                SetAnimSpeed(0f);
            }

            patrolStuckTimer = 0f;
            patrolPrevPosition = transform.position;
            return;
        }

        Vector2 dir = AxisAligned(toTarget);
        rb.linearVelocity = dir * (moveSpeed * 0.6f);
        FlipSprite(dir.x);
        SetAnimSpeed(rb.linearVelocity.magnitude);
    }

    protected virtual void DoChase()
    {
        if (player == null)
            return;

        float edgeDist = GetEdgeDist();

        if (edgeDist <= stopDistance)
        {
            rb.linearVelocity = Vector2.zero;
            SetAnimSpeed(0f);
            FlipSprite(player.position.x - transform.position.x);
            stuckFrameCount = 0;
            return;
        }

        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        Vector2 primaryDir = AxisAligned(toPlayer);
        Vector2 secondaryDir = GetSecondaryDirection(primaryDir);

        float distMoved = Vector2.Distance((Vector2)transform.position, lastFramePosition);

        if (distMoved < stuckThreshold)
        {
            stuckFrameCount++;
            if (stuckFrameCount >= 2)
            {
                currentMoveDirection = secondaryDir;
                stuckFrameCount = 0;
            }
        }
        else
        {
            currentMoveDirection = primaryDir;
            stuckFrameCount = 0;
        }

        lastFramePosition = transform.position;
        rb.linearVelocity = currentMoveDirection * moveSpeed;
        FlipSprite(currentMoveDirection.x);
        SetAnimSpeed(rb.linearVelocity.magnitude);
    }

    protected void DoAttack()
    {
        if (player == null)
            return;

        rb.linearVelocity = Vector2.zero;
        SetAnimSpeed(0f);
        FlipSprite(player.position.x - transform.position.x);
        TriggerAttack();
    }

    protected void DoCooldown()
    {
        if (player == null)
            return;

        rb.linearVelocity = Vector2.zero;
        SetAnimSpeed(0f);
        FlipSprite(player.position.x - transform.position.x);

        if (GetEdgeDist() > resumeChaseDistance)
        {
            state = State.Chase;
            return;
        }

        if (CanAttack())
            state = State.Attack;
    }

    protected virtual void TriggerAttack()
    {
        if (isAttacking) return;

        isAttacking = true;
        anim?.SetBool("isAttacking", true);
        AudioManager.Instance?.PlaySFX(attackSwingSound);
    }

    public virtual void DealDamage()
    {
        Vector2 origin = attackPoint != null ? (Vector2)attackPoint.position : (Vector2)transform.position;

        bool hitSomething = false;

        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, attackHitRadius, playerLayer);

        foreach (var hit in hits)
        {
            if (hit == null) continue;
            if (hit.gameObject == gameObject || hit.transform.IsChildOf(transform)) continue;

            HealthSystem hp = hit.GetComponent<HealthSystem>();

            if (hp != null && hp.isPlayer)
            {
                hp.TakeDamage(attackDamage);
                hitSomething = true;

                if (!skipKnockbackOnPlayer)
                {
                    hit.attachedRigidbody?.AddForce(
                        AxisAligned((Vector2)hit.transform.position - (Vector2)transform.position) * knockbackForce,
                        ForceMode2D.Impulse
                    );
                }
            }
        }

        if (!hitSomething)
        {
            RefreshPlayerReference();

            if (playerHealth != null && playerCollider != null)
            {
                float dist = Vector2.Distance(origin, playerCollider.ClosestPoint(origin));

                if (dist <= attackHitRadius)
                {
                    playerHealth.TakeDamage(attackDamage);
                    hitSomething = true;

                    if (!skipKnockbackOnPlayer)
                    {
                        playerCollider.attachedRigidbody?.AddForce(
                            AxisAligned((Vector2)player.position - (Vector2)transform.position) * knockbackForce,
                            ForceMode2D.Impulse
                        );
                    }
                }
            }
        }

        if (hitSomething)
            AudioManager.Instance?.PlaySFX(attackHitSound);
    }

    public virtual void EndAttack()
    {
        isAttacking = false;
        lastAttackEndTime = Time.time;
        anim?.SetBool("isAttacking", false);
        state = State.Cooldown;
    }

    protected void PickNewPatrolTarget()
    {
        patrolTarget = patrolOrigin + Random.insideUnitCircle * patrolRadius;
    }

    protected void FlipSprite(float xDir)
    {
        if (spriteRenderer != null && Mathf.Abs(xDir) > 0.05f)
            spriteRenderer.flipX = xDir < 0f;
    }

    protected void SetAnimSpeed(float speed)
    {
        anim?.SetFloat("speed", speed);
    }

    protected Vector2 AxisAligned(Vector2 d)
    {
        return Mathf.Abs(d.x) >= Mathf.Abs(d.y)
            ? new Vector2(Mathf.Sign(d.x), 0)
            : new Vector2(0, Mathf.Sign(d.y));
    }

    protected Vector2 GetSecondaryDirection(Vector2 primaryDir)
    {
        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        if (Mathf.Abs(primaryDir.x) > 0.5f)
            return toPlayer.y > 0 ? Vector2.up : Vector2.down;
        else
            return toPlayer.x > 0 ? Vector2.right : Vector2.left;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, loseAggroRange);

        if (attackPoint != null)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
            Gizmos.DrawWireSphere(attackPoint.position, attackHitRadius);
        }
    }
}