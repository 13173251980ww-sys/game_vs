using System;

[Serializable]
public class RoomDetailResponse
{
    public int roomId;
    public string roomName;
    public int ownerId;
    public int playerCount;
    public int maxPlayers;
    public string battleId;

    public RoomMemberResponse[] members;
}
