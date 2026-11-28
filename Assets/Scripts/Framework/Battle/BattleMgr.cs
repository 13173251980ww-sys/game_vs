
using System.Collections.Generic;
using UnityEngine;

public class BattleMgr : BaseMgr<BattleMgr>
{
    private BattleMgr()
    {
        MonoMgr.Instance.AddUpdateEvent(UpdateState);
    }
    private BattleState _currentState;
    private readonly List<GameObject> _modelPrefabs = new();
    public bool IsRoomHost { get; private set; }
    public int HostCharacterId { get; private set; }
    public int GuestCharacterId { get; private set; }
    public CharacterCatalog Catalog { get; private set; }
    public GameObject LocalCharacter { get; private set; }
    public GameObject OpponentCharacter { get; private set; }
    public BattleState CurrentState => _currentState;
    
    public void ChangeState(BattleState nextState)
    {
        if (_currentState == nextState)
            return;
        
        _currentState?.Exit();
        _currentState = nextState;
        _currentState?.Enter();
    }
    
    //准备
    public void PrepareBattle(int hostCharacterId,int guestCharacterId,CharacterCatalog characterCatalog,bool isRoomHost)
    {
        HostCharacterId = hostCharacterId;
        GuestCharacterId = guestCharacterId;
        Catalog = characterCatalog;
        IsRoomHost = isRoomHost;
        
        ChangeState(new BattlePreparingState(this));
    }
    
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
    
    //TODO:结束战斗时，应该记得取消注册事件
}
