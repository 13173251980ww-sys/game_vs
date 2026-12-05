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
        while (!HasAllPlayerInput(targetFrame))
        {
            //网络层持续接收输入
            NetworkReceiveInput();
            return;
        }
        
        //2.获取当前帧输入
        FrameData frameData = _frameBuffer[targetFrame];
        
        //3.执行确定性逻辑
        ExecuteLogic(frameData);
        
        //4.帧计数+1
        _currentFrame = targetFrame;
        
        //5.释放缓存(优化内存)
        _frameBuffer.Remove(targetFrame);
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
        foreach (var input in frameData.Inputs.Values)
        {
            if (_currentGameState.Players.TryGetValue(input.PlayerId,out PlayerState state))
            {
                //逻辑计算
                state.X += input.MoveX *state.Speed* FrameTime;//乘以速度
                state.Z += input.MoveZ *state.Speed* FrameTime;//乘以速度
                
                //闪避，攻击，技能检测
                //闪避位移逻辑
                //扣血逻辑
                
                //回写状态
                _currentGameState.Players[input.PlayerId] = state;
            }
        }
        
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
    
    /// <summary>
    /// 接收网络输入并缓存
    /// </summary>
    /// <param name="input"></param>
    public void ReceiveNetworkInput(PlayerInput input)
    {
        if(!_frameBuffer.ContainsKey(input.FrameIndex))
        {
            _frameBuffer[input.FrameIndex] = new FrameData();
            _frameBuffer[input.FrameIndex].FrameIndex= input.FrameIndex;
        }
        
        _frameBuffer[input.FrameIndex].Inputs[input.PlayerId] = input;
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
    
    #region 网络模拟
    private void NetworkSendInput(PlayerInput input)
    {
        var message = new BattleClientMessage { Input = input };
        NetWorkMgr._kcpAPI.Send(message.ToByteArray());
    }
    public void NetworkReceiveInput() {}
    #endregion
}
