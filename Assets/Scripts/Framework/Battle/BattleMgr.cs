using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class BattleMgr : BaseMgr<BattleMgr>
{
    private BattleMgr(){}
    
    private readonly List<GameObject> _modelPrefabs = new();
    private GameObject _localCharacter;
    private GameObject _opponentCharacter;
    
    public void InitBattle(
        int hostCharacterId,
        int guestCharacterId,
        CharacterCatalog catalog,
        bool isRoomHost)
    {
        #region 切换背景音乐
        MusicMgr.Instance.PlayBKMusic("Fight");
        #endregion
        
        #region 角色初始化
        SpawnCharacter(hostCharacterId, "HostSpawnPoint",catalog, isRoomHost);
        SpawnCharacter(guestCharacterId, "GuestSpawnPoint", catalog, !isRoomHost);
        #endregion
        
        #region 设置摄像机
        var mainCamera = Camera.main;
        var mainCameraData = mainCamera.GetUniversalAdditionalCameraData();
        mainCameraData.renderType = CameraRenderType.Base;
        
        var cameraStack = mainCameraData.cameraStack;
        if (cameraStack == null)
            return;
        
        //UI摄像机
        var uiCamera = UIMgr.Instance.UICamera;
        var uiCameraData = uiCamera.GetUniversalAdditionalCameraData();
        uiCameraData.renderType = CameraRenderType.Overlay;
        
        //设置堆叠
        if (!cameraStack.Contains(uiCamera))
            cameraStack.Add(uiCamera);
        #endregion
        
        #region UI初始化
        UIMgr.Instance.HidePanel<MainPanel>();
        UIMgr.Instance.HidePanel<RoomPanel>();
        UIMgr.Instance.HidePanel<RoomDetailPanel>();
        
        #endregion
    }

    private void SpawnCharacter(
        int selectedCharacterId,
        string spawnName,
        CharacterCatalog catalog,
        bool isLocalPlayer)
    {
        var config = catalog != null
            ? catalog.FindById(selectedCharacterId)
            : null;

        var spawnPoint = GameObject.Find(spawnName);
        
        ABMgr.Instance.LoadAsync<GameObject>(config.modelAddress, prefab =>
        {
            if (prefab == null)
                return;
            
            _modelPrefabs.Add(prefab);

            var character = Object.Instantiate(prefab, spawnPoint.transform.position, spawnPoint.transform.rotation);
            
            if (isLocalPlayer)
            {
                _localCharacter = character;

                UIMgr.Instance.ShowPanel<BattlePanel>(E_UILayer.Middle,
                    panel => panel.BindLocalCharacter(character));
                
                var mainCamera = Camera.main;
                if (mainCamera != null &&
                    mainCamera.TryGetComponent<BattleCamera>(out var cameraFollow))
                {
                    cameraFollow.Follow(_localCharacter.transform);
                }
            }
            else
            {
                _opponentCharacter = character;
            }
        });
    }
    
    public void ExitBattle()
    {
        for (var i = 0; i < _modelPrefabs.Count; i++)
        {
            ABMgr.Instance.Release(_modelPrefabs[i]);
        }
    }
}
