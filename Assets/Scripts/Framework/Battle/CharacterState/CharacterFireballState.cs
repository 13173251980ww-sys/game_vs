using UnityEngine;

public class CharacterFireballState : CharacterState
{
    private const string StartState = "Base Layer.Fireball_Start";
    private const string ChargeState = "Base Layer.Fireball_ChargeLoop";
    private const string ReleaseState = "Base Layer.Fireball_Release";
    
    private bool _releaseRequested;
    private bool _hasLaunched;
    
    //蓄力时间
    private const int MaxChargeFrames = 40;
    private int _chargeFrames;
    
    private float ChargeRatio => Mathf.Clamp01(_chargeFrames / (float)MaxChargeFrames);
    
    private int _damage;
    
    private const int StartDurationFrames = 8;
    private const int LaunchFrame = 4;
    private const int ReleaseDurationFrames = 15;
    
    private int _startElapsedFrames;
    private int _releaseElapsedFrames;
    private bool _isReleasing;
    
    public CharacterFireballState(BattleCharacter character) : base(character) { }
    
    public override void Enter()
    {
        _releaseRequested = false;
        _hasLaunched = false;
        _chargeFrames = 0;
        character.Animator.SetFloat("Speed", 0f);
        character.Animator.CrossFadeInFixedTime(StartState, 0.05f, 0);
        character.SetChargeBallSize(0f);
        character.ShowChargeBall(true);
    }
    
    public override void ReleaseFireball()
    {
        if (_releaseRequested)
            return;
        
        _releaseRequested = true;
        
        float chargeRatio = ChargeRatio;
        character.SetChargeBallSize(chargeRatio);
        
        float multiplier = Mathf.Lerp(1f, 2f, chargeRatio);
        _damage = Mathf.RoundToInt(character.AttackPower * multiplier);
        
        if (_startElapsedFrames >= StartDurationFrames)
            BeginRelease();
    }
    
    public override void Exit()
    {
        character.ShowChargeBall(false);
    }
    
    public override void TickBattleFrame(uint frameNumber)
    {
        if (_isReleasing)
        {
            _releaseElapsedFrames++;
            
            if (_releaseElapsedFrames == LaunchFrame)
            {
                character.LaunchFireball(_damage);
                Debug.Log($"战斗第 {frameNumber} 帧发射火球，伤害 {_damage}");
            }
            
            if (_releaseElapsedFrames == ReleaseDurationFrames)
            {
                character.Animator.CrossFadeInFixedTime("Base Layer.Idle", 0.05f, 0);
                character.ChangeState(new CharacterMoveState(character));
            }
            
            return;
        }
        
        if (!_releaseRequested)
        {
            _chargeFrames++;
            character.SetChargeBallSize(ChargeRatio);
        }
        
        if (_startElapsedFrames >= StartDurationFrames)
            return;
        
        _startElapsedFrames++;
        
        if (_startElapsedFrames == StartDurationFrames)
        {
            if (_releaseRequested)
                BeginRelease();
            else
                character.Animator.CrossFadeInFixedTime(ChargeState, 0.05f, 0);
        }
    }
    
    private void BeginRelease()
    {
        _isReleasing = true;
        _releaseElapsedFrames = 0;
        character.Animator.CrossFadeInFixedTime(ReleaseState, 0.05f, 0);
    }
}
