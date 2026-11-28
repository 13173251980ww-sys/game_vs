using UnityEngine;

public class BattleCharacter: MonoBehaviour
{
    [SerializeField] private float maxMoveSpeed = 4f;
    private CharacterState _currentState;
    
    public float MaxMoveSpeed => maxMoveSpeed;
    public Vector2 MoveInput { get; set; }
    
    public Animator Animator { get; private set; }
    public CharacterController Controller { get; private set; }
    
    private void Awake()
    {
        Animator = GetComponentInChildren<Animator>();
        Controller = GetComponent<CharacterController>();
    }
    
    private void Start()
    {
        ChangeState(new CharacterMoveState(this));
    }
    
    private void Update()
    {
        _currentState?.Tick(Time.deltaTime);
    }
    
    public void Dodge()
    {
        _currentState?.Dodge();
    }
    
    public void Attack()
    {
        _currentState?.Attack();
    }
    
    public void ChangeState(CharacterState nextState)
    {
        if (_currentState == nextState)
            return;

        _currentState?.Exit();
        _currentState = nextState;
        _currentState?.Enter();
    }
}
