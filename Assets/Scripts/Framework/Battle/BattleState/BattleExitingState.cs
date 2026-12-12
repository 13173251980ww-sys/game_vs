using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 离开战斗状态，释放模型，重置战斗状态
/// </summary>
public class BattleExitingState : BattleState
{
    public BattleExitingState(BattleMgr battle) : base(battle) { }

    /// <summary>
    /// 返回主场景并初始化面板
    /// </summary>
    public override void Enter()
    {
        int roomId = battle.RoomId;
        UIMgr.Instance.HidePanel<BattlePanel>();

        SceneMgr.Instance.LoadSceneAsync("MainScene", () =>
        {
            battle.ReleaseBattleCharacters();

            var uiManager = UIMgr.Instance;
            if (uiManager.UICamera != null)
                uiManager.UICamera.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Base;
            uiManager.SetScreenSpaceOverlay(false);

            MusicMgr.Instance.PlayBKMusic("Main");
            UIMgr.Instance.ShowPanel<MainPanel>(E_UILayer.Bottom);

            NetWorkMgr._httpAPI.Get<RoomDetailResponse>(
                $"/api/rooms/{roomId}",
                response =>
                {
                    UIMgr.Instance.ShowPanel<RoomDetailPanel>(
                        E_UILayer.Middle,
                        panel =>
                        {
                            panel.SetRoomInfo(response);
                            battle.ChangeState(null);
                        });
                },
                _ => battle.ChangeState(null));
        });
    }
}
