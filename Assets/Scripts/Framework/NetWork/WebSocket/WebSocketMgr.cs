using NativeWebSocket;
using System.Collections.Generic;
using UnityEngine.Events;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using System.Collections;

public class WebSocketMgr : BaseMgr<WebSocketMgr>
{
    private WebSocketMgr() { }
    
    public BackendAPI ForBackend(string url)
    {
        return new BackendAPI(url);
    }
    
    public class BackendAPI
    {
        private readonly string _url;
        private WebSocket _socket;
        private float _lastPingTime;
        private float _lastPongTime;
        private bool _heartbeatTimedOut;

        private const float HeartbeatInterval = 10f;
        private const float HeartbeatTimeout = 30f;
        
        private bool _shouldReconnect;
        
        private Coroutine _reconnectCoroutine;
        
        private int _reconnectAttempts;

        private const float ReconnectInterval = 3f;
        private const int MaxReconnectAttempts = 5;
        
        public BackendAPI(string url)
        {
            _url = url;
        }
        
        public void Connect(
            UnityAction success = null,
            UnityAction<string> fail = null)
        {
            if (string.IsNullOrWhiteSpace(AuthSession.AccessToken))
            {
                fail?.Invoke("请先登录");
                return;
            }

            _shouldReconnect = true;
            
            // 避免重复建立连接
            if (_socket != null && _socket.State != WebSocketState.Closed)
                return;
            
            var headers = new Dictionary<string, string>
            {
                { "Authorization", $"Bearer {AuthSession.AccessToken}" }
            };
            
            MonoMgr.Instance.RemoveUpdateEvent(Tick);
            MonoMgr.Instance.AddUpdateEvent(Tick);
            
            _socket = new WebSocket(_url, headers);
            
            _socket.OnMessage += OnMessageReceived;
            
            _socket.OnOpen += () =>
            {
                _reconnectAttempts = 0;
                
                if (_reconnectCoroutine != null)
                {
                    MonoMgr.Instance.StopCoroutine(_reconnectCoroutine);
                    _reconnectCoroutine = null;
                }
                
                _heartbeatTimedOut = false;
                _lastPingTime = Time.realtimeSinceStartup;
                _lastPongTime = Time.realtimeSinceStartup;
                
                UIMgr.Instance.ShowPanel<ToastPopup>(
                    E_UILayer.System,
                    panel =>
                    {
                        panel.SetContent("连接成功", "已连接服务器");
                    });
                success?.Invoke();
                BattleMgr.Instance.CheckBattleAfterReconnect();
            };
            
            _socket.OnError += error =>
            {
                if (!_shouldReconnect)
                    return;
                
                UIMgr.Instance.ShowPanel<ToastPopup>(
                    E_UILayer.System,
                    panel =>
                    {
                        panel.SetContent("连接失败", error);
                    });
                fail?.Invoke(error);
            };
            
            _socket.OnClose += code =>
            {
                Debug.LogWarning($"WebSocket 已断开，关闭代码：{code}");

                MonoMgr.Instance.RemoveUpdateEvent(Tick);
                
                if (!_shouldReconnect)
                    return;

                string message = _heartbeatTimedOut
                    ? "服务器长时间未响应，请检查网络"
                    : $"关闭代码：{code}";

                UIMgr.Instance.ShowPanel<ToastPopup>(
                    E_UILayer.System,
                    panel =>
                    {
                        Debug.Log("断线提示弹窗已加载");

                        panel.SetContent("连接已断开", message);
                    });
                
                StartReconnect();
            };
            
            _ = _socket.Connect();
        }
        
        public async Task SendAsync<T>(string type, T payload)
        {
            var socket = _socket;

            if (socket == null || socket.State != WebSocketState.Open ||
                _heartbeatTimedOut || !_shouldReconnect)
            {
                throw new System.InvalidOperationException(
                    "连接已断开，请稍后重试");
            }

            var message = new WebSocketMessage<T>
            {
                type = type,
                requestId = System.Guid.NewGuid().ToString("N"),
                payload = payload
            };

            await socket.SendText(JsonUtility.ToJson(message));
        }

