using UnityEngine;
using UnityEngine.UI;

public class RoomPanel : BasePanel
{
    [SerializeField] private RoomListItem _roomListItemPrefab;
    
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "CreateRoomButton":
                CreateRoom();
                break;
            
            case "ExitButton":
                UIMgr.Instance.HidePanel<RoomPanel>();
                break;
        }
    }
    
    private void CreateRoom()
    {
        var request = new CreateRoomRequest();
        
        NetWorkMgr._httpAPI.Post<CreateRoomResponse>(
            "/api/rooms",
            request,
            OnCreateRoomSucceeded);
    }
    
    private void OnCreateRoomSucceeded(CreateRoomResponse response)
    {
        if (this == null)
            return;

        NetWorkMgr._httpAPI.Post<JoinRoomResponse>(
            $"/api/rooms/{response.roomId}/join",
            null,
            OnCreatedRoomDetailsLoaded);
    }
    
    private void OnCreatedRoomDetailsLoaded(JoinRoomResponse response)
    {
        if (this == null)
            return;

        UIMgr.Instance.ShowPanel<RoomDetailPanel>(E_UILayer.Middle, panel =>
        {
            panel.SetRoomInfo(response);
            UIMgr.Instance.HidePanel<RoomPanel>();
        });
    }

    public override void ShowMe(bool isFade = false)
    {
        base.ShowMe(isFade);
        RefreshRooms();
    }
    
    private void RefreshRooms()
    {
        NetWorkMgr._httpAPI.Get<RoomListResponse>("/api/rooms", RenderRooms);
    }

    private void RenderRooms(RoomListResponse response)
    {
        if (this == null || response?.rooms == null)
            return;

        var content = GetControl<ScrollRect>("RoomList").content;
        
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        foreach (var room in response.rooms)
        {
            var item = Instantiate(_roomListItemPrefab, content, false);
            item.SetRoomId(room.roomId);
            item.SetRoomName(room.roomName);
            item.SetPlayerCount(room.playerCount, room.maxPlayers);
            item.ShowMe();
        }

        var roomCount = GetControl<Text>("RoomCount");
        if (roomCount != null)
            roomCount.text = $"{response.rooms.Length} 个房间";
    }
}
