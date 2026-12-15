using UnityEngine;

public class ChaseState_Melee : EnemyState
{
    public Enemy_Melee enemy;
    private float lastTimeUpdatedDestination;

    public ChaseState_Melee(Enemy enemyBase, EnemyStateMachine stateMachine, string animBoolName) : base(enemyBase, stateMachine, animBoolName)
    {
        enemy = enemyBase as Enemy_Melee;
    }

    public override void Enter()
    {
        base.Enter();
        lastTimeUpdatedDestination = float.NegativeInfinity;
        enemy.agent.isStopped = false;
        enemy.agent.speed = enemy.chaseSpeed;
    }


    public override void Update()
    {
        base.Update();

        if (enemy.TryStartAttack()) return;
        enemy.FaceTarget(GetNextPathPoint());

        if (CanUpdateDestination())
        {
            enemy.agent.destination = enemy.player.transform.position;
        }
    }

    private bool CanUpdateDestination()
    {
        if (Time.time > lastTimeUpdatedDestination + .25f)
        {
            lastTimeUpdatedDestination = Time.time;
            return true;
        }
        return false;

}
}
