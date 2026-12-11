using NativeWebSocket;
using System.Collections.Generic;
using UnityEngine.Events;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using System.Collections;

/// <summary>
/// WebSocket 管理器。
/// 创建后端连接对象，负责实时消息收发、心跳检测和断线重连。
/// </summary>
public class WebSocketMgr : BaseMgr<WebSocketMgr>
{
    private WebSocketMgr() { }
    
    public BackendAPI ForBackend(string url)
    {
        return new BackendAPI(url);
    }
    
    /// <summary>
    /// 管理一个后端 WebSocket 连接。
    /// </summary>
    public class BackendAPI
    {
        // WebSocket 服务端地址和当前连接
        private readonly string _url;
        private WebSocket _socket;
        
        // 最近发送心跳和收到心跳回复的时间
        private float _lastPingTime;
        private float _lastPongTime;
        private bool _heartbeatTimedOut;

        // 每 10 秒发送一次心跳，30 秒没有回复则判定超时
        private const float HeartbeatInterval = 10f;
        private const float HeartbeatTimeout = 30f;
        
        // 是否允许自动重连，以及当前重连任务和次数
        private bool _shouldReconnect;
        private Coroutine _reconnectCoroutine;
        private int _reconnectAttempts;

        // 重连间隔为 3 秒，最多尝试 5 次
        private const float ReconnectInterval = 3f;
        private const int MaxReconnectAttempts = 5;
        
        public BackendAPI(string url)
        {
            _url = url;
        }
        
        /// <summary>
        /// 连接 WebSocket 服务端，并注册连接、消息、错误和关闭回调。
        /// </summary>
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
            
            // 连接时携带登录令牌，供服务端识别用户身份
            var headers = new Dictionary<string, string>
            {
                { "Authorization", $"Bearer {AuthSession.AccessToken}" }
            };
            
            // 将 Tick 注册到 MonoMgr，用于分发消息和检测心跳
            MonoMgr.Instance.RemoveUpdateEvent(Tick);
            MonoMgr.Instance.AddUpdateEvent(Tick);
            
            _socket = new WebSocket(_url, headers);
            
            _socket.OnMessage += OnMessageReceived;
            
            // 连接成功后重置重连次数和心跳计时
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
            
            // 连接关闭后，根据是否允许重连决定后续处理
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
        
        /// <summary>
        /// 将消息类型和业务数据封装为 JSON，通过 WebSocket 发送。
        /// 连接不可用时抛出异常，由调用方处理。
        /// </summary>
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
                payload = payload
            };

            await socket.SendText(JsonUtility.ToJson(message));
        }

        /// <summary>
        /// 接收服务端消息，根据消息类型解析业务数据并分发处理。
        /// </summary>
        private void OnMessageReceived(byte[] bytes)
        {
            string json = Encoding.UTF8.GetString(bytes);

            var message =
                JsonUtility.FromJson<WebSocketMessage<object>>(json);

            if (message == null)
                return;

            // 先读取消息类型，再按类型反序列化对应的 payload
            switch (message.type)
            {
                // 收到心跳回复，更新最近一次收到回复的时间
                case "system.pong":
                    _lastPongTime = Time.realtimeSinceStartup;
                    Debug.Log("收到服务端心跳回复");
                    break;
                // 收到好友申请，显示提示；申请面板存在时刷新列表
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
                // 对方同意好友申请，刷新好友列表并显示提示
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
                // 收到战斗结束通知，处理返回房间和房间界面刷新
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
                // 房间成员发生变化时，刷新当前房间界面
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
                // 收到房间聊天消息，交给房间面板展示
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
                // 收到服务端返回的聊天发送错误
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
        
        /// <summary>
        /// 向服务端发送应用层心跳消息 system.ping。
        /// </summary>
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
        
        /// <summary>
        /// 每帧分发 WebSocket 消息，并检查心跳发送和超时状态。
        /// </summary>
        private void Tick()
        {
            if (_socket == null)
                return;
            
            // 分发 NativeWebSocket 接收到的消息和连接事件
            _socket.DispatchMessageQueue();

            if (_socket.State != WebSocketState.Open || _heartbeatTimedOut)
                return;

            float now = Time.realtimeSinceStartup;
            
            // 长时间未收到 pong 时标记超时并终止连接
            if (now - _lastPongTime >= HeartbeatTimeout)
            {
                _heartbeatTimedOut = true;

                Debug.LogWarning("心跳超时，终止连接");
                
                _socket.CancelConnection();
                return;
            }

            // 到达心跳间隔时发送一次 ping
            if (now - _lastPingTime >= HeartbeatInterval)
            {
                _lastPingTime = now;
                _ = SendHeartbeatAsync();
            }
        }
        
        /// <summary>
        /// 检查重连条件，并启动延迟重连协程。
        /// </summary>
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
        
        /// <summary>
        /// 等待重连间隔后，再次检查登录和连接状态并尝试连接。
        /// </summary>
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
        
        /// <summary>
        /// 主动关闭 WebSocket，停止重连任务并移除 Tick 回调。
        /// </summary>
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
