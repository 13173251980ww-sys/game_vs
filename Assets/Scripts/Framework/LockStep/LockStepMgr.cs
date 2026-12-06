using System;
using System.Collections.Generic;
using GameVs.Battle.Protocol;
using Google.Protobuf;
using UnityEngine;

public class LockStepMgr : BaseMgr<LockStepMgr>
{
    private LockStepMgr() { }
    #region 配置
    //配置
    public int FrameRate = 20;
    public float FrameTime => 1f / FrameRate;
    
    private float _inputElapsed;
    private uint _nextInputFrame;
    
    private const uint DodgeFrameCount = 10;
    private const int DodgeDistanceUnits = 6_200;
    private const int MoveInputLimit = 127;
    private BattleCollision _collision;
    
    //核心状态
    private uint _currentFrame = 0;
    private float _frameTimer = 0;
    private Guid _battleId;
    private Dictionary<int, PlayerInput> _localInputCache = new Dictionary<int, PlayerInput>();
    private Dictionary<uint, FrameData> _frameBuffer = new Dictionary<uint, FrameData>();
    private GameState _currentGameState;
    
    //玩家配置
    public int localPlayerId;
    public int totalPlayer = 2;
    #endregion
    
    #region 逻辑层
    public void StartBattle(Guid battleId)
    {
        var battle = BattleMgr.Instance;
        var host = battle.IsRoomHost ? battle.LocalCharacter : battle.OpponentCharacter;
        var guest = battle.IsRoomHost ? battle.OpponentCharacter : battle.LocalCharacter;
        _collision = new BattleCollision(host.GetComponent<CharacterController>(), guest.GetComponent<CharacterController>());
        _battleId = battleId;
        _currentFrame = 0;
        _frameTimer = 0;
        _inputElapsed = 0f;
        _nextInputFrame = 1;
        _localInputCache.Clear();
        _frameBuffer.Clear();
        
        _currentGameState = new GameState();
        _currentGameState.FrameIndex = 0;
        _currentGameState.BattleId = battleId.ToString("D");
        
        MonoMgr.Instance.AddUpdateEvent(Update);
        MonoMgr.Instance.AddFixedUpdateEvent(FixedUpdate);
    }
    
    private void Update()
    {
        //表现层更新
        UpdatePresentation();
    }
    
    private void FixedUpdate()
    {
        //按照固定步长执行逻辑
        LogicFixedUpdate();
    }
    
    public void TickInput(float deltaTime, Func<PlayerInput> collectInput)
    {
        if (_battleId == Guid.Empty)
            return;
        
        _inputElapsed += deltaTime;
        
        while (_inputElapsed >= FrameTime)
        {
            uint pendingFrames = (_nextInputFrame - 1) - _currentFrame;
            if (pendingFrames >= 2)
            {
                _inputElapsed = FrameTime;
                return;
            }
            
            _inputElapsed -= FrameTime;
            SendLocalInput(collectInput());
        }
    }
    
    private void LogicFixedUpdate()
    {
        if (_currentFrame == 0)
        {
            if (HasAllPlayerInput(1))
                TickLogicFrame();
            
            return;
        }
        
        _frameTimer += Time.fixedDeltaTime;
        while (_frameTimer >= FrameTime)
        {
            _frameTimer -= FrameTime;
            TickLogicFrame();
        }
    }
    
    /// <summary>
    /// 执行一帧逻辑(企业核心)
    /// 1.等待所有玩家输入 2.执行逻辑 3.更新状态
    /// </summary>
    private void TickLogicFrame()
    {
        uint targetFrame = _currentFrame + 1;
        
        //1.等待所有玩家输入到齐
        if (!HasAllPlayerInput(targetFrame))
            return;
        
        //2.获取当前帧输入
        FrameData frameData = _frameBuffer[targetFrame];
        
        int previousHostAttack = _currentGameState.Players[1].AttackIndex;
        int previousGuestAttack = _currentGameState.Players[2].AttackIndex;
        
        var battle = BattleMgr.Instance;
        var host = battle.IsRoomHost ? battle.LocalCharacter : battle.OpponentCharacter;
        var guest = battle.IsRoomHost ? battle.OpponentCharacter : battle.LocalCharacter;
        
        //3.执行本帧移动和碰撞
        ExecuteLogic(frameData);
        SyncBattlePositions(host, guest);
        
        var hostState = _currentGameState.Players[1];
        var guestState = _currentGameState.Players[2];
        DoHitCheck(hostState, guestState, host, guest);
        DoHitCheck(guestState, hostState, guest, host); 
        
        //4.帧计数+1
        _currentFrame = targetFrame;
        
        PresentActionAnimations(previousHostAttack, previousGuestAttack);
        
        //5.释放缓存(优化内存)
        _frameBuffer.Remove(targetFrame);
    }
    
