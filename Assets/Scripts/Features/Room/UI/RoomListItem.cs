using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 展示房间列表中的单条房间信息。
/// </summary>
public class RoomListItem : BasePanel
{
    private int _roomId;
    
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "JoinButton":
                NetWorkMgr._httpAPI.Post<JoinRoomResponse>(
                    $"/api/rooms/{_roomId}/join",
                    null,
                    OnJoinRoomSucceeded);
                
                
                break;
        }
    }

    /// <summary>
    /// 记录当前条目对应的房间 ID。
    /// </summary>
    public void SetRoomId(int roomId)
    {
        _roomId = roomId;
        var roomInfo = GetControl<Text>("RoomInfo");
        if (roomInfo != null)
            roomInfo.text = "房间号: " + roomId;
    }
    
    /// <summary>
    /// 更新房间名称显示。
    /// </summary>
    public void SetRoomName(string name)
    {
        var roomName=GetControl<Text>("RoomName");
        if (roomName != null)
            roomName.text = name;
    }
    
    /// <summary>
    /// 更新房间当前人数和最大人数显示。
    /// </summary>
    public void SetPlayerCount(int playerCount,int maxPlayers)
    {
        GetControl<Text>("PlayerCount").text =
            $"{playerCount}/{maxPlayers}";

        // 更新房间状态
        bool isFull = playerCount >= maxPlayers;

        var roomStatus = GetControl<UIBehaviour>("RoomStatus");
        roomStatus.transform.Find("Label").GetComponent<Text>().text = isFull ? "已满人" : "可加入";
    }
    
    /// <summary>
    /// 处理加入房间成功后的界面流程。
    /// </summary>
    private void OnJoinRoomSucceeded(JoinRoomResponse response)
    {
        if (this == null)
            return;
        
        SetPlayerCount(response.playerCount, response.maxPlayers);
        
        UIMgr.Instance.HidePanel<RoomPanel>();
        UIMgr.Instance.ShowPanel<RoomDetailPanel>(E_UILayer.Middle, panel =>
        {
            panel.SetRoomInfo(response);
        });
    }
}
