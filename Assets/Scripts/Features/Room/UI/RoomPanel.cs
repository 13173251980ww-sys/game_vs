using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 展示房间列表并提供创建、加入房间的入口。
/// </summary>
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
    
    /// <summary>
    /// 根据房间列表数据重建房间条目。
    /// </summary>
    private void SetRoomInfo(RoomListResponse response)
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
    
    public override void ShowMe()
    {
        base.ShowMe();
        Refresh();
    }

    /// <summary>
    /// 请求并刷新房间列表。
    /// </summary>
    public void Refresh()
    {
        NetWorkMgr._httpAPI.Get<RoomListResponse>(
            "/api/rooms",
            SetRoomInfo);
    }
    
    /// <summary>
    /// 提交创建房间请求。
    /// </summary>
    private void CreateRoom()
    {
        var request = new CreateRoomRequest();
        
        NetWorkMgr._httpAPI.Post<CreateRoomResponse>(
            "/api/rooms",
            request,
            OnCreateRoomSucceeded);
    }
    
    /// <summary>
    /// 创建房间成功后继续获取房间信息。
    /// </summary>
    private void OnCreateRoomSucceeded(CreateRoomResponse response)
    {
        if (this == null)
            return;

        NetWorkMgr._httpAPI.Post<JoinRoomResponse>(
            $"/api/rooms/{response.roomId}/join",
            null,
            OnCreatedRoomDetailsLoaded);
    }
    
    /// <summary>
    /// 根据返回的房间信息进入房间界面。
    /// </summary>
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
}
