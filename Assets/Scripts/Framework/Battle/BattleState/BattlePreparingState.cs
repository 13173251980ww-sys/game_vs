using UnityEngine;
using UnityEngine.Rendering.Universal;

public class BattlePreparingState : BattleState
{
    private int _createdCharacterCount;
    
    public BattlePreparingState(BattleMgr battle) : base(battle) { }
    
    public override void Enter()
    {
        _createdCharacterCount = 0;
        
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

                    //设置UI面板
                    UIMgr.Instance.ShowPanel<BattlePanel>(
                        E_UILayer.Middle,
                        panel =>
                        {
                            if (battle.CurrentState != this || character == null)
                                return;
                            
                            UIMgr.Instance.HidePanel<MainPanel>();
                            UIMgr.Instance.HidePanel<RoomPanel>();
                            UIMgr.Instance.HidePanel<RoomDetailPanel>();

                            OnCharacterPrepared();
                        });
                }
                else
                {
                    OnCharacterPrepared();
                }
            });
    }
    
    private void OnCharacterPrepared()
    {
        _createdCharacterCount++;

        if (_createdCharacterCount != 2)
            return;
        
        var panel = UIMgr.Instance.GetPanel<BattlePanel>();
        panel.SetBattleInfo(
            battle.LocalCharacter.GetComponent<BattleHealth>(),
            battle.OpponentCharacter.GetComponent<BattleHealth>());
        
        battle.CompletePreparation();
    }
}
