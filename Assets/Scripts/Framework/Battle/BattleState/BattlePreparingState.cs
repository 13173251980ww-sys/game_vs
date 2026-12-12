using UnityEngine;
using UnityEngine.Rendering.Universal;
using GameVs.Battle.Protocol;
using Google.Protobuf;

/// <summary>
/// 战斗准备状态，用于初始化角色位置，播放背景音乐，初始化KCP服务器并注册回调,预加载AB包
///
/// 当收到就绪收到Start信号或收到返回房间信号时切换状态
/// </summary>
public class BattlePreparingState : BattleState
{ 
    public BattlePreparingState(BattleMgr battle) : base(battle) { }

    #region 配置
    private int _createdCharacterCount;//已创建的角色数量
    private bool _joinSent;//是否加入
    private bool _battlePanelReady;//是否就绪
    #endregion
    
    /// <summary>
    /// 连接战斗服务，初始化场景表现并开始创建双方角色。
    /// </summary>
    public override void Enter()
    {
        _createdCharacterCount = 0;
        
        //连接KCP服务器
        NetWorkMgr._kcpAPI.Connect(() =>
        {
            var join = new BattleJoin
            {
                BattleId = battle.BattleId.ToString("D"),
                IsRoomHost = battle.IsRoomHost
            };

            var message = new BattleClientMessage { Join = join };
            NetWorkMgr._kcpAPI.Send(message.ToByteArray());

            _joinSent = true;
            TrySendBattleReady();
        },OnBattleServerMessage);
        
        //播放背景音乐
        MusicMgr.Instance.PlayBKMusic("Fight");
        
        ConfigureBattleCameras();
        
        //生成角色并进行摄像机跟随
        SpawnCharacter(
            battle.HostCharacterId,
            "HostSpawnPoint",
            battle.IsRoomHost);
        
        SpawnCharacter(
            battle.GuestCharacterId,
            "GuestSpawnPoint",
            !battle.IsRoomHost);
    }

    private static void ConfigureBattleCameras()
    {
        var uiManager = UIMgr.Instance;
        var mainCamera = Camera.main;
        var uiCamera = uiManager.UICamera;
        if (mainCamera != null && uiCamera != null)
        {
            var mainCameraData = mainCamera.GetUniversalAdditionalCameraData();
            var uiCameraData = uiCamera.GetUniversalAdditionalCameraData();
            var mainRenderer = mainCameraData.scriptableRenderer;
            var uiRenderer = uiCameraData.scriptableRenderer;
            if (mainRenderer != null && uiRenderer != null &&
                mainRenderer.GetType() == uiRenderer.GetType() &&
                uiRenderer.SupportsCameraStackingType(CameraRenderType.Overlay))
            {
                mainCameraData.renderType = CameraRenderType.Base;
                var cameraStack = mainCameraData.cameraStack;
                if (cameraStack != null)
                {
                    uiCameraData.renderType = CameraRenderType.Overlay;
                    if (!cameraStack.Contains(uiCamera))
                        cameraStack.Add(uiCamera);
                    return;
                }
            }
        }

        Debug.LogWarning("战斗相机栈不可用，使用屏幕叠加模式显示战斗界面。");
        uiManager.SetScreenSpaceOverlay(true);
    }
    
    /// <summary>
    /// 创建角色
    /// </summary>
    /// <param name="characterId">人物ID</param>
    /// <param name="spawnName">位置名字</param>
    /// <param name="isLocalPlayer">是否是本地玩家</param>
    /// <summary>
    /// 按角色配置异步加载模型和默认外观。
    /// </summary>
    private void SpawnCharacter(
        int characterId,
        string spawnName,
        bool isLocalPlayer)
    {
        var config = battle.Catalog.FindById(characterId);
        var spawnPoint = GameObject.Find(spawnName);
        
        var position = spawnPoint.transform.position;
        var rotation = spawnPoint.transform.rotation;

        ABMgr.Instance.LoadAsync<GameObject>(
            config.modelAddress,
            prefab =>
            {
                if (battle.CurrentState != this)
                {
                    if (prefab != null)
                        ABMgr.Instance.Release(prefab);
                    return;
                }

                if (prefab == null)
                {
                    FailCharacterLoad(config.modelAddress);
                    return;
                }

                if (string.IsNullOrEmpty(config.defaultAppearanceAddress))
                {
                    CreateCharacter(config, prefab, null, position, rotation, isLocalPlayer);
                    return;
                }

                ABMgr.Instance.LoadAsync<CharacterDefaultAppearance>(config.defaultAppearanceAddress, appearance =>
                {
                    if (battle.CurrentState != this || appearance == null)
                    {
                        ABMgr.Instance.Release(prefab);
                        if (appearance != null)
                            ABMgr.Instance.Release(appearance);
                        if (battle.CurrentState == this)
                            FailCharacterLoad(config.defaultAppearanceAddress);
                        return;
                    }

                    CreateCharacter(config, prefab, appearance, position, rotation, isLocalPlayer);
                });
            });
    }

