using UnityEngine;
using UnityEngine.InputSystem;

public class BattlePanel : BasePanel
{
    private InputAction _move;
    private InputAction _dodge;
    private Animator _animator;
    
    [SerializeField] private float maxMoveSpeed = 4f;
    private CharacterController _controller;
    
    private Vector3 _dodgeDirection;
    private float _dodgeDistanceLeft;
    
    private void Start()
    {
        _move = InputSystem.actions.FindAction("Player/Move");
        _dodge = InputSystem.actions.FindAction("Player/Dodge");
        MonoMgr.Instance.AddUpdateEvent(MyUpdate);
    }
    
    private void MyUpdate()
    {
        if (_animator == null)
            return;
        
        Vector2 move = _move.ReadValue<Vector2>();
        
        if (_dodgeDistanceLeft > 0f)
        {
            float step = Mathf.Min(_dodgeDistanceLeft, 1.24f * Time.deltaTime);
            _controller.Move(_dodgeDirection * step);
            _dodgeDistanceLeft -= step;
            return;
        }
        
        #region 闪避
        if (_dodge.WasPressedThisFrame())
        {
            string state = GetDodgeState(move);
            
            Transform dodgeRoot = _controller.transform;
            Vector3 dodgeDirection = state switch
            {
                "Base Layer.DodgeLeft"    => dodgeRoot.right,
                "Base Layer.DodgeRight"   => -dodgeRoot.right,
                "Base Layer.DodgeForward" => -dodgeRoot.forward,
                _                         => dodgeRoot.forward
            };
            
            _animator.CrossFadeInFixedTime(state, 0.05f, 0);
            _dodgeDirection = dodgeDirection;
            _dodgeDistanceLeft = 0.62f;
            return;
        }
        #endregion

        #region 位移
        _animator.SetFloat("HSpeed", move.x);
        _animator.SetFloat("VSpeed", move.y);
        _animator.SetFloat("Speed", move.magnitude);
        
        Transform root = _controller.transform;
        Vector3 direction = -root.right * move.x - root.forward * move.y;
        
        _controller.Move(direction * (maxMoveSpeed * Time.deltaTime));
        #endregion
    }
    
    public void BindLocalCharacter(GameObject character)
    {
        _animator = character.GetComponentInChildren<Animator>();
        _controller = character.GetComponent<CharacterController>();
    }
    
    private string GetDodgeState(Vector2 move)
    {
        if (move.sqrMagnitude < 0.01f)
            return "Base Layer.DodgeBackward";
        
        if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
            return move.x > 0f ? "Base Layer.DodgeRight" : "Base Layer.DodgeLeft";
        
        return move.y > 0f ? "Base Layer.DodgeForward" : "Base Layer.DodgeBackward";
    }
    
    private void OnDestroy()
    {
        MonoMgr.Instance.RemoveUpdateEvent(MyUpdate);
    }
}