    public void StopBattle()
    {
        _battleId = Guid.Empty;
        _collision = null;
        _frameBuffer.Clear();
        _localInputCache.Clear();
        
        MonoMgr.Instance.RemoveUpdateEvent(Update);
        MonoMgr.Instance.RemoveFixedUpdateEvent(FixedUpdate);
    }
    
    //闪避
    private static DodgeDirection GetDodgeDirection(
        PlayerState state, int moveX, int moveZ)
    {
        long localForward = (long)moveX * state.ForwardXUnits + (long)moveZ * state.ForwardZUnits;
        long localRight = (long)moveX * state.ForwardZUnits - (long)moveZ * state.ForwardXUnits;

        // 摇杆幅度小于 0.1 时后闪。投影保留摇杆和定点朝向的比例。
        const long deadZone = (long)MoveInputLimit * FixedPoint.UnitsPerMeter / 10;
        if (localRight * localRight + localForward * localForward < deadZone * deadZone)
            return DodgeDirection.Backward;
        
        if (Math.Abs(localRight) > Math.Abs(localForward))
            return localRight > 0 ? DodgeDirection.Right : DodgeDirection.Left;
        
        return localForward > 0 ? DodgeDirection.Forward : DodgeDirection.Backward;
    }
    
    private static void AdvanceDodge(PlayerState state)
    {
        int forwardX = state.ForwardXUnits;
        int forwardZ = state.ForwardZUnits;
        
        var (directionX, directionZ) = state.DodgeDirection switch
        {
            DodgeDirection.Forward  => (forwardX, forwardZ),
            DodgeDirection.Backward => (-forwardX, -forwardZ),
            DodgeDirection.Left     => (-forwardZ, forwardX),
            DodgeDirection.Right    => (forwardZ, -forwardX),
            _                       => (0, 0)
        };
        
        const long step = (long)DodgeDistanceUnits / DodgeFrameCount;
        state.PositionXUnits += (int)(directionX * step / FixedPoint.UnitsPerMeter);
        state.PositionZUnits += (int)(directionZ * step / FixedPoint.UnitsPerMeter);
        state.DodgeFramesLeft--;
        
        if (state.DodgeFramesLeft == 0)
            state.DodgeDirection = DodgeDirection.Unspecified;
    }
    
    //攻击
    private static readonly (int HitFrame, int EndFrame)[] AttackTimings =
    {
        (3, 7),
        (4, 10),
        (8, 18)
    };
    private static void UpdateAttack(PlayerState state, PlayerInput input)
    {
        if (state.AttackIndex > 0)
        {
            state.ElapsedAttackFrames++;
            int endFrame = AttackTimings[state.AttackIndex - 1].EndFrame;

            if (state.ElapsedAttackFrames >= endFrame)
            {
                state.ElapsedAttackFrames = 0;

                if (state.AttackQueue.Count > 0)
                {
                    state.AttackIndex = state.AttackQueue[0];
                    state.AttackQueue.RemoveAt(0);
                }
                else
                {
                    state.AttackIndex = 0;
                }
            }
        }
        
        if (!input.AttackPressed)
            return;

        if (state.AttackIndex == 0)
        {
            state.AttackIndex = 1;
            state.ElapsedAttackFrames = 0;
            return;
        }
        
        int nextIndex = state.AttackIndex + state.AttackQueue.Count + 1;
        if (nextIndex <= AttackTimings.Length)
            state.AttackQueue.Add(nextIndex);
    }
    
    private void DoHitCheck(PlayerState attackerState, PlayerState targetState, GameObject attacker, GameObject opponent)
    {
        if (attackerState.AttackIndex == 0)
            return;

        int hitFrame = AttackTimings[attackerState.AttackIndex - 1].HitFrame;
        if (attackerState.ElapsedAttackFrames != hitFrame)
            return;

        if (!_collision.IsInAttackRange(attackerState, targetState))
            return;

        int damage = attacker.GetComponent<BattleCharacter>().AttackPower;
        targetState.Hp = Mathf.Max(0, targetState.Hp - damage);
        opponent.GetComponent<BattleHealth>().SyncHpFromState();
    }
    #endregion
    
