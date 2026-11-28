using System;
using System.Collections.Generic;
using UnityEngine;


public sealed class RoomBattleController : IDisposable
{
    private readonly CharacterCatalog _characterCatalog;
    private readonly Func<bool> _canEnterBattle;
    private readonly Action _stateChanged;
    private readonly Action _refreshRoom;
    private int _roomId;
    private int _hostCharacterId;
    private int _guestCharacterId;
    private int _startVersion;
    private bool _disposed;
    private static readonly HashSet<Guid> _enteredBattleIds = new();
    private bool _isRoomHost;
    private bool _isStartingBattle;
    private bool _isEnteringBattle;


    public bool IsRoomHost => _isRoomHost;
    public bool IsEnteringBattle => _isEnteringBattle;

    public RoomBattleController(CharacterCatalog catalog, Func<bool> canEnterBattle,
        Action stateChanged, Action refreshRoom)
    {
        _characterCatalog = catalog;
        _canEnterBattle = canEnterBattle;
        _stateChanged = stateChanged;
        _refreshRoom = refreshRoom;
    }

    public void SetRoomInfo(int roomId, int hostCharacterId, int guestCharacterId, bool isHost)
    {
        if (_disposed)
            return;

        if (_roomId != roomId)
        {
            _roomId = roomId;
            _isStartingBattle = false;
            _startVersion++;
        }

        _hostCharacterId = hostCharacterId;
        _guestCharacterId = guestCharacterId;
        _isRoomHost = isHost;
    }

    public void Dispose()
    {
        _disposed = true;
        _startVersion++;
    }

    public bool IsBattleFlowActive => _isStartingBattle || _isEnteringBattle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEnteredBattles()
    {
        _enteredBattleIds.Clear();
    }

    public void StartBattle()
    {
        if (_disposed || IsBattleFlowActive || !_isRoomHost || _roomId <= 0 || !_canEnterBattle())
            return;

        int roomId = _roomId;
        int version = ++_startVersion;
        _isStartingBattle = true;
        NotifyStateChanged();

        NetWorkMgr._httpAPI.Post<StartBattleResponse>(
            $"/api/rooms/{roomId}/battle/start",
            null,
            response => CompleteStartBattle(roomId, version, response),
            _ => CompleteStartBattle(roomId, version, null));
    }

    private void CompleteStartBattle(int roomId, int version, StartBattleResponse response)
    {
        if (_disposed || !_canEnterBattle() || _roomId != roomId ||
            _startVersion != version || !_isStartingBattle)
            return;

        _isStartingBattle = false;
        if (response?.roomId == roomId)
        {
            EnterBattle(response.battleId);
            if (!_isEnteringBattle)
                _refreshRoom?.Invoke();
        }

        NotifyStateChanged();
    }

    private void NotifyStateChanged()
    {
        _stateChanged?.Invoke();
    }

    public void EnterBattle(string battleId)
    {
        if (_disposed || _isEnteringBattle || !_canEnterBattle() ||
            !Guid.TryParse(battleId, out var id) || id == Guid.Empty ||
            !_enteredBattleIds.Add(id))
            return;

        _isEnteringBattle = true;
        NotifyStateChanged();

        int hostCharacterId = _hostCharacterId;
        int guestCharacterId = _guestCharacterId;
        bool isHost = _isRoomHost;

        SceneMgr.Instance.LoadSceneAsync("BattleScene", () =>
        {
            BattleMgr.Instance.InitBattle(hostCharacterId, guestCharacterId, _characterCatalog, isHost);
        });
    }
}
