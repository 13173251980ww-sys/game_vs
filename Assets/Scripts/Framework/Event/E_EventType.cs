/// <summary>
/// 事件中心使用的事件类型。
/// </summary>
public enum E_EventType
{
    /// <summary>
    /// 场景异步加载进度发生变化。
    /// 参数为 float，表示加载进度。
    /// </summary>
    E_SceneLoadChange,
    
    /// <summary>
    /// 玩家金币余额发生变化。
    /// 参数为 int，表示更新后的金币数量。
    /// </summary>
    E_CoinsChanged,
    
    /// <summary>
    /// 本地玩家同意好友申请。
    /// 参数为 int，表示好友申请 ID。
    /// </summary>
    E_FriendRequestAccepted,
    
    /// <summary>
    /// 玩家持有的角色数据发生变化。
    /// 参数为 int，表示发生变化的角色 ID。
    /// </summary>
    E_OwnedCharactersChanged
}
