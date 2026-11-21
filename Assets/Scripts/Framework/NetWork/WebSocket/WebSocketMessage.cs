using System;

[Serializable]
public class WebSocketMessage<T>
{
    public string type = "";

    public string requestId = "";

    public T payload;
}