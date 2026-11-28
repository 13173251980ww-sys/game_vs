using UnityEngine;
using UnityEngine.InputSystem;

public class BattlePanel : BasePanel
{
    private InputAction _move;
    private Animator _animator;
    
    [SerializeField] private float maxMoveSpeed = 4f;
    private CharacterController _controller;

    private void Start()
    {
        _move = InputSystem.actions.FindAction("Player/Move");
        MonoMgr.Instance.AddUpdateEvent(MyUpdate);
    }

    private void MyUpdate()
    {
        if (_animator == null)
            return;

        Vector2 move = _move.ReadValue<Vector2>();

        _animator.SetFloat("HSpeed", move.x);
        _animator.SetFloat("VSpeed", move.y);
        _animator.SetFloat("Speed", move.magnitude);
        
        Transform root = _controller.transform;
        Vector3 direction = -root.right * move.x - root.forward * move.y;

        _controller.Move(direction * (maxMoveSpeed * Time.deltaTime));
    }

    public void BindLocalCharacter(GameObject character)
    {
        _animator = character.GetComponentInChildren<Animator>();
        _controller = character.GetComponent<CharacterController>();
    }
}
