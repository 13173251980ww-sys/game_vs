using UnityEngine;
using UnityEngine.UI;

public class FriendPanel : BasePanel
{
   [SerializeField] private FriendItem _friendItemPrefab;
   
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
   
   public override void ShowMe(bool isFade=false)
   {
      base.ShowMe(isFade);
      Refresh();
   }
   
   public void Refresh()
   {
      NetWorkMgr._httpAPI.Get<FriendListResponse>(
         "/api/friends",
         SetFriendInfo);
   }
}