    /// <summary>
    /// 实例化角色，应用外观和战斗属性并注册角色。
    /// </summary>
    private void CreateCharacter(
        CharacterConfig config, GameObject prefab, CharacterDefaultAppearance appearance,
        Vector3 position, Quaternion rotation, bool isLocalPlayer)
    {
        var character = Object.Instantiate(prefab, position, rotation);
        if (!character.TryGetComponent<BattleCharacter>(out var battleCharacter))
            battleCharacter = character.AddComponent<BattleCharacter>();

        if (appearance != null && !battleCharacter.ApplyDefaultAppearance(appearance))
        {
            Object.Destroy(character);
            ABMgr.Instance.Release(appearance);
            ABMgr.Instance.Release(prefab);
            FailCharacterLoad(config.defaultAppearanceAddress);
            return;
        }

        battleCharacter.InitializeHealth(config.maxHp);
        battleCharacter.InitializeAttackPower(config.attackPower);
        battle.RegisterCharacter(character, prefab, appearance, isLocalPlayer);

        var mainCamera = Camera.main;
        if (isLocalPlayer && mainCamera != null && mainCamera.TryGetComponent<BattleCamera>(out var cameraFollow))
            cameraFollow.Follow(battleCharacter);

        OnCharacterPrepared();
    }

    /// <summary>
    /// 处理角色资源加载失败并退出战斗。
    /// </summary>
    private void FailCharacterLoad(string address)
    {
        Debug.LogError($"战斗角色资源加载失败，地址 {address}");
        NetWorkMgr._httpAPI.Post<BattleEndedNotification>(
            $"/api/rooms/{battle.RoomId}/battle/end",
            new EndBattleRequest { battleId = battle.BattleId.ToString("D") },
            _ => { }, _ => { });

        battle.ChangeState(new BattleExitingState(battle));
        UIMgr.Instance.ShowPanel<ToastPopup>(E_UILayer.System, panel =>
            panel.SetContent("角色加载失败", "已返回房间，请重试。"));
    }
    
    /// <summary>
    /// 角色创建回调
    /// </summary>
    private void OnCharacterPrepared()
    {
        _createdCharacterCount++;

        if (_createdCharacterCount != 2)
            return;
        
        int localCharacterId = battle.IsRoomHost ? battle.HostCharacterId : battle.GuestCharacterId;
        int opponentCharacterId = battle.IsRoomHost ? battle.GuestCharacterId : battle.HostCharacterId;

        UIMgr.Instance.ShowPanel<BattlePanel>(
            E_UILayer.Middle,
            panel =>
            {
                if (battle.CurrentState != this)
                    return;

                panel.SetBattleInfo(
                    battle.LocalCharacter.GetComponent<BattleCharacter>(),
                    battle.Catalog.FindById(localCharacterId),
                    battle.OpponentCharacter.GetComponent<BattleCharacter>(),
                    battle.Catalog.FindById(opponentCharacterId));

                UIMgr.Instance.HidePanel<MainPanel>();
                UIMgr.Instance.HidePanel<RoomPanel>();
                UIMgr.Instance.HidePanel<RoomDetailPanel>();

                _battlePanelReady = true;
                TrySendBattleReady();
            });
    }
    
    /// <summary>
    /// 检测是否在开局时收到返回房间
    /// </summary>
    /// <param name="deltaTime"></param>
    /// <summary>
    /// 检查准备阶段是否收到返回房间请求。
    /// </summary>
    public override void Tick(float deltaTime)
    {
        if (battle.IsReturnPending)
            CompletePreparation();
    }
    
    /// <summary>
    /// 处理收到的KCP信息
    /// </summary>
    /// <param name="data">收到的byte信息</param>
    /// <summary>
    /// 解析服务端开局消息或战斗帧并交给相应流程。
    /// </summary>
    private void OnBattleServerMessage(System.ArraySegment<byte> data)
    {
        var message = BattleServerMessage.Parser.ParseFrom(data.Array, data.Offset, data.Count);
        string battleId = battle.BattleId.ToString("D");
        
        //收到帧数据后，交给帧同步管理器处理
        if (message.PayloadCase == BattleServerMessage.PayloadOneofCase.Frame)
        {
            if (battle.CurrentState is BattleRunningState)
                LockStepMgr.Instance.NetworkReceiveInput(message.Frame);
            
            return;
        }
        
        //收到开始信号后切换到Running状态
        if (message.PayloadCase != BattleServerMessage.PayloadOneofCase.Start)
            return;
        
        var start = message.Start;
        
        if (battle.CurrentState != this || start.BattleId != battleId)
            return;
        
        CompletePreparation();
    }
    
    /// <summary>
    /// 发送就绪帧
    /// </summary>
    private void TrySendBattleReady()
    {
        if (!_joinSent || !_battlePanelReady)
            return;
        
        var message = new BattleClientMessage
        {
            Ready = new BattleReady
            {
                BattleId = battle.BattleId.ToString("D")
            }
        };
        
        NetWorkMgr._kcpAPI.Send(message.ToByteArray());
    }

    /// <summary>
    /// 结束准备状态(离开/运行)
    /// </summary>
    private void CompletePreparation()
    {
        if (battle.IsReturnPending)
            battle.ChangeState(new BattleExitingState(battle));
        else
            battle.ChangeState(new BattleRunningState(battle));
    }
}
