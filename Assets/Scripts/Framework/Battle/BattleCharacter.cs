using UnityEngine;

public class BattleCharacter: MonoBehaviour
{
    [SerializeField] private float maxMoveSpeed = 4f;
    private CharacterState _currentState;
    private GameObject _chargeBall;
    private Vector3 _chargeBallBaseScale;
    public float MaxMoveSpeed => maxMoveSpeed;
    public Vector2 MoveInput { get; set; }
    public Animator Animator { get; private set; }
    public CharacterController Controller { get; private set; }
    public int AttackPower { get; private set; }
    
    private void Awake()
    {
        Animator = GetComponentInChildren<Animator>();
        Controller = GetComponent<CharacterController>();
        
        foreach (var node in GetComponentsInChildren<Transform>(true))
        {
            if (node.name == "FirePoint")
            {
                _chargeBall = node.Find("Sphere")?.gameObject;

                if (_chargeBall != null)
                    _chargeBallBaseScale = _chargeBall.transform.localScale;
                break;
            }
        }
    }
    
    private void Start()
    {
        ChangeState(new CharacterMoveState(this));
    }
    
    private void Update()
    {
        if (BattleMgr.Instance.CurrentState is not BattleRunningState)
            return;
        
        _currentState?.Tick(Time.deltaTime);
    }
    
    public bool TryMoveOnBattleFrame()
    {
        return _currentState?.TryMoveOnBattleFrame() ?? false;
    }

    public void Dodge()
    {
        _currentState?.Dodge();
    }
    
    public void Attack()
    {
        _currentState?.Attack();
    }
    
    public void PressFireball()
    {
        _currentState?.PressFireball();
    }

    public void ReleaseFireball()
    {
        _currentState?.ReleaseFireball();
    }
    
    public void ChangeState(CharacterState nextState)
    {
        if (_currentState == nextState)
            return;

        _currentState?.Exit();
        _currentState = nextState;
        _currentState?.Enter();
    }
    
    public void ShowChargeBall(bool visible)
    {
        if (_chargeBall != null)
            _chargeBall.SetActive(visible);
    }
    
    public void LaunchFireball(int damage)
    {
        if (_chargeBall == null)
            return;

        Transform source = _chargeBall.transform;
        GameObject projectile = Instantiate(_chargeBall, source.position, source.rotation);
        projectile.transform.localScale = source.lossyScale;

        ShowChargeBall(false);

        Vector3 direction = -Controller.transform.forward;
        var fireball = projectile.AddComponent<FireballProjectile>();
        fireball.Launch(direction, Controller, damage);

        if (BattleMgr.Instance.CurrentState is BattleRunningState running)
            running.RegisterFireball(fireball);
    }
    
    public void SetChargeBallSize(float chargeRatio)
    {
        if (_chargeBall == null)
            return;

        float multiplier = Mathf.Lerp(1f, 2f, chargeRatio);
        _chargeBall.transform.localScale = _chargeBallBaseScale * multiplier;
    }
    
    public void InitializeAttackPower(int attackPower)
    {
        AttackPower = Mathf.Max(1, attackPower);
    }
    
    public void TickBattleFrame(uint frameNumber)
    {
        _currentState?.TickBattleFrame(frameNumber);
    }
}
