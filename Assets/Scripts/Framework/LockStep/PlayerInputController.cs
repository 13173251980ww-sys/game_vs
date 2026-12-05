using UnityEngine;
using UnityEngine.InputSystem;
using PlayerInput = GameVs.Battle.Protocol.PlayerInput;

/// <summary>
/// 本地玩家输入采集
/// </summary>
public class PlayerInputController : MonoBehaviour
{
    private BattleCharacter _character;
    private Transform _movementCamera;

    private InputAction _move;
    private InputAction _dodge;
    private InputAction _attack;
    private InputAction _fireball;

    private Vector3 _worldMove;
    private bool _dodgePending;
    private bool _attackPending;
    private bool _fireballPressedPending;
    private bool _fireballReleasedPending;

    public void StartCollecting(BattleCharacter character, Transform movementCamera)
    {
        _character = character;
        _movementCamera = movementCamera;

        _move = InputSystem.actions.FindAction("Player/Move");
        _dodge = InputSystem.actions.FindAction("Player/Dodge");
        _attack = InputSystem.actions.FindAction("Player/Attack");
        _fireball = InputSystem.actions.FindAction("Player/Fireball");

        ClearPendingInput();
        enabled = true;
    }

    private void Update()
    {
        if (_character == null)
            return;

        Vector2 move = _move.ReadValue<Vector2>();
        Vector3 cameraForward = Vector3.ProjectOnPlane(_movementCamera.forward, Vector3.up).normalized;
        Vector3 cameraRight = Vector3.Cross(Vector3.up, cameraForward);
        _worldMove = cameraRight * move.x + cameraForward * move.y;

        Transform root = _character.transform;
        _character.MoveInput = new Vector2(
            Vector3.Dot(_worldMove, -root.right),
            Vector3.Dot(_worldMove, -root.forward));
        
        _dodgePending |= _dodge.WasPressedThisFrame();
        _attackPending |= _attack.WasPressedThisFrame();
        _fireballPressedPending |= _fireball.WasPressedThisFrame();
        _fireballReleasedPending |= _fireball.WasReleasedThisFrame();
        
        LockStepMgr.Instance.TickInput(Time.deltaTime, BuildLocalInput);
    }

    private PlayerInput BuildLocalInput()
    {
        var input = new PlayerInput
        {
            MoveX = Mathf.RoundToInt(_worldMove.x * 127f),
            MoveZ = Mathf.RoundToInt(_worldMove.z * 127f),
            DodgePressed = _dodgePending,
            AttackPressed = _attackPending,
            FireballPressed = _fireballPressedPending,
            FireballReleased = _fireballReleasedPending
        };

        ClearPendingInput();
        return input;
    }

    public void StopCollecting()
    {
        enabled = false;

        if (_character != null)
            _character.MoveInput = Vector2.zero;

        ClearPendingInput();
    }

    private void ClearPendingInput()
    {
        _dodgePending = false;
        _attackPending = false;
        _fireballPressedPending = false;
        _fireballReleasedPending = false;
    }
}
