using System.Collections.Generic;
using UnityEngine;
using System;

public class BattleMgr : BaseMgr<BattleMgr>
{
    private BattleMgr() { }
    #region 配置
    private BattleState _currentState;
    private bool _returnAfterPreparing;
    private readonly List<GameObject> _modelPrefabs = new();
    public bool IsRoomHost { get; private set; }
    public int HostCharacterId { get; private set; }
    public int GuestCharacterId { get; private set; }
    public CharacterCatalog Catalog { get; private set; }
    public GameObject LocalCharacter { get; private set; }
    public GameObject OpponentCharacter { get; private set; }
    public BattleState CurrentState => _currentState;
    internal bool IsReturnPending => _returnAfterPreparing;
    public int RoomId { get; private set; }
    public Guid BattleId { get; private set; }
    #endregion
    
    /// <summary>
    /// 初始化战斗，加载战斗场景并进入BattlePreparingState
    /// </summary>
    /// <param name="roomId">房间ID</param>
    /// <param name="battleId">战斗ID</param>
    /// <param name="hostCharacterId">房主所选角色ID</param>
    /// <param name="guestCharacterId">客人所选角色ID</param>
    /// <param name="characterCatalog">角色配置类</param>
    /// <param name="isRoomHost">本地角色标志位</param>
    public void PrepareBattle(
        int roomId, Guid battleId, int hostCharacterId, int guestCharacterId,
        CharacterCatalog characterCatalog, bool isRoomHost)
    {
        RoomId = roomId;
        BattleId = battleId;
        HostCharacterId = hostCharacterId;
        GuestCharacterId = guestCharacterId;
        Catalog = characterCatalog;
        IsRoomHost = isRoomHost;
        
        _returnAfterPreparing = false;

        SceneMgr.Instance.LoadSceneAsync("BattleScene", () =>
        {
            if (_returnAfterPreparing)
            {
                ChangeState(new BattleExitingState(this));
                return;
            }

            MonoMgr.Instance.AddUpdateEvent(UpdateState);
            ChangeState(new BattlePreparingState(this));
        });
    }
    
    /// <summary>
    /// 切换战斗状态机状态
    /// </summary>
    /// <param name="nextState"></param>
    public void ChangeState(BattleState nextState)
    {
        if (_currentState == nextState)
            return;
        
        _currentState?.Exit();
        _currentState = nextState;
        _currentState?.Enter();
    }
    
    public void ReturnToRoom(int roomId, Guid battleId)
    {
        if (battleId == Guid.Empty || RoomId != roomId || BattleId != battleId ||
            _currentState is BattleExitingState)
            return;
        
        if (_currentState == null || _currentState is BattlePreparingState)
        {
            _returnAfterPreparing = true;
            return;
        }
        
        ChangeState(new BattleExitingState(this));
    }
    
    public void CheckBattleAfterReconnect()
    {
        if (BattleId == Guid.Empty || _currentState is BattleExitingState)
            return;

        int roomId = RoomId;
        Guid battleId = BattleId;
        NetWorkMgr._httpAPI.Get<RoomDetailResponse>($"/api/rooms/{roomId}", response =>
        {
            if (response?.roomId == roomId &&
                (!Guid.TryParse(response.battleId, out var activeBattleId) || activeBattleId != battleId))
            {
                ReturnToRoom(roomId, battleId);
            }
        });
    }
    
    /// <summary>
    /// 注册角色
    /// </summary>
    /// <param name="character">角色</param>
    /// <param name="modelPrefab">角色模型预制体</param>
    /// <param name="isLocalPlayer">是否是本地玩家</param>
    public void RegisterCharacter(
        GameObject character,
        GameObject modelPrefab,
        bool isLocalPlayer)
    {
        _modelPrefabs.Add(modelPrefab);

        if (isLocalPlayer)
            LocalCharacter = character;
        else
            OpponentCharacter = character;
    }
    
    //战斗中
    private void UpdateState()
    {
        _currentState?.Tick(Time.deltaTime);
    }
    
    /// <summary>
    /// 重置战斗状态
    /// </summary>
    public void ReleaseBattleCharacters()
    {
        MonoMgr.Instance.RemoveUpdateEvent(UpdateState);
        RoomId = 0;
        BattleId = Guid.Empty;
        _returnAfterPreparing = false;
        LocalCharacter = null;
        OpponentCharacter = null;
        
        NetWorkMgr._kcpAPI.Disconnect();

        foreach (var prefab in _modelPrefabs)
            ABMgr.Instance.Release(prefab);
        
        _modelPrefabs.Clear();
    }
}
