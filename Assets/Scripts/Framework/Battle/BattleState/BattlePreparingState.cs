using UnityEngine;
using UnityEngine.Rendering.Universal;
using GameVs.Battle.Protocol;
using Google.Protobuf;

public class BattlePreparingState : BattleState
{
    private int _createdCharacterCount;
    private bool _joinSent;
    private bool _battlePanelReady;
    
    public BattlePreparingState(BattleMgr battle) : base(battle) { }
    
    public override void Enter()
    {
        _createdCharacterCount = 0;
        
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
        
        //设置摄像机
        var mainCamera = Camera.main;
        var uiCamera = UIMgr.Instance.UICamera;
        
        var mainCameraData = mainCamera.GetUniversalAdditionalCameraData();
        mainCameraData.renderType = CameraRenderType.Base;
        
        var uiCameraData = uiCamera.GetUniversalAdditionalCameraData();
        uiCameraData.renderType = CameraRenderType.Overlay;
        
        var cameraStack = mainCameraData.cameraStack;
        
        if (!cameraStack.Contains(uiCamera))
            cameraStack.Add(uiCamera);
        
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
                    ABMgr.Instance.Release(prefab);
                    return;
                }

                var character = Object.Instantiate(
                    prefab,
                    position,
                    rotation);
                
                var health = character.AddComponent<BattleHealth>();
                health.Initialize(config.maxHp);
                Debug.Log($"{character.name} 初始血量 {health.CurrentHp}/{health.MaxHp}");
                
                battle.RegisterCharacter(
                    character,
                    prefab,
                    isLocalPlayer);
                
                if (isLocalPlayer)
                {
                    if (!character.TryGetComponent<BattleCharacter>(out var battleCharacter))
                        battleCharacter = character.AddComponent<BattleCharacter>();

                    battleCharacter.InitializeAttackPower(config.attackPower);
                    
                    var mainCamera = Camera.main;

                    if (mainCamera != null &&
                        mainCamera.TryGetComponent<BattleCamera>(out var cameraFollow))
                    {
                        cameraFollow.Follow(character.transform);
                    }
                }

                OnCharacterPrepared();
            });
    }
    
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
                    battle.LocalCharacter.GetComponent<BattleHealth>(),
                    battle.Catalog.FindById(localCharacterId),
                    battle.OpponentCharacter.GetComponent<BattleHealth>(),
                    battle.Catalog.FindById(opponentCharacterId));

                UIMgr.Instance.HidePanel<MainPanel>();
                UIMgr.Instance.HidePanel<RoomPanel>();
                UIMgr.Instance.HidePanel<RoomDetailPanel>();

                _battlePanelReady = true;
                TrySendBattleReady();
            });
    }
    
    public override void Tick(float deltaTime)
    {
        if (_battlePanelReady && battle.IsReturnPending)
            battle.CompletePreparation();
    }
    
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
    
    private void OnBattleServerMessage(System.ArraySegment<byte> data)
    {
        var message = BattleServerMessage.Parser.ParseFrom(data.Array, data.Offset, data.Count);
        string battleId = battle.BattleId.ToString("D");

        if (message.PayloadCase == BattleServerMessage.PayloadOneofCase.Frame)
        {
            var frame = message.Frame;
            
            if (frame.BattleId == battleId && battle.CurrentState is BattleRunningState running)
            {
                running.ApplyBattleFrame(frame);
            }
            
            return;
        }

        if (message.PayloadCase != BattleServerMessage.PayloadOneofCase.Start)
            return;

        var start = message.Start;

        if (battle.CurrentState != this || start.BattleId != battleId)
            return;

        Debug.Log($"收到开局消息，对局 {start.BattleId}");
        battle.CompletePreparation();
    }
}
