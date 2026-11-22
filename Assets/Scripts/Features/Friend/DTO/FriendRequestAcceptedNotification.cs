using System;

[Serializable]
public class FriendRequestAcceptedNotification
{
    public int friendRequestId;

    public int friendId;

    public string friendUsername;
}