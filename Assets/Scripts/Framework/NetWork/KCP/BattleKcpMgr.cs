using System;
using kcp2k;
using UnityEngine;
using UnityEngine.Events;

public class BattleKcpMgr : BaseMgr<BattleKcpMgr>
{
    private BattleKcpMgr(){}
    
    public BackendAPI ForBackend(string host, ushort port)
    {
        return new BackendAPI(host, port);
    }

    public class BackendAPI
    {
        private readonly string _host;
        private readonly ushort _port;
        private KcpClient _client;

        public BackendAPI(string host, ushort port)
        {
            _host = host;
            _port = port;
        }
        
        public void Connect(UnityAction success = null,UnityAction<ArraySegment<byte>> onData = null)
        {
            if (_client != null)
                return;
            
            _client = new KcpClient(
                () => success?.Invoke(),
                (data, channel) => onData?.Invoke(data),
                OnDisconnected,
                (error, message) => Debug.LogError(message),
                new KcpConfig());

            MonoMgr.Instance.AddUpdateEvent(Tick);
            _client.Connect(_host, _port);
        }
        
        public void Send(byte[] bytes)
        {
            _client?.Send(new ArraySegment<byte>(bytes), KcpChannel.Reliable);
        }
        
        public void Disconnect()
        {
            _client?.Disconnect();
        }
        
        private void Tick()
        {
            _client?.Tick();
        }
        
        private void OnDisconnected()
        {
            MonoMgr.Instance.RemoveUpdateEvent(Tick);
            _client = null;
        }
    }
}
