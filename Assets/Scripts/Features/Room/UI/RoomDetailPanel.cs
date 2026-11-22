using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RoomDetailPanel : BasePanel
{
    private int _roomId;
    private bool _isStartingBattle;
    private bool _isSendingChat;
    private int _chatHistoryVersion;
    private readonly SortedDictionary<long, RoomChatNotification> _chatMessages = new ();
    
    public int RoomId => _roomId;

    public void SetRoomInfo(RoomDetailResponse response)
    {
        SetRoomId(response.roomId);

        GetControl<Text>("RoomName").text = response.roomName;
        GetControl<Text>("RoomInfo").text = $"房间号：{response.roomId}";
        GetControl<Text>("PlayerCount").text =
            $"玩家 {response.playerCount}/{response.maxPlayers}";
        
        string hostName = "—";
        string guestName = "等待玩家加入";

        if (response.members != null)
        {
            foreach (var member in response.members)
            {
                if (member.accountId == response.ownerId)
                    hostName = member.username;
                else
                    guestName = member.username;
            }
        }

        GetControl<Text>("HostName").text = hostName;
        GetControl<Text>("GuestName").text = guestName;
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
    }
    
    public void SetRoomId(int roomId)
    {
        if (_roomId == roomId)
            return;

        _roomId = roomId;
        _chatHistoryVersion++;
        _chatMessages.Clear();
        RenderChatMessages();
        RefreshChatHistory();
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
        if (_roomId <= 0)
            return;

        int roomId = _roomId;

        NetWorkMgr._httpAPI.Get<RoomDetailResponse>(
            $"/api/rooms/{roomId}",
            response =>
            {
                if (this == null || _roomId != roomId)
                    return;

                SetRoomInfo(response);
            });
    }
    
    protected override void ClickButton(string controlName)
    {
        if (_isStartingBattle)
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
        _isStartingBattle = true;
        GetControl<Button>("StartBattleButton").interactable = false;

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
}
