using UnityEngine;

public class AttackState_Melee : EnemyState
{
    private Enemy_Melee enemy;
    private Vector3 attackDirection;
    private float attackMoveSpeed;

    private const float MAX_ATTACK_DISTANCE = 50f;
    public AttackState_Melee(Enemy enemyBase, EnemyStateMachine stateMachine, string animBoolName) : base(enemyBase, stateMachine, animBoolName)
    {
        enemy = enemyBase as Enemy_Melee;
    }

    public override void Enter()
    {
        base.Enter();
        stateTimer = 3f / Mathf.Max(.1f, enemy.attackData.animationSpeed);
        enemy.EnableWeaponModel(true);
        enemy.visuals.EnableWeaponTrail(true);

        attackMoveSpeed = enemy.attackData.moveSpeed;
        enemy.anim.SetFloat("AttackAnimationSpeed", enemy.attackData.animationSpeed);
        enemy.anim.SetFloat("AttackIndex", enemy.attackData.attackIndex);
        enemy.anim.SetFloat("SlashAttackIndex", Random.Range(0, 6));

        enemy.agent.isStopped = true;
        enemy.agent.velocity = Vector3.zero;

        attackDirection = enemy.transform.position + (enemy.transform.forward * MAX_ATTACK_DISTANCE);
    }

    public override void Exit()
    {
        base.Exit();
        enemy.anim.SetFloat("RecoveryIndex", Vector3.Distance(enemy.transform.position, enemy.player.position) <= 1 ? 1 : 0);

        enemy.visuals.EnableWeaponTrail(false);
    }

    public override void Update()
    {
        base.Update();

        if (enemy.ManualRotationActive())
        {
            enemy.FaceTarget(enemy.player.position);
            attackDirection = enemy.transform.position + (enemy.transform.forward * MAX_ATTACK_DISTANCE);
        }

        if (enemy.ManualMovementActive())
        {
            float gap = Mathf.Max(0, Vector3.Distance(enemy.transform.position, enemy.player.position) - .85f);
            var step = Vector3.MoveTowards(enemy.transform.position, attackDirection, Mathf.Min(gap, attackMoveSpeed * Time.deltaTime));
            enemy.agent.Move(step - enemy.transform.position);
        }
        if (triggerCalled || stateTimer <= 0)
            stateMachine.ChangeState(enemy.recoveryState);
    }
}
