using UnityEngine;

public class TorchGoblinAI : BaseEnemy
{
    protected override void Reset()
    {
        base.Reset();
        detectionRange = 2.5f;
        loseAggroRange = 4.5f;
        moveSpeed = 2.2f;
        patrolRadius = 1.5f;
        patrolWaitTime = 2f;
        stopDistance = 0.1f;
        resumeChaseDistance = 0.4f;
        attackDamage = 10f;
        attackHitRadius = 0.6f;
        attackCooldown = 1.5f;
        knockbackForce = 3f;
    }
}
