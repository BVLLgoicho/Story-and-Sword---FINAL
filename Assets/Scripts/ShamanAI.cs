using UnityEngine;

public class ShamanAI : BaseEnemy
{
    [Header("Ranged")]
    public GameObject projectilePrefab;
    public float projectileSpeed = 5f;
    public Transform rangedFirePoint;
    public GameObject castEffectPrefab;

    [Header("Keep Distance")]
    public float preferredRange = 2.5f;
    public float fleeSpeed = 2.5f;

    protected override void Reset()
    {
        base.Reset();
        detectionRange = 3.5f;
        loseAggroRange = 6f;
        moveSpeed = 1.8f;
        patrolRadius = 2f;
        patrolWaitTime = 2.5f;
        stopDistance = 0.3f;
        resumeChaseDistance = 1f;
        attackDamage = 15f;
        attackCooldown = 3f;
        knockbackForce = 0f;
        skipKnockbackOnPlayer = true;
    }

    protected override void DecideCombatState(float edgeDist)
    {
        if (state == State.Attack || state == State.Cooldown)
        {
            if (edgeDist > preferredRange * 1.5f) state = State.Chase;
            return;
        }
        state = edgeDist <= preferredRange ? (CanAttack() ? State.Attack : State.Cooldown) : State.Chase;
    }

    protected override void DoChase()
    {
        float edgeDist = GetEdgeDist();

        if (edgeDist < preferredRange * 0.5f)
        {
            Vector2 awayDir = AxisAligned((Vector2)transform.position - (Vector2)player.position);
            rb.linearVelocity = awayDir * fleeSpeed;
            FlipSprite(-awayDir.x);
            SetAnimSpeed(rb.linearVelocity.magnitude);
            return;
        }

        if (edgeDist <= preferredRange)
        {
            rb.linearVelocity = Vector2.zero;
            SetAnimSpeed(0f);
            FlipSprite(player.position.x - transform.position.x);
            return;
        }

        Vector2 dir = AxisAligned((Vector2)player.position - (Vector2)transform.position);
        rb.linearVelocity = dir * moveSpeed;
        FlipSprite(dir.x);
        SetAnimSpeed(rb.linearVelocity.magnitude);
    }

    public override void DealDamage()
    {
        if (projectilePrefab == null || player == null) return;
        Transform firePoint = rangedFirePoint ?? attackPoint ?? transform;
        Vector2 direction = ((Vector2)player.position - (Vector2)firePoint.position).normalized;
        if (castEffectPrefab != null)
            Instantiate(castEffectPrefab, firePoint.position, Quaternion.identity);
        var proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
        proj.GetComponent<ShamanProjectile>()?.Initialize(direction, attackDamage, projectileSpeed, playerLayer, attackHitSound, player);
    }
}
