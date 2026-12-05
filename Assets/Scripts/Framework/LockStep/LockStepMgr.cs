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
    private const float DodgeDistance = 0.62f;
    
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
        
        //3.执行确定性逻辑
        ExecuteLogic(frameData);
        
        //4.帧计数+1
        _currentFrame = targetFrame;
        
        //5.释放缓存(优化内存)
        _frameBuffer.Remove(targetFrame);
    }
    
    public void StopBattle()
    {
        _battleId = Guid.Empty;
        _frameBuffer.Clear();
        _localInputCache.Clear();
        
        MonoMgr.Instance.RemoveUpdateEvent(Update);
        MonoMgr.Instance.RemoveFixedUpdateEvent(FixedUpdate);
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
    /// 执行游戏逻辑(纯确定性，禁止使用Unity API)
    /// </summary>
    /// <param name="data"></param>
    private void ExecuteLogic(FrameData frame)
    {
        const float distancePerFrame = 0.1f;

        foreach (var entry in frame.Inputs)
        {
            PlayerInput input = entry.Value;
            PlayerState state = _currentGameState.Players[entry.Key];

            if (input.DodgePressed && state.DodgeFramesLeft == 0)
            {
                state.DodgeDirection = GetDodgeDirection(state, input);
                state.DodgeFramesLeft = DodgeFrameCount;
            }

            if (state.DodgeFramesLeft > 0)
            {
                AdvanceDodge(state);
                continue;
            }

            state.X += input.MoveX / 127f * distancePerFrame;
            state.Z += input.MoveZ / 127f * distancePerFrame;
        }
    }
    
    private static void AdvanceDodge(PlayerState state)
    {
        float forwardX = state.ForwardX;
        float forwardZ = state.ForwardZ;
        
        var (directionX, directionZ) = state.DodgeDirection switch
        {
            DodgeDirection.Forward  => (forwardX, forwardZ),
            DodgeDirection.Backward => (-forwardX, -forwardZ),
            DodgeDirection.Left     => (-forwardZ, forwardX),
            DodgeDirection.Right    => (forwardZ, -forwardX),
            _                       => (0f, 0f)
        };
        
        float step = DodgeDistance / DodgeFrameCount;
        state.X += directionX * step;
        state.Z += directionZ * step;
        state.DodgeFramesLeft--;
        
        if (state.DodgeFramesLeft == 0)
            state.DodgeDirection = DodgeDirection.Unspecified;
    }
    
    private static DodgeDirection GetDodgeDirection(
        PlayerState state, PlayerInput input)
    {
        float moveX = input.MoveX / 127f;
        float moveZ = input.MoveZ / 127f;
        
        float localForward = moveX * state.ForwardX + moveZ * state.ForwardZ;
        float localRight = moveX * state.ForwardZ - moveZ * state.ForwardX;
        
        if (localRight * localRight + localForward * localForward < 0.01f)
            return DodgeDirection.Backward;
        
        if (Math.Abs(localRight) > Math.Abs(localForward))
            return localRight > 0f ? DodgeDirection.Right : DodgeDirection.Left;
        
        return localForward > 0f ? DodgeDirection.Forward : DodgeDirection.Backward;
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
    /// <summary>
    /// 逻辑与表现层分离
    /// </summary>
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
    
    private void ApplyPlayerPosition(int playerId, GameObject role)
    {
        if (role == null ||
            !_currentGameState.Players.TryGetValue(playerId, out var state))
        {
            return;
        }
        
        Vector3 target = new Vector3(state.X, state.Y, state.Z);
        
        role.transform.position = Vector3.Lerp(role.transform.position, target, 35f * Time.deltaTime);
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
