using System.Collections.Generic;
using UnityEngine;

public class CharacterAttackState : CharacterState
{
    private readonly Queue<int> _attackQueue = new();
    private int _attackIndex;
    
    private static readonly (int HitFrame, int EndFrame)[] AttackTimings =
    {
        (3, 7),
        (4, 10),
        (8, 18)
    };
    
    private int _elapsedAttackFrames;
    
    //范围检测
    private Bounds attackBounds = new Bounds(
        new Vector3(0f, 1.22f, -0.39f),
        new Vector3(0.60f, 0.32f, 0.50f)
    );
    private bool _hasHitThisAttack;
    public Bounds AttackBounds => attackBounds;
    
    public CharacterAttackState(BattleCharacter character)
        : base(character) { }
    
    public override void Enter()
    {
        _attackQueue.Clear();
        _attackIndex = 1;
        
        character.Animator.SetFloat("Speed", 0f);
        
        PlayAttack();
    }
    
    public override void Attack()
    {
        int nextIndex = _attackIndex + _attackQueue.Count + 1;
        
        if (nextIndex <= 3)
            _attackQueue.Enqueue(nextIndex);
    }
    
    private void PlayAttack()
    {
        _elapsedAttackFrames = 0;
        
        _hasHitThisAttack = false;
        character.Animator.CrossFadeInFixedTime(
            $"Base Layer.Attack{_attackIndex}",
            0.05f,
            0);
    }
    
    public override void Exit()
    {
        _attackQueue.Clear();

        character.Animator.CrossFadeInFixedTime(
            "Base Layer.Idle",
            0.05f,
            0);
    }
    
    private void DoHitCheck()
    {
        Transform root = character.transform;
        Vector3 center = root.TransformPoint(attackBounds.center);
        
        Collider[] hits = Physics.OverlapBox(
            center,
            attackBounds.extents,
            root.rotation,
            1 << LayerMask.NameToLayer("Enemy"),
            QueryTriggerInteraction.Ignore);
        
        var battle = BattleMgr.Instance;
        var opponent = character.gameObject == battle.LocalCharacter
            ? battle.OpponentCharacter
            : battle.LocalCharacter;
        
        foreach (var hit in hits)
        {
            var health = hit.GetComponentInParent<BattleHealth>();

            if (health == null || health.gameObject != opponent)
                continue;

            health.TakeDamage(character.AttackPower);
            Debug.Log($"{health.name} 剩余血量 {health.CurrentHp}/{health.MaxHp}");
            break;
        }
    } 
    
    public override void TickBattleFrame(uint frameNumber)
    {
        _elapsedAttackFrames++;
        var timing = AttackTimings[_attackIndex - 1];
        
        if (_elapsedAttackFrames == timing.HitFrame)
        {
            Physics.SyncTransforms();
            Debug.Log($"战斗第 {frameNumber} 帧检测第 {_attackIndex} 拳");
            DoHitCheck();
        }
        
        if (_elapsedAttackFrames < timing.EndFrame)
            return;
        
        if (_attackQueue.Count > 0)
        {
            _attackIndex = _attackQueue.Dequeue();
            PlayAttack();
        }
        else
        {
            character.ChangeState(new CharacterMoveState(character));
        }
    }
}