        private void OnMessageReceived(byte[] bytes)
        {
            string json = Encoding.UTF8.GetString(bytes);

            var message =
                JsonUtility.FromJson<WebSocketMessage<object>>(json);

            if (message == null)
                return;

            switch (message.type)
            {
                case "system.pong":
                    _lastPongTime = Time.realtimeSinceStartup;
                    Debug.Log("收到服务端心跳回复");
                    break;
                case "friend.request.received":
                {
                    var notificationMessage =
                        JsonUtility.FromJson<
                            WebSocketMessage<FriendRequestNotification>>(json);

                    var notification = notificationMessage?.payload;

                    if (notification == null)
                        return;

                    UIMgr.Instance.ShowPanel<ToastPopup>(
                        E_UILayer.System,
                        panel =>
                        {
                            panel.SetContent(
                                "新的好友申请",
                                $"{notification.senderUsername} 请求添加你为好友");
                        });
                    
                    var requestPopup = UIMgr.Instance.GetPanel<FriendRequestPopup>();

                    if (requestPopup != null)
                    {
                        requestPopup.Refresh();
                    }

                    break;
                }
                case "friend.request.accepted":
                {
                    var notificationMessage =
                        JsonUtility.FromJson<
                            WebSocketMessage<FriendRequestAcceptedNotification>>(json);

                    var notification = notificationMessage?.payload;

                    if (notification == null)
                        break;
                    
                    UIMgr.Instance.GetPanel<FriendPanel>()?.Refresh();

                    UIMgr.Instance.ShowPanel<ToastPopup>(
                        E_UILayer.System,
                        panel =>
                        {
                            panel.SetContent(
                                "好友申请已通过",
                                $"{notification.friendUsername} 已同意你的好友申请");
                        });

                    break;
                }
                case "battle.ended":
                {
                    var notification = JsonUtility.FromJson<WebSocketMessage<BattleEndedNotification>>(json)?.payload;
                    if (notification == null ||
                        !System.Guid.TryParse(notification.battleId, out var battleId) ||
                        battleId == System.Guid.Empty)
                        break;

                    RoomDetailPanel.MarkBattleEnded(battleId);
                    BattleMgr.Instance.ReturnToRoom(notification.roomId, battleId);

                    var panel = UIMgr.Instance.GetPanel<RoomDetailPanel>();
                    if (panel != null && panel.RoomId == notification.roomId)
                        panel.Refresh();
                    break;
                }
                case "room.members.changed":
                {
                    var notificationMessage =
                        JsonUtility.FromJson<
                            WebSocketMessage<RoomMembersChangedNotification>>(json);

                    var notification = notificationMessage?.payload;

                    if (notification == null)
                        break;

                    var panel = UIMgr.Instance.GetPanel<RoomDetailPanel>();

                    if (panel != null &&
                        panel.gameObject.activeInHierarchy &&
                        panel.RoomId == notification.roomId)
                    {
                        panel.Refresh();
                    }

                    break;
                }
                case "room.chat.received":
                {
                    var chatMessage =
                        JsonUtility.FromJson<
                            WebSocketMessage<RoomChatNotification>>(json);

                    var notification = chatMessage?.payload;

                    if (notification == null)
                        return;

                    UIMgr.Instance.GetPanel<RoomDetailPanel>()
                        ?.AddChatMessage(notification);

                    Debug.Log(
                        $"房间 {notification.roomId}：" +
                        $"{notification.senderUsername}：{notification.content}");

                    break;
                }
                case "room.chat.error":
                {
                    var errorMessage =
                        JsonUtility.FromJson<WebSocketMessage<string>>(json);

                    if (string.IsNullOrWhiteSpace(errorMessage?.payload))
                        return;

                    UIMgr.Instance.ShowPanel<ToastPopup>(
                        E_UILayer.System,
                        panel =>
                        {
                            panel.SetContent("消息发送失败", errorMessage.payload);
                        });

                    break;
                }
            }
        }
        
