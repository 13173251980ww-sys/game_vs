using System;

[Serializable]
public class FriendListResponse
{
    public FriendListItem[] friends;
}

[Serializable]
public class FriendListItem
{
    public int accountId;
    public string username;
    public int winCount;
    public int lossCount;
}
