using System;

[Serializable]
public class JoinRoomResponse
{
    public int roomId;
    public string roomName;
    public int ownerId;
    public int playerCount;
    public int maxPlayers;

    public RoomMemberResponse[] members;
}