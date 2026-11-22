using System;

[Serializable]
public class RoomChatNotification
{
    public long messageId;

    public int roomId;

    public int senderId;

    public string senderUsername;

    public string content;

    public string sentAtUtc;
}
