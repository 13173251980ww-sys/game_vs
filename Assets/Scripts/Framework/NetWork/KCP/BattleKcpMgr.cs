using System;
using kcp2k;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 战斗 KCP 管理器。
/// 为指定的战斗服务地址创建 KCP 客户端接口。
/// </summary>
public class BattleKcpMgr : BaseMgr<BattleKcpMgr>
{
    private BattleKcpMgr(){}
    
    /// <summary>
    /// 根据服务端主机地址和端口创建接口对象。
    /// </summary>
    public BackendAPI ForBackend(string host, ushort port)
    {
        return new BackendAPI(host, port);
    }
    
    /// <summary>
    /// 管理一个战斗服务的 KCP 客户端连接。
    /// </summary>
    public class BackendAPI
    {
        // 战斗服务地址和端口
        private readonly string _host;
        private readonly ushort _port;
        
        // 当前 KCP 客户端
        private KcpClient _client;
        
        public BackendAPI(string host, ushort port)
        {
            _host = host;
            _port = port;
        }
        
        /// <summary>
        /// 创建 KCP 客户端并连接战斗服务。
        /// </summary>
        /// <param name="success">连接成功后的回调</param>
        /// <param name="onData">收到服务端数据时的回调</param>
        public void Connect(UnityAction success = null,UnityAction<ArraySegment<byte>> onData = null)
        {
            // 已有客户端时，不重复创建
            if (_client != null)
                return;
            
            // 创建客户端并注册连接、数据、断开和错误回调
            _client = new KcpClient(
                () => success?.Invoke(),
                (data, channel) => onData?.Invoke(data),
                OnDisconnected,
                (error, message) => Debug.LogError(message),
                new KcpConfig());
            
            // 通过 MonoMgr 每帧驱动 KCP 的收发和连接处理
            MonoMgr.Instance.AddUpdateEvent(Tick);
            
            // 发起到战斗服务的连接
            _client.Connect(_host, _port);
        }
        
        /// <summary>
        /// 通过 KCP 可靠通道发送字节数据。
        /// 调用方负责在发送前完成消息序列化。
        /// </summary>
        public void Send(byte[] bytes)
        {
            _client?.Send(new ArraySegment<byte>(bytes), KcpChannel.Reliable);
        }
        
        /// <summary>
        /// 请求断开当前 KCP 连接。
        /// </summary>
        public void Disconnect()
        {
            _client?.Disconnect();
        }
        
        /// <summary>
        /// 驱动 KCP 客户端处理网络数据和连接状态。
        /// </summary>
        private void Tick()
        {
            _client?.Tick();
        }
        
        /// <summary>
        /// 连接断开后移除帧更新回调，并清除客户端引用。
        /// </summary>
        private void OnDisconnected()
        {
            MonoMgr.Instance.RemoveUpdateEvent(Tick);
            _client = null;
        }
    }
}
