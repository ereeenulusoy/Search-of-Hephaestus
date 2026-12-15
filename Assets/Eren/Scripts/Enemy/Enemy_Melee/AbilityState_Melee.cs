using UnityEngine;

public class AbilityState_Melee : EnemyState
{
    private Enemy_Melee enemy;
    private Vector3 movementDirection;

    private const float MAX_MOVEMENT_DISTANCE = 20f;

    private bool released;
    public AbilityState_Melee(Enemy enemyBase, EnemyStateMachine stateMachine, string animBoolName) : base(enemyBase, stateMachine, animBoolName)
    {
        enemy = enemyBase as Enemy_Melee;

    }

    public override void Enter()
    {
        base.Enter();
        enemy.EnableWeaponModel(true);
        released = false;
        stateTimer = 3.4f;
        enemy.agent.isStopped = true;
        enemy.agent.velocity = Vector3.zero;
        movementDirection = enemy.transform.position + (enemy.transform.forward * MAX_MOVEMENT_DISTANCE);
    }

    public override void Exit()
    {
        base.Exit();
        enemy.EnableWeaponModel(true);
        enemy.anim.SetFloat("RecoveryIndex", 0);
    }
    public override void Update()
    {
        base.Update();

        if (enemy.ManualRotationActive())
        {
            enemy.FaceTarget(enemy.player.position);
            movementDirection = enemy.transform.position + (enemy.transform.forward * MAX_MOVEMENT_DISTANCE);

        }

        if (enemy.ManualMovementActive())
        {
            var speed = enemy.moveSpeed * (released ? .45f : 1f);
            float gap = Mathf.Max(0, Vector3.Distance(enemy.transform.position, enemy.player.position) - 2.5f);
            var step = Vector3.MoveTowards(enemy.transform.position, movementDirection, Mathf.Min(gap, speed * Time.deltaTime));
            enemy.agent.Move(step - enemy.transform.position);
        }

        if (triggerCalled || stateTimer <= 0)
            stateMachine.ChangeState(enemy.recoveryState);
    }

    public override void AbilityTrigger()
    {
        if (released) return;
        released = true;
        enemy.ThrowAxe();
    }
}
