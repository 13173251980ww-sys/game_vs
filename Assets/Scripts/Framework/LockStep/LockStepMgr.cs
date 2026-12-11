using System;
using System.Collections.Generic;
using GameVs.Battle.Protocol;
using Google.Protobuf;
using UnityEngine;

/// <summary>
/// 管理战斗帧的输入发送、模拟、预测回滚和表现更新。
/// </summary>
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
    private const uint FireballStartFrames = 8;
    private const uint MaxFireballChargeFrames = 40;
    private const uint FireballLaunchFrame = 4;
    private const uint FireballReleaseFrames = 15;
    private const int FireballSpawnHeightUnits = 12_200;
    private const int FireballSpawnForwardUnits = 5_000;
    private const uint FrameHistoryLimit = 120;
    private BattleCollision _collision;
    private BattleCharacter _hostCharacter;
    private BattleCharacter _guestCharacter;
    
    //核心状态
    private uint _currentFrame = 0;
    private uint _lastConfirmedFrame;
    private float _frameTimer = 0;
    private GameState _currentGameState;
    private Guid _battleId;
    private readonly Dictionary<uint, PlayerInput> _localInputCache = new();//本地实际按下的输入
    private Dictionary<uint, FrameData> _frameBuffer = new ();//服务端确认帧的待执行缓冲区
    private readonly Dictionary<uint, GameState> _stateHistory = new();//保存历史状态，用于回滚
    private readonly Dictionary<uint, FrameData> _confirmedInputHistory = new();//服务端已确认的双方输入
    private readonly Dictionary<uint, FrameData> _executedInputHistory = new();//本地实际用来执行的双方输入，包含预测输入。用于与服务端收到的实际帧对比以决定要不要回滚
    private uint? _rollbackFromFrame; //最早需要回滚的帧，null 表示当前没有待回滚的帧
    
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
        _hostCharacter = host.GetComponent<BattleCharacter>();
        _guestCharacter = guest.GetComponent<BattleCharacter>();
        _collision = new BattleCollision(host.GetComponent<CharacterController>(), guest.GetComponent<CharacterController>());
        _battleId = battleId;
        _currentFrame = 0;
        _lastConfirmedFrame = 0;
        _frameTimer = 0;
        _inputElapsed = 0f;
        _nextInputFrame = 1;
        _localInputCache.Clear();
        _frameBuffer.Clear();
        
        _currentGameState = new GameState();
        _currentGameState.FrameIndex = 0;
        _currentGameState.BattleId = battleId.ToString("D");
        
        _executedInputHistory.Clear();

        _stateHistory.Clear();
        _confirmedInputHistory.Clear();
        _rollbackFromFrame = null;

        MonoMgr.Instance.AddUpdateEvent(Update);
        MonoMgr.Instance.AddFixedUpdateEvent(FixedUpdate);
    }
    
    private void Update()
    {
        if (_battleId == Guid.Empty)
            return;

        //表现层更新
        UpdatePresentation();
    }
    
    private void FixedUpdate()
    {
        //按照固定步长执行逻辑
        LogicFixedUpdate();
    }
    
    /// <summary>
    /// 按发送间隔采集输入，并限制发送进度领先执行进度。
    /// </summary>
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
    
    /// <summary>
    /// 处理预测帧确认，并按固定间隔推进逻辑帧。
    /// </summary>
    private void LogicFixedUpdate()
    {
        ConfirmPredictedFrame();
        
        if (_currentFrame == 0)
        {
            if (_frameBuffer.ContainsKey(1))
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
    /// 优先执行确认帧。确认帧尚未到达时，最多预测一帧。
    /// </summary>
    private void TickLogicFrame()
    {
        if (_currentFrame != _lastConfirmedFrame ||
            _currentGameState.Players[1].Hp <= 0 ||
            _currentGameState.Players[2].Hp <= 0)
        {
            return;
        }
        
        // 选择下一逻辑帧，优先使用服务端确认输入。
        uint targetFrame = _currentFrame + 1;
        bool confirmed = _frameBuffer.TryGetValue(targetFrame, out var frameData);
        if (!confirmed && !TryBuildPredictedFrame(targetFrame, out frameData))
            return;
        
        // 保留执行前的动作状态，用于驱动表现层变化。
        GameState previousState = _stateHistory[_currentFrame];
        SimulateFrame(frameData);
        SyncBattlePositions(_hostCharacter.gameObject, _guestCharacter.gameObject);
        PresentActionAnimations(
            previousState.Players[1].AttackIndex, previousState.Players[2].AttackIndex,
            previousState.Players[1].FireballPhase, previousState.Players[2].FireballPhase);
        
        _frameBuffer.Remove(targetFrame);
        if (confirmed)
            CommitConfirmedFrame();
    }
    
    /// <summary>
    /// 根据输入执行一帧战斗逻辑并保存输入和状态快照。
    /// </summary>
    private void SimulateFrame(FrameData frameData)
    {
        _fireballHits.Clear();
        
        int hostAttackPower = _hostCharacter.AttackPower;
        int guestAttackPower = _guestCharacter.AttackPower;
        ExecuteLogic(frameData, hostAttackPower, guestAttackPower);
        
        var host = _currentGameState.Players[1];
        var guest = _currentGameState.Players[2];
        DoHitCheck(host, guest, hostAttackPower);
        DoHitCheck(guest, host, guestAttackPower);
        
        _currentFrame = frameData.FrameIndex;
        _currentGameState.FrameIndex = _currentFrame;
        _executedInputHistory[_currentFrame] = frameData.Clone();
        _stateHistory[_currentFrame] = _currentGameState.Clone();
    }
    
    /// <summary>
    /// 确认预测帧，输入不一致时恢复快照并重新模拟。
    /// </summary>
    private void ConfirmPredictedFrame()
    {
        if (_currentFrame == _lastConfirmedFrame ||
            !_confirmedInputHistory.TryGetValue(_currentFrame, out var confirmedFrame))
        {
            return;
        }

        if (_rollbackFromFrame is uint rollbackFrame)
        {
            // 最多只有一帧待确认，从上一帧的快照重新执行这一帧
            GameState predictedState = _currentGameState;
            // 恢复预测帧之前的快照，再用确认输入重新模拟。
            _currentGameState = _stateHistory[rollbackFrame - 1].Clone();
            SimulateFrame(confirmedFrame);
            _rollbackFromFrame = null;

            SyncBattlePositions(_hostCharacter.gameObject, _guestCharacter.gameObject);
            CorrectActionAnimation(_hostCharacter.Animator, predictedState.Players[1], _currentGameState.Players[1]);
            CorrectActionAnimation(_guestCharacter.Animator, predictedState.Players[2], _currentGameState.Players[2]);
        }

        CommitConfirmedFrame();
    }

    /// <summary>
    /// 提交确认帧，并处理确认后的战斗反馈。
    /// </summary>
    private void CommitConfirmedFrame()
    {
        GameState previousState = _stateHistory[_lastConfirmedFrame];
        var host = _currentGameState.Players[1];
        var guest = _currentGameState.Players[2];
        _lastConfirmedFrame = _currentFrame;
        
        _hostCharacter.BindState(host);
        _guestCharacter.BindState(guest);
        PresentFireballHits(_hostCharacter, _guestCharacter);
        if (host.Hp < previousState.Players[1].Hp)
            PlayHitReaction(_hostCharacter.Animator);
        if (guest.Hp < previousState.Players[2].Hp)
            PlayHitReaction(_guestCharacter.Animator);
        
        _localInputCache.Remove(_lastConfirmedFrame);
        if (_lastConfirmedFrame >= FrameHistoryLimit)
        {
            uint expiredFrame = _lastConfirmedFrame - FrameHistoryLimit;
            _confirmedInputHistory.Remove(expiredFrame);
            _executedInputHistory.Remove(expiredFrame);
            _stateHistory.Remove(expiredFrame);
        }
    }
    
    /// <summary>
    /// 停止帧同步更新并清理当前对局数据。
    /// </summary>
    public void StopBattle()
    {
        _battleId = Guid.Empty;
        _collision = null;
        _hostCharacter = null;
        _guestCharacter = null;
        _lastConfirmedFrame = 0;
        _frameBuffer.Clear();
        _localInputCache.Clear();
        _executedInputHistory.Clear();

        _stateHistory.Clear();
        _confirmedInputHistory.Clear();
        _rollbackFromFrame = null;
        
        MonoMgr.Instance.RemoveUpdateEvent(Update);
        MonoMgr.Instance.RemoveFixedUpdateEvent(FixedUpdate);
        ClearFireballVisuals();
    }
    #region 闪避
    /// <summary>
    /// 根据输入和角色朝向计算闪避方向。
    /// </summary>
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
    
    /// <summary>
    /// 按逻辑帧推进闪避位移和剩余帧数。
    /// </summary>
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
    #endregion

    #region 攻击
    private static readonly (int HitFrame, int EndFrame)[] AttackTimings =
    {
        (3, 7),
        (4, 10),
        (8, 18)
    };
    /// <summary>
    /// 推进攻击段数、计时和输入队列。
    /// </summary>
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
    
    /// <summary>
    /// 在攻击命中帧检测范围并更新目标血量。
    /// </summary>
    private void DoHitCheck(PlayerState attackerState, PlayerState targetState, int attackPower)
    {
        if (attackerState.AttackIndex == 0)
            return;

        int hitFrame = AttackTimings[attackerState.AttackIndex - 1].HitFrame;
        if (attackerState.ElapsedAttackFrames != hitFrame)
            return;

        if (!_collision.IsInAttackRange(attackerState, targetState))
            return;

        targetState.Hp = Math.Max(0, targetState.Hp - attackPower);
    }
    #endregion

    #region 技能
    /// <summary>
    /// 推进火球蓄力、释放阶段及对应计时。
    /// </summary>
    private static void UpdateFireball(PlayerState state, PlayerInput input, int attackPower)
    {
        switch (state.FireballPhase)
        {
            case FireballPhase.Release:
                state.FireballPhaseFrames++;
                if (state.FireballPhaseFrames < FireballReleaseFrames)
                    return;

                SetFireballPhase(state, FireballPhase.Idle);
                state.FireballChargeFrames = 0;
                state.FireballReleaseRequested = false;
                state.FireballDamage = 0;
                break;

            case FireballPhase.Start:
            case FireballPhase.Charge:
                state.FireballPhaseFrames++;
                if (!state.FireballReleaseRequested && state.FireballChargeFrames < MaxFireballChargeFrames)
                    state.FireballChargeFrames++;

                if (state.FireballPhase == FireballPhase.Start && state.FireballPhaseFrames == FireballStartFrames)
                {
                    SetFireballPhase(state, state.FireballReleaseRequested
                        ? FireballPhase.Release
                        : FireballPhase.Charge);
                }
                break;
        }

        if (state.FireballPhase == FireballPhase.Idle)
        {
            if (!input.FireballPressed || input.AttackPressed || state.AttackIndex != 0)
                return;

            SetFireballPhase(state, FireballPhase.Start);
        }

        if (!input.FireballReleased || state.FireballReleaseRequested)
            return;

        state.FireballReleaseRequested = true;
        state.FireballDamage = CalculateFireballDamage(attackPower, state.FireballChargeFrames);
        if (state.FireballPhase == FireballPhase.Charge)
            SetFireballPhase(state, FireballPhase.Release);
    }

    /// <summary>
    /// 切换火球阶段并重置阶段计时。
    /// </summary>
    private static void SetFireballPhase(PlayerState state, FireballPhase phase)
    {
        state.FireballPhase = phase;
        state.FireballPhaseFrames = 0;
    }

    /// <summary>
    /// 根据攻击力和蓄力帧数计算火球伤害。
    /// </summary>
    private static int CalculateFireballDamage(int attackPower, uint chargeFrames)
    {
        long numerator = attackPower * (MaxFireballChargeFrames + (long)chargeFrames);
        long damage = Math.DivRem(numerator, MaxFireballChargeFrames, out long remainder);
        long doubledRemainder = remainder * 2;

        if (doubledRemainder > MaxFireballChargeFrames ||
            (doubledRemainder == MaxFireballChargeFrames && damage % 2 != 0))
        {
            damage++;
        }

        return (int)Math.Min(damage, int.MaxValue);
    }
    
    /// <summary>
    /// 在发射帧创建火球逻辑状态。
    /// </summary>
    private void TrySpawnFireball(int playerId, PlayerState state, uint frameIndex)
    {
        if (state.FireballPhase != FireballPhase.Release || state.FireballPhaseFrames != FireballLaunchFrame)
            return;
        
        int offsetX = (int)((long)state.ForwardXUnits * FireballSpawnForwardUnits / FixedPoint.UnitsPerMeter);
        int offsetZ = (int)((long)state.ForwardZUnits * FireballSpawnForwardUnits / FixedPoint.UnitsPerMeter);

        _currentGameState.Fireballs.Add(new FireballState
        {
            OwnerPlayerId = playerId,
            LaunchFrame = frameIndex,
            PositionXUnits = state.PositionXUnits + offsetX,
            PositionYUnits = state.PositionYUnits + FireballSpawnHeightUnits,
            PositionZUnits = state.PositionZUnits + offsetZ,
            ForwardXUnits = state.ForwardXUnits,
            ForwardZUnits = state.ForwardZUnits,
            Damage = state.FireballDamage,
            ChargeFrames = state.FireballChargeFrames
        });
    }

    /// <summary>
    /// 推进火球并处理命中和生命周期。
    /// </summary>
    private void AdvanceFireballs(uint frameIndex, PlayerState host, PlayerState guest)
    {
        const int distancePerFrameUnits = 3_000;
        const uint lifetimeFrames = 40;
        const int baseRadiusUnits = 500;
        var fireballs = _currentGameState.Fireballs;
        
        for (int i = fireballs.Count - 1; i >= 0; i--)
        {
            var fireball = fireballs[i];
            int stepX = (int)(
                (long)fireball.ForwardXUnits * distancePerFrameUnits / FixedPoint.UnitsPerMeter);
            int stepZ = (int)(
                (long)fireball.ForwardZUnits * distancePerFrameUnits / FixedPoint.UnitsPerMeter);

            var target = fireball.OwnerPlayerId == 1 ? guest : host;
            int radiusUnits = baseRadiusUnits + (int)(
                (long)baseRadiusUnits * fireball.ChargeFrames / MaxFireballChargeFrames);
            if (_collision.IsFireballHit(fireball, new Vector2Int(stepX, stepZ), target, radiusUnits))
            {
                target.Hp = Math.Max(0, target.Hp - fireball.Damage);
                _fireballHits.Add((fireball, new Vector2Int(target.PositionXUnits, target.PositionZUnits)));
                fireballs.RemoveAt(i);
                continue;
            }

            fireball.PositionXUnits += stepX;
            fireball.PositionZUnits += stepZ;
            
            if (frameIndex - fireball.LaunchFrame >= lifetimeFrames)
                fireballs.RemoveAt(i);
        }
    }
    #endregion

    #endregion
    
    #region 核心工具方法
    /// <summary>
    /// 推进战斗状态并处理场景和角色碰撞。
    /// </summary>
    private void ExecuteLogic(FrameData frame, int hostAttackPower, int guestAttackPower)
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
            
            bool wasCasting = state.FireballPhase != FireballPhase.Idle;
            if (input.DodgePressed && state.DodgeFramesLeft == 0 && state.AttackIndex == 0 && !wasCasting)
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
            
            if (!wasCasting)
                UpdateAttack(state, input);
            
            int attackPower = entry.Key == 1 ? hostAttackPower : guestAttackPower;
            UpdateFireball(state, input, attackPower);
            
            if (wasCasting && state.FireballPhase == FireballPhase.Idle && input.AttackPressed)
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

        AdvanceFireballs(frame.FrameIndex, host, guest);
        TrySpawnFireball(1, host, frame.FrameIndex);
        TrySpawnFireball(2, guest, frame.FrameIndex);
    }
    
    /// <summary>
    /// 本地玩家输入收集
    /// </summary>
    /// <param name="input"></param>
    /// <summary>
    /// 为本地输入分配帧号、保存副本并发送。
    /// </summary>
    public void SendLocalInput(PlayerInput input)
    {
        input.PlayerId = localPlayerId;
        input.FrameIndex = _nextInputFrame++;
        
        // 缓存本地真实输入，供预测时组装对应帧使用。
        _localInputCache[input.FrameIndex] = input.Clone();
        NetworkSendInput(input);
    }
    
    /// <summary>
    /// 添加玩家状态
    /// </summary>
    /// <param name="playerId"></param>
    /// <param name="state"></param>
    /// <summary>
    /// 注册玩家初始状态，并在双方就绪后保存初始快照。
    /// </summary>
    public void RegisterPlayer(int playerId, PlayerState state)
    {
        _currentGameState.Players.Add(playerId, state);

        if (_currentGameState.Players.Count == totalPlayer)
            _stateHistory[0] = _currentGameState.Clone();
    }

    /// <summary>
    /// 拼出预测帧
    /// </summary>
    /// <param name="frameIndex"></param>
    /// <param name="frame"></param>
    /// <returns></returns>
    /// <summary>
    /// 结合本地输入和对手最近确认的移动输入组装预测帧。
    /// </summary>
    private bool TryBuildPredictedFrame(uint frameIndex, out FrameData frame)
    {
        frame = null;
        
        if (!_localInputCache.TryGetValue(frameIndex, out var localInput))
            return false;
        
        int opponentId = localPlayerId == 1 ? 2 : 1;
        var opponentInput = new PlayerInput
        {
            PlayerId = opponentId,
            FrameIndex = frameIndex
        };
        
        if (_confirmedInputHistory.TryGetValue(_lastConfirmedFrame, out var confirmedFrame))
        {
            var lastOpponentInput = confirmedFrame.Inputs[opponentId];
            opponentInput.MoveX = lastOpponentInput.MoveX;
            opponentInput.MoveZ = lastOpponentInput.MoveZ;
        }
        
        frame = new FrameData
        {
            BattleId = _battleId.ToString("D"),
            FrameIndex = frameIndex
        };
        frame.Inputs.Add(localPlayerId, localInput.Clone());
        frame.Inputs.Add(opponentId, opponentInput);
        return true;
    }
    #endregion
    
    #region 表现层(表现与逻辑分离)
    #region 总更新
    /// <summary>
    /// 根据当前逻辑状态更新角色和火球表现。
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
        UpdateFireballPresentation(host, guest);
    }
    
    /// <summary>
    /// 根据状态变化触发双方的动作动画。
    /// </summary>
    private void PresentActionAnimations(
        int previousHostAttack, int previousGuestAttack,
        FireballPhase previousHostFireballPhase, FireballPhase previousGuestFireballPhase)
    {
        var host = _hostCharacter.gameObject;
        var guest = _guestCharacter.gameObject;

        ApplyDodgeAnimation(1, host);
        ApplyDodgeAnimation(2, guest);

        ApplyAttackAnimation(1, host, previousHostAttack);
        ApplyAttackAnimation(2, guest, previousGuestAttack);

        ApplyFireballAnimation(1, host, previousHostFireballPhase);
        ApplyFireballAnimation(2, guest, previousGuestFireballPhase);
    }
    #endregion
    
    #region 同步模型根节点坐标
    /// <summary>
    /// 将双方角色根节点同步到逻辑位置。
    /// </summary>
    private void SyncBattlePositions(GameObject host, GameObject guest)
    {
        SyncPlayerRoot(1, host);
        SyncPlayerRoot(2, guest);
    }
    
    /// <summary>
    /// 更新角色根节点，同时保留模型当前世界位置。
    /// </summary>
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
    #endregion
    
    #region 插值计算模型相对于根节点的坐标
    /// <summary>
    /// 让模型平滑追赶根节点并更新移动动画。
    /// </summary>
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
    #endregion
    
    #region 插值计算火球坐标
    private readonly Dictionary<(int OwnerPlayerId, uint LaunchFrame), Transform> _fireballVisuals = new();
    private readonly HashSet<(int OwnerPlayerId, uint LaunchFrame)> _activeFireballIds = new();
    private readonly List<(int OwnerPlayerId, uint LaunchFrame)> _expiredFireballIds = new();
    private readonly List<(FireballState Projectile, Vector2Int Target)> _fireballHits = new();

    private void PresentFireballHits(BattleCharacter host, BattleCharacter guest)
    {
        foreach (var (projectile, target) in _fireballHits)
        {
            Vector2 towardProjectile = new Vector2(
                projectile.PositionXUnits - target.x, projectile.PositionZUnits - target.y).normalized;
            float radius = FixedPoint.ToMeters(BattleCollision.HurtRadius);
            var position = new Vector3(
                FixedPoint.ToMeters(target.x) + towardProjectile.x * radius,
                FixedPoint.ToMeters(projectile.PositionYUnits),
                FixedPoint.ToMeters(target.y) + towardProjectile.y * radius);
            var caster = projectile.OwnerPlayerId == 1 ? host : guest;
            caster.PlayFireballImpact(position, projectile.ChargeFrames / (float)MaxFireballChargeFrames);
        }
        _fireballHits.Clear();
    }

    /// <summary>
    /// 根据逻辑火球状态创建、移动和清理画面对象。
    /// </summary>
    private void UpdateFireballPresentation(GameObject host, GameObject guest)
    {
        ApplyChargeBallPresentation(1, host);
        ApplyChargeBallPresentation(2, guest);
        
        _activeFireballIds.Clear();
        foreach (var fireball in _currentGameState.Fireballs)
        {
            var id = (fireball.OwnerPlayerId, fireball.LaunchFrame);
            _activeFireballIds.Add(id);

            Vector3 targetPosition = new Vector3(
                FixedPoint.ToMeters(fireball.PositionXUnits),
                FixedPoint.ToMeters(fireball.PositionYUnits),
                FixedPoint.ToMeters(fireball.PositionZUnits));

            if (_fireballVisuals.TryGetValue(id, out var visual) && visual != null)
            {
                visual.position = Vector3.Lerp(visual.position, targetPosition, 35f * Time.deltaTime);
                continue;
            }

            var owner = fireball.OwnerPlayerId == 1 ? host : guest;
            if (owner == null || !owner.TryGetComponent<BattleCharacter>(out var character))
                continue;

            float chargeRatio = fireball.ChargeFrames / (float)MaxFireballChargeFrames;
            Vector3 direction = new Vector3(fireball.ForwardXUnits, 0f, fireball.ForwardZUnits);
            visual = character.CreateFireballVisual(targetPosition, direction, chargeRatio);
            if (visual != null)
                _fireballVisuals[id] = visual;
        }

        _expiredFireballIds.Clear();
        foreach (var entry in _fireballVisuals)
        {
            if (_activeFireballIds.Contains(entry.Key))
                continue;

            if (entry.Value != null)
            {
                var trail = entry.Value.GetComponentInChildren<TrailRenderer>();
                if (trail != null)
                {
                    trail.emitting = false;
                    trail.transform.SetParent(null, true);
                    var embers = trail.GetComponentInChildren<ParticleSystem>();
                    float fadeTime = trail.time;
                    if (embers != null)
                    {
                        embers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                        fadeTime = Mathf.Max(fadeTime, embers.main.startLifetime.constantMax);
                    }
                    UnityEngine.Object.Destroy(trail.gameObject, fadeTime);
                }
                UnityEngine.Object.Destroy(entry.Value.gameObject);
            }
            _expiredFireballIds.Add(entry.Key);
        }

        foreach (var id in _expiredFireballIds)
            _fireballVisuals.Remove(id);
    }

    private void ApplyChargeBallPresentation(int playerId, GameObject role)
    {
        if (role == null ||
            !role.TryGetComponent<BattleCharacter>(out var character) ||
            !_currentGameState.Players.TryGetValue(playerId, out var state))
        {
            return;
        }

        bool visible = state.FireballPhase != FireballPhase.Idle &&
            (state.FireballPhase != FireballPhase.Release || state.FireballPhaseFrames < FireballLaunchFrame);
        float chargeRatio = state.FireballChargeFrames / (float)MaxFireballChargeFrames;
        character.PresentChargeBall(visible, chargeRatio);
    }

    private void ClearFireballVisuals()
    {
        var battle = BattleMgr.Instance;
        if (battle.LocalCharacter != null && battle.LocalCharacter.TryGetComponent<BattleCharacter>(out var local))
            local.PresentChargeBall(false, 0f);
        if (battle.OpponentCharacter != null && battle.OpponentCharacter.TryGetComponent<BattleCharacter>(out var opponent))
            opponent.PresentChargeBall(false, 0f);

        foreach (var visual in _fireballVisuals.Values)
        {
            if (visual != null)
                UnityEngine.Object.Destroy(visual.gameObject);
        }

        _fireballVisuals.Clear();
        _activeFireballIds.Clear();
        _expiredFireballIds.Clear();
        _fireballHits.Clear();
    }
    #endregion
    
    #region 更新动画
    private static void PlayHitReaction(Animator animator)
    {
        int layer = animator.GetLayerIndex("HitReaction");
        if (layer >= 0)
            animator.CrossFadeInFixedTime("HitReaction.HitReact", 0.03f, layer, 0f);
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
        
        string animationName = GetDodgeAnimation(state.DodgeDirection);
        
        if (animationName != null)
            role.GetComponent<BattleCharacter>().Animator.CrossFadeInFixedTime(animationName, 0.05f, 0);
    }
    //攻击动画
    private void ApplyAttackAnimation(int playerId, GameObject role, int previousAttackIndex)
    {
        if (role == null ||
            !_currentGameState.Players.TryGetValue(playerId, out var state) ||
            state.FireballPhase != FireballPhase.Idle)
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
    //火球动画
    private void ApplyFireballAnimation(int playerId, GameObject role, FireballPhase previousPhase)
    {
        if (role == null ||
            !_currentGameState.Players.TryGetValue(playerId, out var state) ||
            state.FireballPhase == previousPhase)
        {
            return;
        }

        string animationName = state.FireballPhase == FireballPhase.Idle &&
            state.AttackIndex == 0 && state.DodgeFramesLeft == 0
            ? "Base Layer.Idle"
            : GetFireballAnimation(state.FireballPhase);

        if (animationName != null)
            role.GetComponent<BattleCharacter>().Animator.CrossFadeInFixedTime(animationName, 0.05f, 0);
    }

    private static void CorrectActionAnimation(Animator animator, PlayerState predicted, PlayerState corrected)
    {
        string correctedAnimation = GetActionAnimation(corrected);
        if (GetActionAnimation(predicted) != correctedAnimation)
            animator.CrossFadeInFixedTime(correctedAnimation, 0.05f, 0);
    }

    private static string GetActionAnimation(PlayerState state)
    {
        if (state.DodgeFramesLeft > 0)
            return GetDodgeAnimation(state.DodgeDirection) ?? "Base Layer.Idle";

        if (state.AttackIndex > 0)
            return $"Base Layer.Attack{state.AttackIndex}";

        return GetFireballAnimation(state.FireballPhase) ?? "Base Layer.Idle";
    }

    private static string GetDodgeAnimation(DodgeDirection direction) => direction switch
    {
        DodgeDirection.Forward => "Base Layer.DodgeForward",
        DodgeDirection.Backward => "Base Layer.DodgeBackward",
        DodgeDirection.Left => "Base Layer.DodgeLeft",
        DodgeDirection.Right => "Base Layer.DodgeRight",
        _ => null
    };

    private static string GetFireballAnimation(FireballPhase phase) => phase switch
    {
        FireballPhase.Start => "Base Layer.Fireball_Start",
        FireballPhase.Charge => "Base Layer.Fireball_ChargeLoop",
        FireballPhase.Release => "Base Layer.Fireball_Release",
        _ => null
    };
    #endregion
    #endregion
    
    #region 网络层
    /// <summary>
    /// 将本地输入封装为客户端消息并发送。
    /// </summary>
    private void NetworkSendInput(PlayerInput input)
    {
        var message = new BattleClientMessage { Input = input };
        NetWorkMgr._kcpAPI.Send(message.ToByteArray());
    }
    
    /// <summary>
    /// 校验并缓存服务端确认帧，对已预测输入进行核对。
    /// </summary>
    public void NetworkReceiveInput(FrameData frameData)
    {
        if (frameData == null || _battleId == Guid.Empty)
            return;
        
        if (!Guid.TryParse(frameData.BattleId, out var battleId) ||
            battleId != _battleId)
            return;
        
        uint frameIndex = frameData.FrameIndex;
        
        if (frameIndex <= _lastConfirmedFrame ||
            frameIndex - _lastConfirmedFrame > FrameHistoryLimit)
        {
            return;
        }
        
        if (frameData.Inputs.Count != totalPlayer ||
            !frameData.Inputs.ContainsKey(1) ||
            !frameData.Inputs.ContainsKey(2))
        {
            return;
        }
        
        // 去重并保存确认输入，供预测核对与回滚使用。
        if (!_confirmedInputHistory.TryAdd(frameIndex, frameData))
            return;
        
        #region 状态核对(决定是否要回滚)
        //本地还没执行这一帧，放进待执行缓冲区
        if (frameIndex > _currentFrame)
        {
            _frameBuffer.TryAdd(frameIndex, frameData);
            return;
        }
        
        //本地已经执行这一帧，取出当时实际使用的输入
        if (!_executedInputHistory.TryGetValue(frameIndex, out var executedFrame))
            return;

        bool hostMatches = executedFrame.Inputs[1].Equals(frameData.Inputs[1]);
        bool guestMatches = executedFrame.Inputs[2].Equals(frameData.Inputs[2]);
        
        if (hostMatches && guestMatches)
            return;
        
        //保留最早需要重算的帧
        if (!_rollbackFromFrame.HasValue || frameIndex < _rollbackFromFrame.Value)
            _rollbackFromFrame = frameIndex;

        #endregion
    }
    #endregion
}
