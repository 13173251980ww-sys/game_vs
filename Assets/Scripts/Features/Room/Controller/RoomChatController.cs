using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class RoomChatController : IDisposable
{
    private readonly Text _messagesText;
    private readonly ScrollRect _scroll;
    private readonly InputField _input;
    private readonly Action<string> _showError;
    private int _roomId;
    private int _sendVersion;
    private bool _disposed;
    private bool _isSendingChat;
    private int _chatHistoryVersion;
    private readonly SortedDictionary<long, RoomChatNotification> _chatMessages = new();
    
    public RoomChatController(Text messagesText, ScrollRect scroll,
        InputField input, Action<string> showError)
    {
        _messagesText = messagesText;
        _scroll = scroll;
        _input = input;
        _showError = showError;
    }

    public void ChangeRoom(int roomId)
    {
        if (_disposed || _roomId == roomId)
            return;

        _roomId = roomId;
        _chatHistoryVersion++;
        _sendVersion++;
        _isSendingChat = false;
        _chatMessages.Clear();
        RenderChatMessages();
        RefreshChatHistory();
    }

    public void Dispose()
    {
        _disposed = true;
        _chatHistoryVersion++;
        _sendVersion++;
        _chatMessages.Clear();
    }

    private void RefreshChatHistory()
    {
        if (_disposed || _roomId <= 0)
            return;

        int roomId = _roomId;
        int version = ++_chatHistoryVersion;

        NetWorkMgr._httpAPI.Get<RoomChatHistoryResponse>(
            $"/api/rooms/{roomId}/messages",
            response =>
            {
                if (_disposed || _roomId != roomId ||
                    _chatHistoryVersion != version || response?.messages == null)
                    return;

                foreach (var message in response.messages)
                    TryStoreChatMessage(message);

                RenderChatMessages();
            });
    }

    public void AddChatMessage(RoomChatNotification notification)
    {
        if (!_disposed && TryStoreChatMessage(notification))
            RenderChatMessages();
    }

    private bool TryStoreChatMessage(RoomChatNotification message)
    {
        if (message == null || message.roomId != _roomId || message.messageId <= 0)
            return false;

        _chatMessages[message.messageId] = message;
        return true;
    }

    private void RenderChatMessages()
    {
        var text = _messagesText;
        var scroll = _scroll;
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

    public async void SendChat()
    {
        if (_disposed || _isSendingChat || _roomId <= 0)
            return;

        var input = _input;
        if (input == null)
            return;

        string originalText = input.text;
        string content = originalText.Trim();
        if (content.Length == 0)
            return;

        if (content.Length > 200)
        {
            _showError?.Invoke("消息最多为 200 个字符");
            return;
        }

        _isSendingChat = true;
        int roomId = _roomId;
        int version = ++_sendVersion;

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

            if (!_disposed && _roomId == roomId && _sendVersion == version &&
                input != null && input.text == originalText)
            {
                input.text = "";
            }
        }
        catch (Exception exception)
        {
            if (!_disposed && _roomId == roomId && _sendVersion == version)
                _showError?.Invoke(exception.Message);
        }
        finally
        {
            if (!_disposed && _sendVersion == version)
                _isSendingChat = false;
        }
    }
}
