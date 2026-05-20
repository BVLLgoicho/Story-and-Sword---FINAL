using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(HealthSystem))]
public class EnemyAI : MonoBehaviour
{
    public enum BehaviorType { Patroller, Aggressive, Static }

    [Header("Behavior")]
    public BehaviorType behavior = BehaviorType.Patroller;

    [Header("Detection / Movement")]
    public float detectionRange = 4f;
    public float loseAggroRange = 8f;
    public float moveSpeed = 1.5f;

    [Header("Combat Spacing (edge-to-edge)")]
    [Tooltip("Edge-to-edge distance at which the enemy stops to attack. 0 = touching colliders.")]
    public float stopDistance = 0.05f;
    [Tooltip("Edge-to-edge distance at which a stopped enemy will resume chasing. Must be > stopDistance.")]
    public float resumeChaseDistance = 0.4f;

    [Header("Patrol (solo Patroller)")]
    public float patrolRadius = 2f;
    public float patrolWaitTime = 2f;

    [Header("Combat — Attack 1")]
    public float attackDamage = 10f;
    public float attackHitRadius = 0.6f;
    public float attackCooldown = 1.5f;
    public float knockbackForce = 4f;
    [Tooltip("If true, the player will not be knocked back by this enemy's attacks (prevents chase-loop).")]
    public bool skipKnockbackOnPlayer = true;
    public Transform attackPoint;

    [Header("Combat — Attack 2")]
    [Tooltip("Enable a second melee attack chosen randomly during combat.")]
    public bool hasSecondAttack = false;
    [Range(0f, 1f), Tooltip("Probability (0–1) of choosing attack 2 when both are available.")]
    public float attack2Weight = 0.5f;
    public float attack2Damage = 15f;
    public float attack2HitRadius = 0.9f;
    public float attack2KnockbackForce = 6f;
    public AudioClip attackSwingSound2;
    public AudioClip attackHitSound2;

    [Header("Targeting")]
    public LayerMask playerLayer;
    public Transform player;

    [Header("Ranged Attack")]
    [Tooltip("If true, DealDamage fires a projectile instead of doing melee overlap damage.")]
    public bool isRanged = false;
    public GameObject projectilePrefab;
    public float projectileSpeed = 5f;
    [Tooltip("Where the projectile spawns. Falls back to attackPoint, then this transform.")]
    public Transform rangedFirePoint;
    [Tooltip("Optional VFX spawned at the fire point when casting (e.g. spell cast effect).")]
    public GameObject castEffectPrefab;

    [Header("Audio")]
    public AudioClip attackSwingSound;
    public AudioClip attackHitSound;

    [Header("Animator (opzionale)")]
    public Animator anim;
    public SpriteRenderer spriteRenderer;

    private enum State { Idle, Patrol, Chase, Attack, Cooldown }
    private State state = State.Idle;

    private Rigidbody2D rb;
    private HealthSystem health;
    private Collider2D myCollider;
    private Collider2D playerCollider;

    private Vector2 patrolOrigin;
    private Vector2 patrolTarget;
    private float patrolWaitTimer;
    private float patrolStuckTimer;
    private Vector2 patrolPrevPosition;
    private float lastAttackEndTime = -999f;
    private bool isAttacking;
    private bool playerSpotted = false;
    private int currentAttack = 1;
    private Vector2 lastFramePosition;
    private Vector2 currentMoveDirection = Vector2.right;
    private int stuckFrameCount;
    private float stuckThreshold = 0.01f;

    void Reset()
    {
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<HealthSystem>();
        myCollider = GetComponent<Collider2D>();

        if (anim == null) anim = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        patrolOrigin = transform.position;
        PickNewPatrolTarget();
        patrolPrevPosition = transform.position;
    }

    void Start()
    {
        if (player == null)
        {
            var allPlayers = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in allPlayers)
            {
                if (p.GetComponent<HealthSystem>() != null)
                {
                    player = p.transform;
                    break;
                }
            }
        }

        if (player != null)
            playerCollider = player.GetComponent<Collider2D>();

