using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class RoomDetailPanel : BasePanel
{
    [SerializeField] private CharacterCatalog _characterCatalog;

    private int _roomId;
    private int _roomRefreshVersion;
    private int _roomSessionVersion;
    private RoomChatController _chat;
    private RoomCharacterSelectionController _characters;
    private RoomBattleController _battle;

    public int RoomId => _roomId;

    public override void ShowMe()
    {
        base.ShowMe();
        EnsureControllers();
    }

    private void EnsureControllers()
    {
        if (_chat != null)
            return;

        _chat = new RoomChatController(
            GetControl<Text>("ChatMessages"),
            GetControl<ScrollRect>("ChatHistory"),
            GetControl<InputField>("ChatInput"),
            ShowChatSendError);
        _characters = new RoomCharacterSelectionController(
            _characterCatalog,
            GetControl<Dropdown>("HostCharacterDropdown"),
            GetControl<Dropdown>("GuestCharacterDropdown"),
            Refresh);
        _battle = new RoomBattleController(_characterCatalog,
            () => this != null && isActiveAndEnabled,
            UpdateBattleControls, Refresh);
    }

    public void SetRoomInfo(RoomDetailResponse response)
    {
        if (response == null || (_battle != null && _battle.IsEnteringBattle))
            return;

        EnsureControllers();
        GetControl<Text>("RoomName").text = response.roomName;
        GetControl<Text>("RoomInfo").text = $"房间号：{response.roomId}";
        GetControl<Text>("PlayerCount").text = $"玩家 {response.playerCount}/{response.maxPlayers}";

        if (_roomId != response.roomId)
        {
            _roomId = response.roomId;
            _roomRefreshVersion++;
            _roomSessionVersion++;
            _chat.ChangeRoom(_roomId);
        }

        UpdateRoomMembers(response);
        _battle.EnterBattle(response.battleId);
        UpdateBattleControls();
    }

    public void SetRoomInfo(JoinRoomResponse response)
    {
        if (response == null)
            return;

        SetRoomInfo(new RoomDetailResponse
        {
            roomId = response.roomId,
            roomName = response.roomName,
            ownerId = response.ownerId,
            playerCount = response.playerCount,
            maxPlayers = response.maxPlayers,
            members = response.members
        });
        Refresh();
    }

    private void UpdateRoomMembers(RoomDetailResponse response)
    {
        RoomMemberResponse host = null;
        RoomMemberResponse guest = null;
        if (response.members != null)
        {
            foreach (var member in response.members)
            {
                if (member == null)
                    continue;
                if (member.accountId == response.ownerId)
                    host = member;
                else
                    guest = member;
            }
        }

        GetControl<Text>("HostName").text = host?.username ?? "—";
        GetControl<Text>("GuestName").text = guest?.username ?? "等待玩家加入";
        bool isHost = host != null && host.username == AuthSession.Username;
        _battle.SetRoomInfo(_roomId, host?.selectedCharacterId ?? 0,
            guest?.selectedCharacterId ?? 0, isHost);
        _characters.SetRoomInfo(_roomId, host, guest, isHost);
    }

    public void Refresh()
    {
        if (_roomId <= 0 || _battle == null || _battle.IsEnteringBattle)
            return;

        int roomId = _roomId;
        int version = ++_roomRefreshVersion;
        NetWorkMgr._httpAPI.Get<RoomDetailResponse>(
            $"/api/rooms/{roomId}",
            response =>
            {
                if (this == null || _roomId != roomId || _roomRefreshVersion != version)
                    return;

                SetRoomInfo(response);
            });
    }

    public void AddChatMessage(RoomChatNotification notification)
    {
        _chat?.AddChatMessage(notification);
    }

    protected override void ClickButton(string controlName)
    {
        if (_battle == null || _battle.IsBattleFlowActive)
            return;

        switch (controlName)
        {
            case "SendChatButton":
                _chat.SendChat();
                break;
            case "StartBattleButton":
                _battle.StartBattle();
                break;
            case "ExitRoomButton":
                LeaveRoom();
                break;
        }
    }

    protected override void DropdownValueChanged(string controlName, int value)
    {
        _characters?.Select(controlName, value);
    }

    private void LeaveRoom()
    {
        int roomId = _roomId;
        int version = _roomSessionVersion;
        NetWorkMgr._httpAPI.Post<LeaveRoomResponse>(
            $"/api/rooms/{roomId}/leave", null,
            response =>
            {
                if (this == null || _roomId != roomId || _roomSessionVersion != version)
                    return;

                UIMgr.Instance.HidePanel<RoomDetailPanel>();
                UIMgr.Instance.ShowPanel<RoomPanel>(E_UILayer.Middle);
            });
    }

    private void UpdateBattleControls()
    {
        if (_battle == null)
            return;

        GetControl<Button>("StartBattleButton").interactable =
            _battle.IsRoomHost && !_battle.IsBattleFlowActive;
        _characters.SetBattleActive(_battle.IsBattleFlowActive);
    }

    private void ShowChatSendError(string message)
    {
        UIMgr.Instance.ShowPanel<ToastPopup>(E_UILayer.System,
            panel => panel.SetContent("发送失败", message));
    }

    public override void HideMe(UnityAction callback = null)
    {
        ReleaseControllers();
        base.HideMe(callback);
    }

    private void OnDestroy()
    {
        ReleaseControllers();
    }

    private void ReleaseControllers()
    {
        _roomId = 0;
        _roomRefreshVersion++;
        _roomSessionVersion++;
        _chat?.Dispose();
        _characters?.Dispose();
        _battle?.Dispose();
        _chat = null;
        _characters = null;
        _battle = null;
    }
}
