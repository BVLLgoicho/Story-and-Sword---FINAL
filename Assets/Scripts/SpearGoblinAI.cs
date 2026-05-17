using UnityEngine;

public class SpearGoblinAI : BaseEnemy
{
    [Header("Attack 2")]
    public float attack2Damage = 18f;
    public float attack2HitRadius = 0.9f;
    public float attack2KnockbackForce = 6f;
    [Range(0f, 1f)] public float attack2Weight = 0.4f;
    public AudioClip attackSwingSound2;
    public AudioClip attackHitSound2;

    private int currentAttack = 1;

    protected override void Reset()
    {
        base.Reset();
        detectionRange = 2.5f;
        loseAggroRange = 4.5f;
        moveSpeed = 2f;
        patrolRadius = 1.5f;
        patrolWaitTime = 2f;
        stopDistance = 0.2f;
        resumeChaseDistance = 0.6f;
        attackDamage = 12f;
        attackHitRadius = 0.7f;
        attackCooldown = 1.8f;
        knockbackForce = 4f;
    }

    protected override void TriggerAttack()
    {
        if (isAttacking) return;
        isAttacking = true;
        currentAttack = Random.value < attack2Weight ? 2 : 1;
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

    public override void EndAttack()
    {
        base.EndAttack();
        anim?.SetBool("isAttacking2", false);
    }

    public void DealDamage2()
    {
        Vector2 origin = attackPoint != null ? (Vector2)attackPoint.position : (Vector2)transform.position;

        bool hitSomething = false;

        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, attack2HitRadius, playerLayer);

        foreach (var hit in hits)
        {
            if (hit == null) continue;
            if (hit.gameObject == gameObject || hit.transform.IsChildOf(transform)) continue;

            HealthSystem hp = hit.GetComponent<HealthSystem>();

            if (hp != null && hp.isPlayer)
            {
                hp.TakeDamage(attack2Damage);
                hitSomething = true;

                if (!skipKnockbackOnPlayer)
                {
                    hit.attachedRigidbody?.AddForce(
                        AxisAligned((Vector2)hit.transform.position - (Vector2)transform.position) * attack2KnockbackForce,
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

                if (dist <= attack2HitRadius)
                {
                    playerHealth.TakeDamage(attack2Damage);
                    hitSomething = true;

                    if (!skipKnockbackOnPlayer)
                    {
                        playerCollider.attachedRigidbody?.AddForce(
                            AxisAligned((Vector2)player.position - (Vector2)transform.position) * attack2KnockbackForce,
                            ForceMode2D.Impulse
                        );
                    }
                }
            }
        }

        if (hitSomething)
            AudioManager.Instance?.PlaySFX(attackHitSound2);
    }
}