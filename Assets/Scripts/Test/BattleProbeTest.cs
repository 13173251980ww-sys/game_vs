using System;
using GameVs.Battle.Protocol;
using Google.Protobuf;
using kcp2k;
using UnityEngine;

public class BattleProbeTest : MonoBehaviour
{
    private KcpClient _client;
    
    private void Start()
    {
        _client = new KcpClient(
            () =>
            {
                Debug.Log("KCP 连接成功");
                SendProbe();
            },
            (data, channel) =>
            {
                var probe = BattleProbe.Parser.ParseFrom(data.Array, data.Offset, data.Count);
                Debug.Log($"收到回包：帧号 {probe.Frame}，X {probe.MoveX}，Z {probe.MoveZ}");
            },
            () => Debug.Log("KCP 已断开"),
            (error, message) => Debug.LogError(message),
            new KcpConfig());
        
        _client.Connect("127.0.0.1", 7777);
    }
    
    private void SendProbe()
    {
        var probe = new BattleProbe { Frame = 1, MoveX = 127, MoveZ = 0 };
        _client.Send(new ArraySegment<byte>(probe.ToByteArray()), KcpChannel.Reliable);
    }
    
    private void Update()
    {
        _client?.Tick();
    }
    
    private void OnDestroy()
    {
        _client?.Disconnect();
    }
}
