using UnityEngine;

public class SnakeAI : BaseEnemy
{
    protected override void Reset()
    {
        base.Reset();
        detectionRange = 2.5f;
        loseAggroRange = 4.5f;
        moveSpeed = 3.5f;
        patrolRadius = 1.5f;
        patrolWaitTime = 1.5f;
        stopDistance = 0.1f;
        resumeChaseDistance = 0.4f;
        attackDamage = 8f;
        attackHitRadius = 0.5f;
        attackCooldown = 1f;
        knockbackForce = 2f;
    }
}
