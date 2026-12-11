using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 请求并展示好友列表，处理好友相关面板入口。
/// </summary>
public class FriendPanel : BasePanel
{
   [SerializeField] private FriendItem _friendItemPrefab;
   private int _refreshVersion;

   private void OnEnable()
   {
      EventCenter.Instance.AddListener<int>(E_EventType.E_FriendRequestAccepted, OnRequestAccepted);
   }

   private void OnDisable()
   {
      EventCenter.Instance.RemoveListener<int>(E_EventType.E_FriendRequestAccepted, OnRequestAccepted);
   }

   private void OnRequestAccepted(int _) => Refresh();
   
   protected override void ClickButton(string controlName)
   {
      switch(controlName)
      {
         case "ExitButton":
            UIMgr.Instance.HidePanel<FriendPanel>();
            break;
         case "AddFriendButton":
            UIMgr.Instance.ShowPanel<AddFriendPopup>(E_UILayer.Top);
            break;
         case "FriendRequestsButton":
            UIMgr.Instance.ShowPanel<FriendRequestPopup>(E_UILayer.Top);
            break;
      }
   }
   
   /// <summary>
   /// 根据返回的好友数据重建好友条目并更新数量。
   /// </summary>
   private void SetFriendInfo(FriendListResponse response)
   {
      if (this == null || response?.friends == null)
         return;
      
      var inventory = GetControl<ScrollRect>("FriendList");
      if (inventory == null || inventory.content == null)
         return;
      
      var content = inventory.content;
      
      foreach (Transform child in content)
      {
         child.gameObject.SetActive(false);
         Destroy(child.gameObject);
      }
      
      foreach (var friend in response.friends)
      {
         var item = Instantiate(_friendItemPrefab, content, false);
         item.SetFriendInfo(friend);
         item.ShowMe();
      }
      
      var countText = GetControl<Text>("FriendCount");
      if (countText != null)
         countText.text = $"{response.friends.Length} 位好友";
   }
   
   public override void ShowMe()
   {
      base.ShowMe();
      Refresh();
   }
   
   /// <summary>
   /// 请求当前好友列表，并忽略过期的异步响应。
   /// </summary>
   public void Refresh()
   {
      int version = ++_refreshVersion;
      NetWorkMgr._httpAPI.Get<FriendListResponse>(
         "/api/friends",
         response =>
         {
            if (version == _refreshVersion)
               SetFriendInfo(response);
         });
   }
}
