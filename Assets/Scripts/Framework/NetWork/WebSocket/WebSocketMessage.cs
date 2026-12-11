using System;

/// <summary>
/// WebSocket 消息的通用格式。
/// T 表示 payload 对应的业务数据类型。
/// </summary>
[Serializable]
public class WebSocketMessage<T>
{
    // 消息类型，用于区分并分发不同消息
    public string type = "";

    // 消息携带的业务数据
    public T payload;
}