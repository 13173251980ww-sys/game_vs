using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RoomDetailPanel : BasePanel
{
    private static readonly HashSet<Guid> _enteredBattleIds = new();
    
    [SerializeField] private CharacterCatalog _characterCatalog;
    
    private int _roomId;
    private bool _isStartingBattle;
    private bool _isEnteringBattle;
    private bool _isRoomHost;
    private bool _isSendingChat;
    private int _chatHistoryVersion;
    private readonly SortedDictionary<long, RoomChatNotification> _chatMessages = new ();
    private Dropdown _myCharacterDropdown;
    private int _selectedCharacterId;
    private int _characterLoadVersion;
    private int _roomRefreshVersion;
    private int _selectionRequestVersion;
    private bool _isSavingCharacter;
    
    public int RoomId => _roomId;
    
    private readonly List<int> _characterOptionIds = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEnteredBattles()
    {
        _enteredBattleIds.Clear();
    }

    public void SetRoomInfo(RoomDetailResponse response)
    {
        if (response == null || _isEnteringBattle)
            return;

        GetControl<Text>("RoomName").text = response.roomName;
        GetControl<Text>("RoomInfo").text = $"房间号：{response.roomId}";
        GetControl<Text>("PlayerCount").text =
            $"玩家 {response.playerCount}/{response.maxPlayers}";
        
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
        
        var hostDropdown = GetControl<Dropdown>("HostCharacterDropdown");
        var guestDropdown = GetControl<Dropdown>("GuestCharacterDropdown");
        
        hostDropdown.interactable = false;
        guestDropdown.interactable = false;
        guestDropdown.gameObject.SetActive(guest != null);

        var previousDropdown = _myCharacterDropdown;
        bool isHost = host != null && host.username == AuthSession.Username;
        bool isGuest = guest != null && guest.username == AuthSession.Username;
        _myCharacterDropdown = isHost ? hostDropdown : isGuest ? guestDropdown : null;

        if (!isHost)
            ShowOtherMemberCharacter(hostDropdown, host?.selectedCharacterId ?? 0);
        if (!isGuest && guest != null)
            ShowOtherMemberCharacter(guestDropdown, guest.selectedCharacterId);
        
        bool roomChanged = _roomId != response.roomId;
        bool dropdownChanged = previousDropdown != _myCharacterDropdown;
        SetRoomId(response.roomId);
        _isRoomHost = isHost;

        EnterBattle(response.battleId);
        UpdateStartBattleButton();

        if (!_isSavingCharacter)
            _selectedCharacterId = (isHost ? host : isGuest ? guest : null)?.selectedCharacterId ?? 0;
        
        if (!roomChanged && dropdownChanged)
        {
            LoadOwnedCharacters();
        }
        UpdateMyCharacterDropdown();
    }

    private void ShowOtherMemberCharacter(Dropdown dropdown, int characterId)
    {
        string label = characterId > 0
            ? _characterCatalog.FindById(characterId)?.displayName ?? $"角色 {characterId}"
            : "未选择角色";
        if (dropdown.options.Count == 1 && dropdown.options[0].text == label)
            return;
        dropdown.ClearOptions();
        dropdown.AddOptions(new List<string> { label });
    }
    
    public void SetRoomInfo(JoinRoomResponse response)
    {
        SetRoomInfo(new RoomDetailResponse
        {
            roomId = response.roomId,
            roomName = response.roomName,
            ownerId = response.ownerId,
            playerCount = response.playerCount,
            maxPlayers = response.maxPlayers,
            members = response.members
        });
        // 加入响应返回到面板打开期间，也可能有成员换角。
        Refresh();
    }
    
    public void SetRoomId(int roomId)
    {
        if (_roomId == roomId)
            return;

        _roomId = roomId;
        _isStartingBattle = false;
        _selectedCharacterId = 0;
        _isSavingCharacter = false;
        _selectionRequestVersion++;
        _roomRefreshVersion++;
        _chatHistoryVersion++;
        _chatMessages.Clear();
        RenderChatMessages();
        RefreshChatHistory();
        
        LoadOwnedCharacters(); 
    }

    public void RefreshChatHistory()
    {
        if (_roomId <= 0)
            return;

        int roomId = _roomId;
        int version = ++_chatHistoryVersion;

        NetWorkMgr._httpAPI.Get<RoomChatHistoryResponse>(
            $"/api/rooms/{roomId}/messages",
            response =>
            {
                if (this == null || _roomId != roomId ||
                    _chatHistoryVersion != version || response?.messages == null)
                    return;

                foreach (var message in response.messages)
                {
                    if (message == null || message.roomId != roomId ||
                        message.messageId <= 0)
                        continue;

                    _chatMessages[message.messageId] = message;
                }

                RenderChatMessages();
            });
    }

    public void AddChatMessage(RoomChatNotification notification)
    {
        if (notification == null || notification.roomId != _roomId ||
            notification.messageId <= 0)
            return;

        _chatMessages[notification.messageId] = notification;
        RenderChatMessages();
    }

    private void RenderChatMessages()
    {
        var text = GetControl<Text>("ChatMessages");
        var scroll = GetControl<ScrollRect>("ChatHistory");
        if (text == null || scroll == null || scroll.content == null)
            return;

        var lines = new List<string>(_chatMessages.Count);
        foreach (var message in _chatMessages.Values)
            lines.Add($"{message.senderUsername}：{message.content}");

        text.supportRichText = false;
        text.text = lines.Count == 0 ? "暂无消息" : string.Join("\n\n", lines);

        Canvas.ForceUpdateCanvases();
        text.rectTransform.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical, text.preferredHeight);
        Canvas.ForceUpdateCanvases();

        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 0f;
    }
    
    public void Refresh()
    {
        if (_roomId <= 0 || _isEnteringBattle)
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
    
    protected override void ClickButton(string controlName)
    {
        if (_isStartingBattle || _isEnteringBattle)
            return;

        switch(controlName)
        {
            case "SendChatButton":
                SendChat();
                break;

            case "StartBattleButton":
                StartBattle();
                break;

            case "ExitRoomButton":
                LeaveRoom();
                break;
        }
    }
    
    private async void SendChat()
    {
        if (_isSendingChat || _roomId <= 0)
            return;

        var input = GetControl<InputField>("ChatInput");
        if (input == null)
            return;

        string originalText = input.text;
        string content = originalText.Trim();
        if (content.Length == 0)
            return;

        if (content.Length > 200)
        {
            ShowChatSendError("消息最多为 200 个字符");
            return;
        }

        _isSendingChat = true;
        int roomId = _roomId;

        try
        {
            if (NetWorkMgr._wsAPI == null)
                throw new System.InvalidOperationException(
                    "连接尚未就绪，请稍后重试");

            await NetWorkMgr._wsAPI.SendAsync(
                "room.chat.send",
                new SendRoomChatRequest
                {
                    roomId = roomId,
                    content = content
                });
            
            if (this != null && _roomId == roomId &&
                input != null && input.text == originalText)
            {
                input.text = "";
            }
        }
        catch (System.Exception exception)
        {
            if (this != null && _roomId == roomId)
                ShowChatSendError(exception.Message);
        }
        finally
        {
            if (this != null)
                _isSendingChat = false;
        }
    }

    private void ShowChatSendError(string message)
    {
        UIMgr.Instance.ShowPanel<ToastPopup>(
            E_UILayer.System,
            panel => panel.SetContent("发送失败", message));
    }

    private void StartBattle()
    {
        if (!_isRoomHost || _roomId <= 0)
            return;

        int roomId = _roomId;
        _isStartingBattle = true;
        UpdateStartBattleButton();
        UpdateMyCharacterDropdown();

        NetWorkMgr._httpAPI.Post<StartBattleResponse>(
            $"/api/rooms/{roomId}/battle/start",
            null,
            response => CompleteStartBattle(roomId, response),
            _ => CompleteStartBattle(roomId, null));
    }

    private void CompleteStartBattle(int roomId, StartBattleResponse response)
    {
        if (this == null || !isActiveAndEnabled || _roomId != roomId || !_isStartingBattle)
            return;

        _isStartingBattle = false;
        if (response?.roomId == roomId)
        {
            EnterBattle(response.battleId);
            if (!_isEnteringBattle)
                Refresh();
        }

        UpdateStartBattleButton();
        UpdateMyCharacterDropdown();
    }

    private void UpdateStartBattleButton()
    {
        GetControl<Button>("StartBattleButton").interactable =
            _isRoomHost && !_isStartingBattle && !_isEnteringBattle;
    }

    private void EnterBattle(string battleId)
    {
        if (_isEnteringBattle || !isActiveAndEnabled ||
            !Guid.TryParse(battleId, out var id) || id == Guid.Empty ||
            !_enteredBattleIds.Add(id))
            return;

        _isEnteringBattle = true;
        Debug.Log($"进入战斗，BattleId：{id}");

        SceneMgr.Instance.LoadSceneAsync("BattleScene", () =>
        {
            UIMgr.Instance.HidePanel<MainPanel>();
            UIMgr.Instance.HidePanel<RoomPanel>();
            UIMgr.Instance.HidePanel<RoomDetailPanel>();
        });
    }

    private void LeaveRoom()
    {
        NetWorkMgr._httpAPI.Post<LeaveRoomResponse>(
            $"/api/rooms/{_roomId}/leave",
            null,
            OnLeaveRoomSucceeded);
    }

    private void OnLeaveRoomSucceeded(LeaveRoomResponse response)
    {
        if (this == null)
            return;

        UIMgr.Instance.HidePanel<RoomDetailPanel>();
        
        UIMgr.Instance.ShowPanel<RoomPanel>(E_UILayer.Middle);
    }
    
    protected override void DropdownValueChanged(string controlName, int value)
    {
        if (_myCharacterDropdown == null || controlName != _myCharacterDropdown.name ||
            !_myCharacterDropdown.interactable || value < 0 || value >= _characterOptionIds.Count)
            return;

        int characterId = _characterOptionIds[value];
        if (characterId == 0 || characterId == _selectedCharacterId)
        {
            UpdateMyCharacterDropdown();
            return;
        }

        int roomId = _roomId;
        int version = ++_selectionRequestVersion;
        _isSavingCharacter = true;
        _myCharacterDropdown.interactable = false;
        NetWorkMgr._httpAPI.Put<RoomMemberResponse>(
            $"/api/rooms/{roomId}/character",
            new SelectCharacterRequest { characterId = characterId },
            response => CompleteCharacterSelection(roomId, version, response),
            _ => CompleteCharacterSelection(roomId, version, null));
    }

    private void CompleteCharacterSelection(int roomId, int version, RoomMemberResponse response)
    {
        if (this == null || _roomId != roomId || _selectionRequestVersion != version)
            return;

        _isSavingCharacter = false;
        if (response != null)
            _selectedCharacterId = response.selectedCharacterId;

        UpdateMyCharacterDropdown();
        if (response != null)
            Refresh();
    }

    private void UpdateMyCharacterDropdown()
    {
        if (_myCharacterDropdown == null)
            return;

        int selectedIndex = _characterOptionIds.IndexOf(_selectedCharacterId);
        _myCharacterDropdown.SetValueWithoutNotify(Mathf.Max(0, selectedIndex));
        _myCharacterDropdown.RefreshShownValue();
        _myCharacterDropdown.interactable = !_isSavingCharacter && !_isStartingBattle &&
            !_isEnteringBattle && _characterOptionIds.Count > 1;
    }

    private void LoadOwnedCharacters()
    {
        int version = ++_characterLoadVersion;
        _characterOptionIds.Clear();
        if (_myCharacterDropdown == null)
            return;

        int roomId = _roomId;
        _myCharacterDropdown.interactable = false;

        NetWorkMgr._httpAPI.Get<OwnedCharactersResponse>(
            "/api/characters/owned",
            response =>
            {
                if (this == null || _roomId != roomId ||
                    version != _characterLoadVersion ||
                    _myCharacterDropdown == null ||
                    response?.characters == null)
                {
                    return;
                }

                var options = new List<string> { "请选择角色" };
                var addedIds = new HashSet<int>();

                _characterOptionIds.Clear();
                _characterOptionIds.Add(0); 

                foreach (var item in response.characters)
                {
                    if (item == null || item.quantity <= 0)
                        continue;

                    var character = _characterCatalog.FindById(item.characterId);

                    if (character == null || !character.canBattle)
                        continue;
                    
                    if (!addedIds.Add(item.characterId))
                        continue;

                    options.Add(character.displayName);
                    _characterOptionIds.Add(item.characterId);
                }

                if (options.Count == 1)
                    options[0] = "暂无可出战角色";

                _myCharacterDropdown.ClearOptions();
                _myCharacterDropdown.AddOptions(options);
                UpdateMyCharacterDropdown();
            });
    }
}
