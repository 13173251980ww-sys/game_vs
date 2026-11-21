using NativeWebSocket;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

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
            
            // 避免重复建立连接
            if (_socket != null && _socket.State != WebSocketState.Closed)
                return;
            
            var headers = new Dictionary<string, string>
            {
                { "Authorization", $"Bearer {AuthSession.AccessToken}" }
            };
            
            _socket = new WebSocket(_url, headers);
            
            _socket.OnOpen += () =>
            {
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
                UIMgr.Instance.ShowPanel<ToastPopup>(
                    E_UILayer.System,
                    panel =>
                    {
                        panel.SetContent("连接已断开", $"关闭代码：{code}");
                    });
            };
            
            _ = _socket.Connect();
        }
    }
}