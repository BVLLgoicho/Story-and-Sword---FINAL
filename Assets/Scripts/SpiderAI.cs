using UnityEngine;

public class SpiderAI : BaseEnemy
{
    protected override void Reset()
    {
        base.Reset();
        detectionRange = 2.5f;
        loseAggroRange = 4.5f;
        moveSpeed = 2f;
        patrolRadius = 1.5f;
        patrolWaitTime = 2f;
        stopDistance = 0.15f;
        resumeChaseDistance = 0.5f;
        attackDamage = 12f;
        attackHitRadius = 0.6f;
        attackCooldown = 1.5f;
        knockbackForce = 3f;
    }
}
