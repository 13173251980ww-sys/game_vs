using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 管理房间成员、选角、聊天和开始战斗的界面流程。
/// </summary>
public class RoomDetailPanel : BasePanel
{
    #region 房间信息与操作
    private int _roomId;
    private int _roomRefreshVersion;

    private int _hostCharacterId;
    private int _guestCharacterId;

    public int RoomId => _roomId;

    private void OnEnable()
    {
        EventCenter.Instance.AddListener<int>(E_EventType.E_OwnedCharactersChanged, OnOwnedCharactersChanged);
    }

    private void OnDisable()
    {
        EventCenter.Instance.RemoveListener<int>(E_EventType.E_OwnedCharactersChanged, OnOwnedCharactersChanged);
    }

    private void OnOwnedCharactersChanged(int _)
    {
        if (_roomId > 0 && _myCharacterDropdown != null && !_isEnteringBattle)
            LoadOwnedCharacters(keepExistingOptions: true);
    }

    /// <summary>
    /// 根据服务端返回的信息更新房间界面。
    /// </summary>
    public void SetRoomInfo(RoomDetailResponse response)
    {
        if (response == null || _isEnteringBattle)
            return;

        GetControl<Text>("RoomName").text = response.roomName;
        GetControl<Text>("RoomInfo").text = $"房间号：{response.roomId}";
        GetControl<Text>("PlayerCount").text = $"玩家 {response.playerCount}/{response.maxPlayers}";

        var previousDropdown = _myCharacterDropdown;
        var localMember = UpdateRoomMembers(response);
        bool roomChanged = ChangeRoom(response.roomId);

        if (!_isSavingCharacter)
            _selectedCharacterId = localMember?.selectedCharacterId ?? 0;

        if (roomChanged || previousDropdown != _myCharacterDropdown)
            LoadOwnedCharacters();

        EnterBattle(response.battleId);
        UpdateBattleControls();
    }

    /// <summary>
    /// 根据服务端返回的信息更新房间界面。
    /// </summary>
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

