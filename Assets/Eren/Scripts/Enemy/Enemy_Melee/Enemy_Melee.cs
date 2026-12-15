using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct AttackData_EnemyMelee
{
    public string attackName;
    public float attackRange;
    public float moveSpeed;
    public float attackIndex;

    [Range(1,10)]
    public float animationSpeed;
    public AttackType_Melee attackType;
}

public enum AttackType_Melee { Close, Charge}
public enum EnemyMelee_Type {Regular , Shield, Dodge, Thrower}

public class Enemy_Melee : Enemy
{

    public Enemy_Visuals visuals {  get; private set; } 
    #region States
    public IdleState_Melee idleState {  get; private set; }
    public MoveState_Melee moveState { get; private set; }
    public RecoveryState_Melee recoveryState { get; private set; }
    public ChaseState_Melee chaseState { get; private set; }
    public AttackState_Melee attackState { get; private set; }
    public DeadState_Melee deadState { get; private set; }
    public AbilityState_Melee abilityState { get; private set; }

    #endregion

    [Header("Enemy Settings")]
    public EnemyMelee_Type meleeType;
    [SerializeField] private Transform shieldTransform;
    public float dodgeCooldown;
    private float lastTimeDodge = -10;

    [Header("Axe Throw Ability")]
    public GameObject axePrefab;
    public float axeFlySpeed;
    public float axeAimTimer;
    public float axeThrowCooldown;
    private float lastTimeAxeThrown = float.NegativeInfinity;
    private float dodgeEnds;
    public Transform axeStartPoint;

    [Header("Attack Data")]
    public AttackData_EnemyMelee attackData;
    public List<AttackData_EnemyMelee> attackList = new();


    protected override void Awake()
    {
        base.Awake();
        visuals = GetComponent<Enemy_Visuals>();
        idleState = new IdleState_Melee(this , stateMachine, "Idle");
        moveState = new MoveState_Melee(this , stateMachine , "Move");
        recoveryState = new RecoveryState_Melee(this, stateMachine, "Recovery");
        chaseState = new ChaseState_Melee(this, stateMachine, "Chase");
        attackState = new AttackState_Melee(this, stateMachine, "Attack");
        deadState = new DeadState_Melee(this , stateMachine, "Idle");//Idle anim is just placeholder.we use radgoll.
        abilityState = new AbilityState_Melee(this, stateMachine, "AxeThrow");
    }

    protected override void Start()
    {
        base.Start();

        InitializePerk();
        visuals.SetupLook();
        LoadAttackData();
        stateMachine.Initialize(idleState);
    }

    protected override void Update()
    {
        if (!player || IsDead || !agent.isOnNavMesh) return;
        base.Update();

        stateMachine.currentState.Update();

    }

    public override void EnterBattleMode()
    {
        if (inBattleMode)
            return;
        base.EnterBattleMode();
        stateMachine.ChangeState(recoveryState);
    }

    private void LoadAttackData()
    {
        if (!visuals.currentWeaponModel) return;
        Enemy_WeaponModel currentWeapon = visuals.currentWeaponModel.GetComponent<Enemy_WeaponModel>();

        if (currentWeapon.weaponData != null && currentWeapon.weaponData.attackData.Count > 0)
        {
            attackList = new List<AttackData_EnemyMelee>(currentWeapon.weaponData.attackData);   
            turnSpeed = currentWeapon.weaponData.turnSpeed; 
        }
    }
    private void InitializePerk()
    {
        if (shieldTransform) shieldTransform.gameObject.SetActive(meleeType == EnemyMelee_Type.Shield);
        if (meleeType == EnemyMelee_Type.Regular) visuals.SetupWeaponType(Enemy_MeleeWeaponType.OneHand);
        if (meleeType == EnemyMelee_Type.Thrower)
        {
            visuals.SetupWeaponType(Enemy_MeleeWeaponType.Throw);
        }

        if (meleeType == EnemyMelee_Type.Shield)
        {
            anim.SetFloat("ChaseIndex", 1);

            visuals.SetupWeaponType(Enemy_MeleeWeaponType.OneHand);

        }
        if (meleeType == EnemyMelee_Type.Dodge)
        {
            visuals.SetupWeaponType(Enemy_MeleeWeaponType.Unarmed);
        }
    }

    public override void GetHit(int damage = 1)
    {
        base.GetHit(damage);

        if(healthPoints <=0 && stateMachine.currentState != deadState)
         stateMachine.ChangeState(deadState);
    }
    public void ActivateDodgeRoll()
    {
        if (meleeType != EnemyMelee_Type.Dodge)
            return;

        if (stateMachine.currentState != chaseState)
            return;

        if (Vector3.Distance(transform.position, player.position) < 2.25f)
            return;

        float dodgeAnimationDuration = GetAnimationClipDuration("Dodge Roll");


        if (Time.time > lastTimeDodge + dodgeCooldown + dodgeAnimationDuration)
        {
            lastTimeDodge = Time.time;
            dodgeEnds = Time.time + dodgeAnimationDuration;
            anim.SetTrigger("Dodge");
        }
    }
    public void EnableWeaponModel(bool active)
    {   
        if (visuals.currentWeaponModel) visuals.currentWeaponModel.SetActive(active);
    }

    public void ThrowAxe()
    {
        lastTimeAxeThrown = Time.time;
        EnableWeaponModel(false);
        GameObject newAxe = ObjectPool.instance.GetObject(axePrefab, axeStartPoint);

        newAxe.GetComponent<Enemy_Axe>().AxeSetup(axeFlySpeed, player, axeAimTimer);
    }
    // Both chase and recovery use the same decision. Reading the cooldown never consumes it.
    public bool TryStartAttack()
    {
        if (Time.time < dodgeEnds) return false;
        float distance = Vector3.Distance(transform.position, player.position);
        int choices = 0;
        bool hasClose = false;
        foreach (var attack in attackList)
        {
            if (attack.attackRange < distance || attack.animationSpeed <= 0) continue;
            bool close = attack.attackType == AttackType_Melee.Close;
            if (hasClose && !close) continue;
            if (close && !hasClose) { choices = 0; hasClose = true; }
            if (Random.Range(0, ++choices) == 0) attackData = attack;
        }

        if (choices > 0 || (attackList.Count == 0 && distance <= attackData.attackRange))
        {
            stateMachine.ChangeState(attackState);
            return true;
        }
        if (meleeType != EnemyMelee_Type.Thrower || !axePrefab || !axeStartPoint ||
            distance > aggresionRange || distance < 2.5f || !ObjectPool.instance ||
            Time.time < lastTimeAxeThrown + axeThrowCooldown) return false;

        stateMachine.ChangeState(abilityState);
        return true;
    }

    private float GetAnimationClipDuration(string clipName)
    {
        AnimationClip[] clips = anim.runtimeAnimatorController.animationClips;

        foreach (AnimationClip clip in clips)
        {
            if(clip.name == clipName)
                return clip.length;
        }

        Debug.Log(clipName + "named animation couldn't found..");
        return 0;
    }
    protected override void OnDrawGizmos()
    {
       base.OnDrawGizmos();
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackData.attackRange);
    }
}
