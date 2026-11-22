using UnityEngine.UI;

public class RoomDetailPanel : BasePanel
{
    private int _roomId;
    
    public int RoomId => _roomId;

    public void SetRoomInfo(RoomDetailResponse response)
    {
        SetRoomId(response.roomId);

        GetControl<Text>("RoomName").text = response.roomName;
        GetControl<Text>("RoomInfo").text = $"房间号：{response.roomId}";
        GetControl<Text>("PlayerCount").text =
            $"玩家 {response.playerCount}/{response.maxPlayers}";
        
        string hostName = "—";
        string guestName = "等待玩家加入";

        if (response.members != null)
        {
            foreach (var member in response.members)
            {
                if (member.accountId == response.ownerId)
                    hostName = member.username;
                else
                    guestName = member.username;
            }
        }

        GetControl<Text>("HostName").text = hostName;
        GetControl<Text>("GuestName").text = guestName;
    }
    
    public void SetRoomInfo(JoinRoomResponse response)
    {
        SetRoomInfo(new RoomDetailResponse
        {
            roomId = response.roomId,
            roomName = response.roomName,
            ownerId = response.ownerId,
            playerCount = response.playerCount,
            maxPlayers = response.maxPlayers,
            members = response.members
        });
    }
    
    public void SetRoomId(int roomId)
    {
        _roomId = roomId;
    }
    
    public void Refresh()
    {
        if (_roomId <= 0)
            return;

        int roomId = _roomId;

        NetWorkMgr._httpAPI.Get<RoomDetailResponse>(
            $"/api/rooms/{roomId}",
            response =>
            {
                if (this == null || _roomId != roomId)
                    return;

                SetRoomInfo(response);
            });
    }
    
    protected override void ClickButton(string controlName)
    {
        switch(controlName)
        {
            case "ExitRoomButton":
                LeaveRoom();
                break;
        }
    }
    
    private void LeaveRoom()
    {
        NetWorkMgr._httpAPI.Post<LeaveRoomResponse>(
            $"/api/rooms/{_roomId}/leave",
            null,
            OnLeaveRoomSucceeded);
    }

    private void OnLeaveRoomSucceeded(LeaveRoomResponse response)
    {
        if (this == null)
            return;

        UIMgr.Instance.HidePanel<RoomDetailPanel>();
        
        UIMgr.Instance.ShowPanel<RoomPanel>(E_UILayer.Middle);
    }
}
