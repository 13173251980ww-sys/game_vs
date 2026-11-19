using System;

[Serializable]
public class FriendSearchResponse
{
    public FriendSearchItem[] players;
}

[Serializable]
public class FriendSearchItem
{
    public int accountId;
    public string username;
}