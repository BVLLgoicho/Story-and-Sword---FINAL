using UnityEngine;

public class BearAI : BaseEnemy
{
    protected override void Reset()
    {
        base.Reset();
        detectionRange = 3f;
        loseAggroRange = 5.5f;
        moveSpeed = 2.5f;
        patrolRadius = 2f;
        patrolWaitTime = 2f;
        stopDistance = 0.2f;
        resumeChaseDistance = 0.8f;
        attackDamage = 20f;
        attackHitRadius = 0.8f;
        attackCooldown = 2f;
        knockbackForce = 6f;
    }
}
