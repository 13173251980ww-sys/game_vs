using UnityEngine;

public class CharacterFireballState : CharacterState
{
    private const string StartState = "Base Layer.Fireball_Start";
    private const string ChargeState = "Base Layer.Fireball_ChargeLoop";
    private const string ReleaseState = "Base Layer.Fireball_Release";
    
    private bool _releaseRequested;
    private bool _hasLaunched;
    
    //蓄力时间
    private float _chargeStartTime;
    private const float MaxChargeTime = 2f;
    
    private int _damage;
    
    public CharacterFireballState(BattleCharacter character) : base(character) { }
    
    public override void Enter()
    {
        _releaseRequested = false;
        _hasLaunched = false;
        _chargeStartTime = Time.time;
        character.Animator.SetFloat("Speed", 0f);
        character.Animator.CrossFadeInFixedTime(StartState, 0.05f, 0);
        character.SetChargeBallSize(0f);
        character.ShowChargeBall(true);
    }
    
    public override void Tick(float deltaTime)
    {
        if (!_releaseRequested)
        {
            float chargeRatio = Mathf.Clamp01((Time.time - _chargeStartTime) / MaxChargeTime);
            character.SetChargeBallSize(chargeRatio);
        }
        
        var animator = character.Animator;

        if (animator.IsInTransition(0))
            return;
        
        var state = animator.GetCurrentAnimatorStateInfo(0);
        
        if (state.IsName(StartState) && state.normalizedTime >= 1f)
        {
            string next = _releaseRequested ? ReleaseState : ChargeState;
            animator.CrossFadeInFixedTime(next, 0.05f, 0);
        }
        else if (state.IsName(ChargeState) && _releaseRequested)
        {
            animator.CrossFadeInFixedTime(ReleaseState, 0.05f, 0);
        }
        else if (state.IsName(ReleaseState))
        {
            if (!_hasLaunched && state.normalizedTime >= 5f / 22f)
            {
                _hasLaunched = true;
                character.LaunchFireball(_damage);
            }
            if (state.normalizedTime >= 1f)
            {
                animator.CrossFadeInFixedTime("Base Layer.Idle", 0.05f, 0);
                character.ChangeState(new CharacterMoveState(character));
            }
        }
    }
    
    public override void ReleaseFireball()
    {
        if (_releaseRequested)
            return;
        
        _releaseRequested = true;
        
        float chargeDuration = Time.time - _chargeStartTime;
        float chargeRatio = Mathf.Clamp01(chargeDuration / MaxChargeTime);
        
        character.SetChargeBallSize(chargeRatio);
        float multiplier = Mathf.Lerp(1f, 2f, chargeRatio);
        _damage = Mathf.RoundToInt(character.AttackPower * multiplier);
        Debug.Log($"蓄力 {chargeRatio:P0}，本次火球伤害 {_damage}");
    }
    
    public override void Exit()
    {
        character.ShowChargeBall(false);
    }
}
