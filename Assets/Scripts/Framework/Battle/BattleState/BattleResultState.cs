using System;

/// <summary>
///战斗结算状态，调用战斗结算接口
///
///点击返回按钮进入离开战斗状态
/// </summary>
public class BattleResultState : BattleState
{
    //战斗结果
    private readonly BattleOutcome _reportedOutcome;
    
    public BattleResultState(BattleMgr battle, BattleOutcome outcome) : base(battle)
    {
        _reportedOutcome = outcome;
    }

    /// <summary>
    /// 进入结算状态并显示结算面板。
    /// </summary>
    public override void Enter()
    {
        UIMgr.Instance.ShowPanel<BattleResultPopup>(
            E_UILayer.Top,
            popup =>
            {
                if (battle.CurrentState != this)
                {
                    if (battle.CurrentState is not BattleResultState)
                        UIMgr.Instance.HidePanel<BattleResultPopup>();
                    return;
                }

                SubmitSettlement(popup);
            });
    }

    #region 战斗结算
    /// <summary>
    /// 提交对局结算并处理结果。
    /// </summary>
    private void SubmitSettlement(BattleResultPopup popup)
    {
        popup.SetResult("结算中…", null);

        Guid battleId = battle.BattleId;
        var request = new BattleSettlement
        {
            battleId = battleId.ToString("D"),
            outcome = _reportedOutcome
        };

        NetWorkMgr._httpAPI.Post<BattleSettlement>(
            $"/api/rooms/{battle.RoomId}/battle/settle",
            request,
            ShowSettlement,
            _ => ShowSettlement(null));

        void ShowSettlement(BattleSettlement response)
        {
            if (battle.CurrentState != this || popup == null)
                return;

            if (response == null || !Guid.TryParse(response.battleId, out var settledId) ||
                settledId != battleId || !Enum.IsDefined(typeof(BattleOutcome), response.outcome))
            {
                popup.SetResult("结算失败", () => SubmitSettlement(popup), "重试结算");
                return;
            }

            string result = response.outcome switch
            {
                BattleOutcome.Draw => "平局",
                BattleOutcome.HostWin => battle.IsRoomHost ? "胜利" : "失败",
                _ => battle.IsRoomHost ? "失败" : "胜利"
            };
            popup.SetResult(result, () => RequestBattleEnd(popup));
        }
    }

    /// <summary>
    /// 请求结束对局并处理返回房间。
    /// </summary>
    private void RequestBattleEnd(BattleResultPopup popup)
    {
        int roomId = battle.RoomId;
        var battleId = battle.BattleId;

        NetWorkMgr._httpAPI.Post<BattleEndedNotification>(
            $"/api/rooms/{roomId}/battle/end",
            new EndBattleRequest { battleId = battleId.ToString("D") },
            response =>
            {
                if (battle.CurrentState != this)
                    return;

                if (response?.roomId == roomId &&
                    Guid.TryParse(response.battleId, out var endedBattleId) && endedBattleId == battleId)
                {
                    battle.ReturnToRoom(roomId, battleId);
                }
                else if (popup != null)
                {
                    popup.SetReturnInteractable(true);
                }
            },
            _ =>
            {
                if (battle.CurrentState == this && popup != null)
                    popup.SetReturnInteractable(true);
            });
    }
    #endregion
    
    /// <summary>
    /// 退出结算状态并执行清理。
    /// </summary>
    public override void Exit()
    {
        UIMgr.Instance.HidePanel<BattleResultPopup>();
    }
}
