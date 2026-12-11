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

    /// <summary>
    /// 绑定本地角色和输入动作，开始采集输入。
    /// </summary>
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

    /// <summary>
    /// 读取移动方向及按键变化，并按帧同步节奏提交输入。
    /// </summary>
    private void Update()
    {
        if (_character == null)
            return;

        Vector2 move = _move.ReadValue<Vector2>();
        Vector3 cameraForward = Vector3.ProjectOnPlane(_movementCamera.forward, Vector3.up).normalized;
        Vector3 cameraRight = Vector3.Cross(Vector3.up, cameraForward);
        _worldMove = cameraRight * move.x + cameraForward * move.y;

        _dodgePending |= _dodge.WasPressedThisFrame();
        _attackPending |= _attack.WasPressedThisFrame();
        _fireballPressedPending |= _fireball.WasPressedThisFrame();
        _fireballReleasedPending |= _fireball.WasReleasedThisFrame();
        
        LockStepMgr.Instance.TickInput(Time.deltaTime, BuildLocalInput);
    }

    /// <summary>
    /// 将当前移动和待处理按键封装为玩家输入。
    /// </summary>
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

    /// <summary>
    /// 停止采集输入并清除待处理按键。
    /// </summary>
    public void StopCollecting()
    {
        enabled = false;
        ClearPendingInput();
    }

    /// <summary>
    /// 清除待发送的按键触发标记。
    /// </summary>
    private void ClearPendingInput()
    {
        _dodgePending = false;
        _attackPending = false;
        _fireballPressedPending = false;
        _fireballReleasedPending = false;
    }
}