    #region 核心工具方法
    /// <summary>
    /// 检查当前帧是否集齐所有玩家输入
    /// </summary>
    /// <param name="frameIndex"></param>
    /// <returns></returns>
    private bool HasAllPlayerInput(uint frameIndex)
    {
        if(!_frameBuffer.ContainsKey(frameIndex)) return false;
        return _frameBuffer[frameIndex].Inputs.Count >= totalPlayer;
    }
    
    /// <summary>
    /// 推进战斗状态并处理场景和角色碰撞。
    /// </summary>
    private void ExecuteLogic(FrameData frame)
    {
        const int distancePerFrameUnits = 1_000;
        var host = _currentGameState.Players[1];
        var guest = _currentGameState.Players[2];
        Vector2Int hostStart = new Vector2Int(host.PositionXUnits, host.PositionZUnits);
        Vector2Int guestStart = new Vector2Int(guest.PositionXUnits, guest.PositionZUnits);

        foreach (var entry in frame.Inputs)
        {
            PlayerInput input = entry.Value;
            PlayerState state = _currentGameState.Players[entry.Key];
            int moveX = Math.Clamp(input.MoveX, -MoveInputLimit, MoveInputLimit);
            int moveZ = Math.Clamp(input.MoveZ, -MoveInputLimit, MoveInputLimit);

            if (input.DodgePressed && state.DodgeFramesLeft == 0 && state.AttackIndex == 0)
            {
                state.DodgeDirection = GetDodgeDirection(state, moveX, moveZ);
                state.DodgeFramesLeft = DodgeFrameCount;
            }

            if (state.DodgeFramesLeft > 0)
            {
                state.MoveX = 0;
                state.MoveZ = 0;
                AdvanceDodge(state);
                continue;
            }
            
            UpdateAttack(state, input);

            state.MoveX = moveX;
            state.MoveZ = moveZ;

            state.PositionXUnits += moveX * distancePerFrameUnits / MoveInputLimit;
            state.PositionZUnits += moveZ * distancePerFrameUnits / MoveInputLimit;
        }

        var (hostPosition, guestPosition) = _collision.ResolveMovement(
            hostStart, new Vector2Int(host.PositionXUnits, host.PositionZUnits),
            guestStart, new Vector2Int(guest.PositionXUnits, guest.PositionZUnits));
        host.PositionXUnits = hostPosition.x;
        host.PositionZUnits = hostPosition.y;
        guest.PositionXUnits = guestPosition.x;
        guest.PositionZUnits = guestPosition.y;
    }
    
    /// <summary>
    /// 本地玩家输入收集
    /// </summary>
    /// <param name="input"></param>
    public void SendLocalInput(PlayerInput input)
    {
        input.PlayerId = localPlayerId;
        input.FrameIndex = _nextInputFrame++;
        
        _localInputCache[input.PlayerId] = input;
        NetworkSendInput(input);
    }
    
    /// <summary>
    /// 添加玩家状态
    /// </summary>
    /// <param name="playerId"></param>
    /// <param name="state"></param>
    public void RegisterPlayer(int playerId, PlayerState state)
    {
        _currentGameState.Players.Add(playerId, state);
    }
    #endregion
    
    #region 表现层(表现与逻辑分离)
    private void UpdatePresentation()
    {
        var battle = BattleMgr.Instance;
        
        var host = battle.IsRoomHost
            ? battle.LocalCharacter
            : battle.OpponentCharacter;
        
        var guest = battle.IsRoomHost
            ? battle.OpponentCharacter
            : battle.LocalCharacter;
        
        ApplyPlayerPosition(1, host);
        ApplyPlayerPosition(2, guest);
    }
    
    //同步位置
    private void SyncBattlePositions(GameObject host, GameObject guest)
    {
        SyncPlayerRoot(1, host);
        SyncPlayerRoot(2, guest);
    }
    
    private void SyncPlayerRoot(int playerId, GameObject role)
    {
        var state = _currentGameState.Players[playerId];
        Transform model = role.GetComponent<BattleCharacter>().Animator.transform;

        Vector3 previousModelPosition = model.position;
        role.transform.position = new Vector3(
            FixedPoint.ToMeters(state.PositionXUnits),
            FixedPoint.ToMeters(state.PositionYUnits),
            FixedPoint.ToMeters(state.PositionZUnits));
        model.position = previousModelPosition;
    }
    
