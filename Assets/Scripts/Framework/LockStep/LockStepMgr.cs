using System;
using System.Collections.Generic;
using GameVs.Battle.Protocol;
using Google.Protobuf;
using UnityEngine;
using UnityEngine.Events;

public class LockStepMgr : BaseMgr<LockStepMgr>
{
    private LockStepMgr() { }
    
    #region 配置
    //配置
    public int FrameRate = 20;
    public float FrameTime => 1f / FrameRate;
    
    private float _inputElapsed;
    private uint _nextInputFrame;

    //核心状态
    private uint _currentFrame = 0;
    private float _frameTimer = 0;
    private Guid _battleId;
    private Dictionary<int, PlayerInput> _localInputCache = new Dictionary<int, PlayerInput>();
    private Dictionary<uint, FrameData> _frameBuffer = new Dictionary<uint, FrameData>();
    private GameState _currentGameState;
    private UnityAction<FrameData> _applyFrame;
    
    //玩家配置
    public int localPlayerId;
    public int totalPlayer = 2;
    #endregion

    #region 逻辑层

    public void StartBattle(Guid battleId,UnityAction<FrameData> applyFrame)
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

        _applyFrame += applyFrame;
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
            _inputElapsed -= FrameTime;
            SendLocalInput(collectInput());
        }
    }
    
    private void LogicFixedUpdate()
    {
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
        _applyFrame = null;
        _frameBuffer.Clear();
        _localInputCache.Clear();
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
    private void ExecuteLogic(FrameData frameData)
    {
        _applyFrame?.Invoke(frameData);
        //更新帧索引
        _currentGameState.FrameIndex = frameData.FrameIndex;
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
    #endregion
    
    #region 表现层(表现与逻辑分离)
    /// <summary>
    /// 逻辑与表现层分离
    /// </summary>
    private void UpdatePresentation()
    {
        //表现层平滑追赶Vector3.Lerp()
        
        foreach (var player in _currentGameState.Players)
        {
            //查找场景中的对象
            GameObject role = GameObject.Find($"Player_{player.Key}");
            if (role != null)
            {
                role.transform.position = new Vector3(
                    player.Value.X,
                    player.Value.Y,
                    player.Value.Z
                );
            }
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
        if (_applyFrame == null || frameData == null)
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
        
        if (!_frameBuffer.TryAdd(frameIndex, frameData))
            return;
        
        while (_applyFrame != null && HasAllPlayerInput(_currentFrame + 1))
        {
            TickLogicFrame();
        }
    }
    #endregion
}
