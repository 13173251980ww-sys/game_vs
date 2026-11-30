using UnityEngine;
using UnityEngine.Rendering.Universal;

public class BattleExitingState : BattleState
{
    public BattleExitingState(BattleMgr battle) : base(battle) { }

    public override void Enter()
    {
        int roomId = battle.RoomId;
        UIMgr.Instance.HidePanel<BattlePanel>();
        UIMgr.Instance.HidePanel<RoomPanel>();
        UIMgr.Instance.HidePanel<RoomDetailPanel>();

        SceneMgr.Instance.LoadSceneAsync("MainScene", () =>
        {
            battle.ReleaseBattleCharacters();

            var uiCameraData = UIMgr.Instance.UICamera
                .GetUniversalAdditionalCameraData();
            uiCameraData.renderType = CameraRenderType.Base;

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
                            battle.ChangeState(null);
                            panel.SetRoomInfo(response);
                        });
                },
                _ => battle.ChangeState(null));
        });
    }
}