    //位移
    private void ApplyPlayerPosition(int playerId, GameObject role)
    {
        if (role == null ||
            !_currentGameState.Players.TryGetValue(playerId, out var state))
        {
            return;
        }
        
        Transform model = role.GetComponent<BattleCharacter>().Animator.transform;
        model.localPosition = Vector3.Lerp(model.localPosition, Vector3.zero, 35f * Time.deltaTime);
        ApplyMoveAnimation(role, state);
    }
    
    //移动和闪避动画
    private void PresentActionAnimations(int previousHostAttack, int previousGuestAttack)
    {
        var battle = BattleMgr.Instance;
        var host = battle.IsRoomHost ? battle.LocalCharacter : battle.OpponentCharacter;
        var guest = battle.IsRoomHost ? battle.OpponentCharacter : battle.LocalCharacter;

        ApplyDodgeAnimation(1, host);
        ApplyDodgeAnimation(2, guest);

        ApplyAttackAnimation(1, host, previousHostAttack);
        ApplyAttackAnimation(2, guest, previousGuestAttack);
    }
    
    //移动动画
    private void ApplyMoveAnimation(GameObject role, PlayerState state)
    {
        Animator animator = role.GetComponent<BattleCharacter>().Animator;

        Vector3 worldMove = new Vector3(state.MoveX, 0f, state.MoveZ) / 127f;
        Vector2 localMove = new Vector2(
            Vector3.Dot(worldMove, -role.transform.right),
            Vector3.Dot(worldMove, -role.transform.forward));

        animator.SetFloat("HSpeed", localMove.x);
        animator.SetFloat("VSpeed", localMove.y);
        animator.SetFloat("Speed", localMove.magnitude);
    }
    
    //闪避动画
    private void ApplyDodgeAnimation(int playerId, GameObject role)
    {
        if (role == null ||
            !_currentGameState.Players.TryGetValue(playerId, out var state))
            return;
        
        if (state.DodgeFramesLeft != DodgeFrameCount - 1)
            return;
        
        string animationName = state.DodgeDirection switch
        {
            DodgeDirection.Forward  => "Base Layer.DodgeForward",
            DodgeDirection.Backward => "Base Layer.DodgeBackward",
            DodgeDirection.Left     => "Base Layer.DodgeLeft",
            DodgeDirection.Right    => "Base Layer.DodgeRight",
            _                       => null
        };
        
        if (animationName != null)
            role.GetComponent<BattleCharacter>().Animator.CrossFadeInFixedTime(animationName, 0.05f, 0);
    }
    
    //攻击动画
    private void ApplyAttackAnimation(int playerId, GameObject role, int previousAttackIndex)
    {
        if (role == null ||
            !_currentGameState.Players.TryGetValue(playerId, out var state))
            return;
        
        if (state.AttackIndex > 0 && state.ElapsedAttackFrames == 0)
        {
            var animator = role.GetComponent<BattleCharacter>().Animator;
            animator.CrossFadeInFixedTime($"Base Layer.Attack{state.AttackIndex}", 0.05f, 0);
        }
        else if (previousAttackIndex > 0 && state.AttackIndex == 0)
        {
            var animator = role.GetComponent<BattleCharacter>().Animator;
            animator.CrossFadeInFixedTime("Base Layer.Idle", 0.05f, 0);
        }
    }
    #endregion
    
    #region 网络层
    private void NetworkSendInput(PlayerInput input)
    {
        var message = new BattleClientMessage { Input = input };
        NetWorkMgr._kcpAPI.Send(message.ToByteArray());
    }
    
    public void NetworkReceiveInput(FrameData frameData)
    {
        if (frameData == null)
            return;
        
        if (!Guid.TryParse(frameData.BattleId, out var battleId) ||
            battleId != _battleId)
            return;
        
        uint frameIndex = frameData.FrameIndex;
        
        if (frameIndex <= _currentFrame || frameIndex - _currentFrame > 120)
            return;
        
        if (frameData.Inputs.Count != totalPlayer ||
            !frameData.Inputs.ContainsKey(1) ||
            !frameData.Inputs.ContainsKey(2))
        {
            return;
        }
        
        _frameBuffer.TryAdd(frameIndex, frameData);
    }
    #endregion
}