        Refresh();
    }

    /// <summary>
    /// 更新房间成员数据及对应显示。
    /// </summary>
    private RoomMemberResponse UpdateRoomMembers(RoomDetailResponse response)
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

        _hostCharacterId = host?.selectedCharacterId??0;
        _guestCharacterId = guest?.selectedCharacterId??0;

        GetControl<Text>("HostName").text = host?.username ?? "—";
        GetControl<Text>("GuestName").text = guest?.username ?? "等待玩家加入";

        var hostDropdown = GetControl<Dropdown>("HostCharacterDropdown");
        var guestDropdown = GetControl<Dropdown>("GuestCharacterDropdown");

        hostDropdown.interactable = false;
        guestDropdown.interactable = false;
        guestDropdown.gameObject.SetActive(guest != null);

        _isRoomHost = host != null && host.username == AuthSession.Username;
        bool isGuest = guest != null && guest.username == AuthSession.Username;
        _myCharacterDropdown = _isRoomHost ? hostDropdown : isGuest ? guestDropdown : null;

        if (!_isRoomHost)
            ShowOtherMemberCharacter(hostDropdown, host?.selectedCharacterId ?? 0);
        if (!isGuest && guest != null)
            ShowOtherMemberCharacter(guestDropdown, guest.selectedCharacterId);

        return _isRoomHost ? host : isGuest ? guest : null;
    }

    /// <summary>
    /// 切换当前房间时重置房间界面状态。
    /// </summary>
    private bool ChangeRoom(int roomId)
    {
        if (_roomId == roomId)
            return false;

        _roomId = roomId;
        _isStartingBattle = false;
        _isSavingCharacter = false;
        _selectionRequestVersion++;
        _roomRefreshVersion++;
        _chatMessages.Clear();
        RenderChatMessages();
        RefreshChatHistory();

        return true;
    }

    /// <summary>
    /// 请求当前房间的最新详情。
    /// </summary>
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
        if (IsBattleFlowActive)
            return;

        switch (controlName)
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

    /// <summary>
    /// 发送离开房间请求。
    /// </summary>
    private void LeaveRoom()
    {
        NetWorkMgr._httpAPI.Post<LeaveRoomResponse>(
            $"/api/rooms/{_roomId}/leave",
            null,
            OnLeaveRoomSucceeded);
    }

    /// <summary>
    /// 离开房间成功后处理界面切换。
    /// </summary>
    private void OnLeaveRoomSucceeded(LeaveRoomResponse response)
    {
        if (this == null)
            return;

        UIMgr.Instance.HidePanel<RoomDetailPanel>();

        UIMgr.Instance.ShowPanel<RoomPanel>(E_UILayer.Middle);
    }
    #endregion

    #region 角色选择
    [SerializeField] private CharacterCatalog _characterCatalog;

    private Dropdown _myCharacterDropdown;
    private int _selectedCharacterId;
    private int _characterLoadVersion;
    private int _selectionRequestVersion;
    private bool _isSavingCharacter;
    private readonly List<int> _characterOptionIds = new();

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
        _myCharacterDropdown.interactable = !_isSavingCharacter && !IsBattleFlowActive && _characterOptionIds.Count > 1;
    }

    private void LoadOwnedCharacters(bool keepExistingOptions = false)
    {
        int version = ++_characterLoadVersion;
        if (!keepExistingOptions)
            _characterOptionIds.Clear();
        if (_myCharacterDropdown == null)
            return;

        int roomId = _roomId;
        if (!keepExistingOptions)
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

                    if (character == null || !character.canBattle || !addedIds.Add(item.characterId))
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
    #endregion

    #region 房间聊天
    private bool _isSendingChat;
    private int _chatHistoryVersion;
    private readonly SortedDictionary<long, RoomChatNotification> _chatMessages = new();

    /// <summary>
    /// 请求房间聊天历史并合并到消息列表。
    /// </summary>
    private void RefreshChatHistory()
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
                    TryStoreChatMessage(message);

                RenderChatMessages();
            });
    }

    /// <summary>
    /// 接收并展示一条房间聊天消息。
    /// </summary>
    public void AddChatMessage(RoomChatNotification notification)
    {
        if (TryStoreChatMessage(notification))
            RenderChatMessages();
    }

    /// <summary>
    /// 按消息 ID 保存属于当前房间的聊天记录。
    /// </summary>
    private bool TryStoreChatMessage(RoomChatNotification message)
    {
        if (message == null || message.roomId != _roomId || message.messageId <= 0)
            return false;

        _chatMessages[message.messageId] = message;
        return true;
    }

    /// <summary>
    /// 将已保存的聊天记录更新到界面。
    /// </summary>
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

    /// <summary>
    /// 校验聊天内容并通过 WebSocket 发送。
    /// </summary>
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
                throw new InvalidOperationException(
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
        catch (Exception exception)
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

    #endregion

    #region 开战与场景切换
    private static readonly HashSet<Guid> _enteredBattleIds = new();
    private bool _isRoomHost;
    private bool _isStartingBattle;
    private bool _isEnteringBattle;

    private bool IsBattleFlowActive => _isStartingBattle || _isEnteringBattle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEnteredBattles()
    {
        _enteredBattleIds.Clear();
    }

    internal static void MarkBattleEnded(Guid battleId)
    {
        _enteredBattleIds.Add(battleId);
    }

    /// <summary>
    /// 房主发起开始战斗请求。
    /// </summary>
    private void StartBattle()
    {
        if (!_isRoomHost || _roomId <= 0)
            return;

        int roomId = _roomId;
        // 发起开局期间锁定按钮，避免重复请求。
        _isStartingBattle = true;
        UpdateBattleControls();

        NetWorkMgr._httpAPI.Post<StartBattleResponse>(
            $"/api/rooms/{roomId}/battle/start",
            null,
            response => CompleteStartBattle(roomId, response),
            _ => CompleteStartBattle(roomId, null));
    }

    /// <summary>
    /// 处理开局请求结果并进入战斗流程。
    /// </summary>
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

        UpdateBattleControls();
    }

    private void UpdateBattleControls()
    {
        GetControl<Button>("StartBattleButton").interactable =
            _isRoomHost && !IsBattleFlowActive;
        UpdateMyCharacterDropdown();
    }

    /// <summary>
    /// 校验对局 ID 并启动战斗准备。
    /// </summary>
    private void EnterBattle(string battleId)
    {
        if (_isEnteringBattle || !isActiveAndEnabled ||
            !Guid.TryParse(battleId, out var id) || id == Guid.Empty ||
            !_enteredBattleIds.Add(id))
            return;

        _isEnteringBattle = true;
        
        BattleMgr.Instance.PrepareBattle(
            _roomId, id, _hostCharacterId, _guestCharacterId, _characterCatalog, _isRoomHost);
    }

    #endregion
}