        state = behavior == BehaviorType.Patroller ? State.Patrol : State.Idle;
    }

    void FixedUpdate()
    {
        if (health == null || health.IsDead) return;
        if (player == null) return;

        if (isAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            UpdateAnimSpeed(0f);
            return;
        }

        // Use edge-to-edge distance so collider sizes don't matter
        float distToPlayer = GetEdgeDistanceToPlayer();

        switch (behavior)
        {
            case BehaviorType.Patroller: TickPatroller(distToPlayer); break;
            case BehaviorType.Aggressive: TickAggressive(distToPlayer); break;
            case BehaviorType.Static: TickStatic(distToPlayer); break;
        }

        switch (state)
        {
            case State.Patrol: DoPatrol(); break;
            case State.Chase: DoChase(); break;
            case State.Attack: DoAttack(); break;
            case State.Cooldown: DoCooldown(); break;
            case State.Idle: DoIdle(); break;
        }
    }

    /// <summary>
    /// Returns the gap between the enemy's collider and the player's collider.
    /// Returns 0 when they are touching/overlapping. Falls back to center distance if no colliders.
    /// </summary>
    float GetEdgeDistanceToPlayer()
    {
        if (myCollider == null || playerCollider == null)
            return Vector2.Distance(transform.position, player.position);

        // ClosestPoint returns the point on the collider closest to the given world point.
        // If the point is inside the collider, it returns that same point (distance 0).
        Vector2 closestOnPlayer = playerCollider.ClosestPoint(transform.position);
        Vector2 closestOnMe = myCollider.ClosestPoint(closestOnPlayer);
        return Vector2.Distance(closestOnMe, closestOnPlayer);
    }

    void TickPatroller(float dist)
    {
        float centerDist = Vector2.Distance(transform.position, player.position);
        if (!playerSpotted && centerDist <= detectionRange)
            playerSpotted = true;
        else if (playerSpotted && centerDist > loseAggroRange)
        {
            playerSpotted = false;
            state = State.Patrol;
        }

        if (playerSpotted)
            DecideCombatState(dist);
        else if (state != State.Patrol && state != State.Cooldown)
            state = State.Patrol;
    }

    void TickAggressive(float dist)
    {
        float centerDist = Vector2.Distance(transform.position, player.position);
        if (centerDist <= detectionRange)
            DecideCombatState(dist);
        else
            state = State.Idle;
    }

    void TickStatic(float dist)
    {
        DecideCombatState(dist);
    }

    /// <summary>
    /// Shared logic: in attack range = attack or hold position.
    /// Out of range = chase. Uses hysteresis (stopDistance vs resumeChaseDistance)
    /// to avoid the chase/attack flicker that causes body-pushing.
    /// </summary>
    void DecideCombatState(float dist)
    {
        // Already engaged: only break off if player runs away past resumeChaseDistance
        if (state == State.Attack || state == State.Cooldown)
        {
            if (dist > resumeChaseDistance)
                state = State.Chase;
            // else: stay in Attack/Cooldown, the cooldown timer will re-trigger Attack
            return;
        }

        // Currently chasing or idle: decide based on distance
        if (dist <= stopDistance)
        {
            // Close enough — stop and attack (or wait for cooldown)
            state = CanAttack() ? State.Attack : State.Cooldown;
        }
        else
        {
            state = State.Chase;
        }
    }

    bool CanAttack() => Time.time - lastAttackEndTime >= attackCooldown;

    void DoIdle()
    {
        rb.linearVelocity = Vector2.zero;
        UpdateAnimSpeed(0f);
    }

    void DoPatrol()
    {
        if (patrolWaitTimer > 0f)
        {
            patrolWaitTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = Vector2.zero;
            UpdateAnimSpeed(0f);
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
                UpdateAnimSpeed(0f);
            }
            patrolStuckTimer = 0f;
            patrolPrevPosition = transform.position;
            return;
        }

        Vector2 dir = GetAxisAlignedDirection(toTarget);
        rb.linearVelocity = dir * (moveSpeed * 0.6f);
        FlipSprite(dir.x);
        UpdateAnimSpeed(rb.linearVelocity.magnitude);
    }

    void DoChase()
    {
        float dist = GetEdgeDistanceToPlayer();

        // Stop short of the player so we don't body-push them
        if (dist <= stopDistance)
        {
            rb.linearVelocity = Vector2.zero;
            UpdateAnimSpeed(0f);
            // Face the player while waiting
            Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
            FlipSprite(toPlayer.x);
            stuckFrameCount = 0;
            return;
        }

        Vector2 toPlayer2 = (Vector2)player.position - (Vector2)transform.position;
        Vector2 primaryDir = GetAxisAlignedDirection(toPlayer2);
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
        UpdateAnimSpeed(rb.linearVelocity.magnitude);
    }

    void DoAttack()
    {
        rb.linearVelocity = Vector2.zero;
        UpdateAnimSpeed(0f);

        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        FlipSprite(toPlayer.x);
        StartAttackAnim();
    }

    void DoCooldown()
    {
        rb.linearVelocity = Vector2.zero;
        UpdateAnimSpeed(0f);

        // Face the player while cooling down
        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        FlipSprite(toPlayer.x);

        float dist = GetEdgeDistanceToPlayer();

        // Player walked away — chase
        if (dist > resumeChaseDistance)
        {
            state = State.Chase;
            return;
        }

        // Cooldown done and player still in range — attack again
        if (CanAttack())
        {
            state = State.Attack;
        }
    }

    void StartAttackAnim()
    {
        if (isAttacking) return;
        isAttacking = true;

        currentAttack = (hasSecondAttack && Random.value < attack2Weight) ? 2 : 1;

        if (currentAttack == 1)
        {
            anim?.SetBool("isAttacking", true);
            AudioManager.Instance?.PlaySFX(attackSwingSound);
        }
        else
        {
            anim?.SetBool("isAttacking2", true);
            AudioManager.Instance?.PlaySFX(attackSwingSound2);
        }
    }

    // Called by animation event on Attack1 clip
    public void DealDamage()
    {
        if (isRanged) { FireProjectile(); return; }
        ApplyMeleeHit(attackDamage, attackHitRadius, knockbackForce, attackHitSound);
    }

    // Called by animation event on Attack2 clip
    public void DealDamage2() =>
        ApplyMeleeHit(attack2Damage, attack2HitRadius, attack2KnockbackForce, attackHitSound2);

    void ApplyMeleeHit(float damage, float radius, float kbForce, AudioClip sfx)
    {
        Vector2 origin = attackPoint != null ? (Vector2)attackPoint.position : (Vector2)transform.position;
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, radius, playerLayer);

        if (hits.Length > 0)
            AudioManager.Instance?.PlaySFX(sfx);

        foreach (var hit in hits)
        {
            if (hit.gameObject == gameObject) continue;
            if (hit.transform.IsChildOf(transform)) continue;

            var hp = hit.GetComponent<HealthSystem>();
            if (hp != null) hp.TakeDamage(damage);

            bool isPlayerHit = hp != null && hp.isPlayer;
            if (skipKnockbackOnPlayer && isPlayerHit) continue;

            var rbHit = hit.attachedRigidbody;
            if (rbHit != null)
            {
                Vector2 delta = (Vector2)hit.transform.position - (Vector2)transform.position;
                Vector2 dir = GetAxisAlignedDirection(delta);
                rbHit.AddForce(dir * kbForce, ForceMode2D.Impulse);
            }
        }
    }

    void FireProjectile()
    {
        if (projectilePrefab == null || player == null) return;

        Transform firePoint = rangedFirePoint ?? attackPoint ?? transform;

        Vector2 direction = ((Vector2)player.position - (Vector2)firePoint.position).normalized;

        if (castEffectPrefab != null)
            Instantiate(castEffectPrefab, firePoint.position, Quaternion.identity);

        GameObject proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
        var projectile = proj.GetComponent<ShamanProjectile>();
        if (projectile != null)
            projectile.Initialize(direction, attackDamage, projectileSpeed, playerLayer, attackHitSound, player);
    }

    public void EndAttack()
    {
        isAttacking = false;
        lastAttackEndTime = Time.time;
        anim?.SetBool("isAttacking", false);
        anim?.SetBool("isAttacking2", false);
        state = State.Cooldown;
    }

    void PickNewPatrolTarget()
    {
        Vector2 randomOffset = Random.insideUnitCircle * patrolRadius;
        patrolTarget = patrolOrigin + randomOffset;
    }

    void FlipSprite(float xDir)
    {
        if (spriteRenderer == null) return;
        if (Mathf.Abs(xDir) > 0.05f)
            spriteRenderer.flipX = xDir < 0f;
    }

    void UpdateAnimSpeed(float speed)
    {
        if (anim != null)
            anim.SetFloat("speed", speed);
    }

    Vector2 GetAxisAlignedDirection(Vector2 delta)
    {
        float x = delta.x;
        float y = delta.y;
        if (Mathf.Abs(x) > Mathf.Abs(y))
            return new Vector2(Mathf.Sign(x), 0);
        else
            return new Vector2(0, Mathf.Sign(y));
    }

    Vector2 GetSecondaryDirection(Vector2 primaryDir)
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

        if (behavior == BehaviorType.Patroller)
        {
            Gizmos.color = Color.green;
            Vector3 origin = Application.isPlaying ? (Vector3)patrolOrigin : transform.position;
            Gizmos.DrawWireSphere(origin, patrolRadius);
        }

        if (attackPoint != null)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
            Gizmos.DrawWireSphere(attackPoint.position, attackHitRadius);
            if (hasSecondAttack)
            {
                Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
                Gizmos.DrawWireSphere(attackPoint.position, attack2HitRadius);
            }
        }
    }
}
