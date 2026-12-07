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
    private const uint FireballStartFrames = 8;
    private const uint MaxFireballChargeFrames = 40;
    private const uint FireballLaunchFrame = 4;
    private const uint FireballReleaseFrames = 15;
    private const int FireballSpawnHeightUnits = 12_200;
    private const int FireballSpawnForwardUnits = 5_000;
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
        
        var hostState = _currentGameState.Players[1];
        var guestState = _currentGameState.Players[2];
        int previousHostAttack = hostState.AttackIndex;
        int previousGuestAttack = guestState.AttackIndex;
        FireballPhase previousHostFireballPhase = hostState.FireballPhase;
        FireballPhase previousGuestFireballPhase = guestState.FireballPhase;
        int previousHostHp = hostState.Hp;
        int previousGuestHp = guestState.Hp;
        
        var battle = BattleMgr.Instance;
        var host = battle.IsRoomHost ? battle.LocalCharacter : battle.OpponentCharacter;
        var guest = battle.IsRoomHost ? battle.OpponentCharacter : battle.LocalCharacter;
        var hostCharacter = host.GetComponent<BattleCharacter>();
        var guestCharacter = guest.GetComponent<BattleCharacter>();
        int hostAttackPower = hostCharacter.AttackPower;
        int guestAttackPower = guestCharacter.AttackPower;
        
        //3.执行本帧移动和碰撞
        ExecuteLogic(frameData, hostAttackPower, guestAttackPower);
        SyncBattlePositions(host, guest);
        PresentFireballHits(hostCharacter, guestCharacter);
        
        DoHitCheck(hostState, guestState, hostAttackPower);
        DoHitCheck(guestState, hostState, guestAttackPower);
        hostCharacter.SyncHpFromState();
        guestCharacter.SyncHpFromState();

        //4.帧计数+1
        _currentFrame = targetFrame;
        _currentGameState.FrameIndex = targetFrame;
        
        PresentActionAnimations(
            previousHostAttack, previousGuestAttack,
            previousHostFireballPhase, previousGuestFireballPhase);

        if (hostState.Hp < previousHostHp)
            PlayHitReaction(hostCharacter.Animator);
        if (guestState.Hp < previousGuestHp)
            PlayHitReaction(guestCharacter.Animator);
        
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
        ClearFireballVisuals();
    }

    #region 闪避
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
    #endregion

    #region 攻击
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

    private static void SetFireballPhase(PlayerState state, FireballPhase phase)
    {
        state.FireballPhase = phase;
        state.FireballPhaseFrames = 0;
    }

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
    #region 总更新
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
    
    private void PresentActionAnimations(
        int previousHostAttack, int previousGuestAttack,
        FireballPhase previousHostFireballPhase, FireballPhase previousGuestFireballPhase)
    {
        var battle = BattleMgr.Instance;
        var host = battle.IsRoomHost ? battle.LocalCharacter : battle.OpponentCharacter;
        var guest = battle.IsRoomHost ? battle.OpponentCharacter : battle.LocalCharacter;

        ApplyDodgeAnimation(1, host);
        ApplyDodgeAnimation(2, guest);

        ApplyAttackAnimation(1, host, previousHostAttack);
        ApplyAttackAnimation(2, guest, previousGuestAttack);

        ApplyFireballAnimation(1, host, previousHostFireballPhase);
        ApplyFireballAnimation(2, guest, previousGuestFireballPhase);
    }
    #endregion
    
    #region 同步模型根节点坐标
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
    #endregion
    
    #region 插值计算模型相对于根节点的坐标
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

        string animationName = state.FireballPhase switch
        {
            FireballPhase.Start => "Base Layer.Fireball_Start",
            FireballPhase.Charge => "Base Layer.Fireball_ChargeLoop",
            FireballPhase.Release => "Base Layer.Fireball_Release",
            FireballPhase.Idle when state.AttackIndex == 0 && state.DodgeFramesLeft == 0 => "Base Layer.Idle",
            _ => null
        };

        if (animationName != null)
            role.GetComponent<BattleCharacter>().Animator.CrossFadeInFixedTime(animationName, 0.05f, 0);
    }
    #endregion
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
