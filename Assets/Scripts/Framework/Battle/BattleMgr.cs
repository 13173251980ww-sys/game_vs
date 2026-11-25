using UnityEngine;
using UnityEngine.Rendering.Universal;

public class BattleMgr : BaseMgr<BattleMgr>
{
    private BattleMgr(){}

    private GameObject _character;
    
    public void InitBattle(int selectedCharacterId,CharacterCatalog catalog,bool isRoomHost)
    {
        Debug.Log($"[Battle] InitBattle: characterId={selectedCharacterId}, isRoomHost={isRoomHost}");
        
        #region UI初始化
        UIMgr.Instance.HidePanel<MainPanel>();
        UIMgr.Instance.HidePanel<RoomPanel>();
        UIMgr.Instance.HidePanel<RoomDetailPanel>();
        
        #endregion
        
        #region 切换背景音乐
        MusicMgr.Instance.PlayBKMusic("Fight");
        #endregion

        #region 实例化角色到对应位置
        var config = catalog != null ? catalog.FindById(selectedCharacterId) : null;
        if (config == null || config.modelPrefab == null)
        {
            Debug.LogError(
                $"[Battle] 角色配置或预制体缺失：id={selectedCharacterId}, " +
                $"catalog={catalog != null}, config={config != null}");
            return;
        }

        string spawnName = isRoomHost ? "HostSpawnPoint" : "GuestSpawnPoint";
        var spawnPoint = GameObject.Find(spawnName);
        if (spawnPoint == null)
        {
            Debug.LogError($"[Battle] 找不到出生点：{spawnName}");
            return;
        }

        var character = Object.Instantiate(
            config.modelPrefab, spawnPoint.transform.position, spawnPoint.transform.rotation);

        Debug.Log(
            $"[Battle] 实例化成功：{character.name}, " +
            $"position={character.transform.position}, active={character.activeInHierarchy}");
        #endregion
        
        #region 设置摄像机
        //主摄像机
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
        
        //设置主摄像机跟随角色
        if(mainCamera!=null &&mainCamera.TryGetComponent<BattleCamera>(out var cameraFollow))
        {
            cameraFollow.Follow(_character.transform);
        }
        
        //设置堆叠
        if (!cameraStack.Contains(uiCamera))
            cameraStack.Add(uiCamera);
        #endregion
    }
    
    
}
