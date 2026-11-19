using System;

[Serializable]
public class GetFriendResponse
{
    public FriendRequestItem[] requests;
}

[Serializable]
public class FriendRequestItem
{
    public int requestId;
    public int senderId;
    public string senderUsername;
    public string createdAtUtc;
}