        private async Task SendHeartbeatAsync()
        {
            try
            {
                var message = new WebSocketMessage<object>
                {
                    type = "system.ping"
                };

                string json = JsonUtility.ToJson(message);

                await _socket.SendText(json);

                Debug.Log("已发送心跳");
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"心跳发送失败：{exception.Message}");
            }
        }
        
        private void Tick()
        {
            if (_socket == null)
                return;
            
            _socket.DispatchMessageQueue();

            if (_socket.State != WebSocketState.Open || _heartbeatTimedOut)
                return;

            float now = Time.realtimeSinceStartup;
            
            if (now - _lastPongTime >= HeartbeatTimeout)
            {
                _heartbeatTimedOut = true;

                Debug.LogWarning("心跳超时，终止连接");
                
                _socket.CancelConnection();
                return;
            }

            if (now - _lastPingTime >= HeartbeatInterval)
            {
                _lastPingTime = now;
                _ = SendHeartbeatAsync();
            }
        }
        
        private void StartReconnect()
        {
            // 主动退出时不重连，也不重复启动协程。
            if (!_shouldReconnect || _reconnectCoroutine != null)
                return;

            if (_reconnectAttempts >= MaxReconnectAttempts)
            {
                UIMgr.Instance.ShowPanel<ToastPopup>(
                    E_UILayer.System,
                    panel =>
                    {
                        panel.SetContent("连接失败", "已达到最大连接次数，请重新登录");
                    });
                return;
            }

            _reconnectCoroutine =
                MonoMgr.Instance.StartCoroutine(ReconnectAfterDelay());
        }
        
        private IEnumerator ReconnectAfterDelay()
        {
            // 使用真实时间，游戏暂停时也可以等待重连。
            yield return new WaitForSecondsRealtime(ReconnectInterval);

            // 等待结束，清除当前任务引用。
            _reconnectCoroutine = null;

            // 等待期间可能已经退出登录。
            if (!_shouldReconnect ||
                string.IsNullOrWhiteSpace(AuthSession.AccessToken))
            {
                yield break;
            }

            // 已经连接成功或正在连接时，不再发起连接。
            if (_socket != null &&
                _socket.State != WebSocketState.Closed)
            {
                yield break;
            }

            _reconnectAttempts++;

            UIMgr.Instance.ShowPanel<ToastPopup>(
                E_UILayer.System,
                panel =>
                {
                    panel.SetContent("重连", $"正在进行第 {_reconnectAttempts}/{MaxReconnectAttempts} 次重连");
                });
            
            Connect();
        }
        
        public async Task DisconnectAsync()
        {
            _shouldReconnect = false;

            if (_reconnectCoroutine != null)
            {
                MonoMgr.Instance.StopCoroutine(_reconnectCoroutine);
                _reconnectCoroutine = null;
            }

            MonoMgr.Instance.RemoveUpdateEvent(Tick);

            _reconnectAttempts = 0;

            var socket = _socket;

            if (socket == null)
                return;

            try
            {
                if (socket.State == WebSocketState.Open)
                {
                    var closeTask = socket.Close();

                    // 最多等待 3 秒完成关闭握手
                    if (await Task.WhenAny(closeTask, Task.Delay(3000)) != closeTask)
                    {
                        socket.CancelConnection();
                    }
                    else
                    {
                        await closeTask;
                    }
                }
                else
                {
                    // 包括仍在连接中的情况。
                    socket.CancelConnection();
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"关闭连接时发生异常：{exception.Message}");
                socket.CancelConnection();
            }
        }
    }
}
