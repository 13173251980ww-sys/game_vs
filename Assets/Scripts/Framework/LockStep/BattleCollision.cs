using UnityEngine;
using System;
using GameVs.Battle.Protocol;
using static FixedPoint;

/// <summary>
/// 根据战斗状态计算场地约束、角色接触和攻击范围。
/// </summary>
public class BattleCollision
{
    #region 移动碰撞检测
    // LowPolyArena 的墙脚内沿。Z 轴按两端门的内面取值。
    private const int ArenaXLimit = 100_624;
    private const int ArenaZLimit = 100_176;
    private const int ArenaDiagonalLimit = 142_304;
    private const int WallClearance = 100;
    private const int SqrtTwoRoundedUp = 14_143;
    
    private readonly int _hostRadius;
    private readonly int _guestRadius;
    
    public BattleCollision(CharacterController hostController, CharacterController guestController)
    {
        _hostRadius = GetBodyRadius(hostController);
        _guestRadius = GetBodyRadius(guestController);
    }
    
    /// <summary>
    /// 根据场地边界和角色接触修正双方目标位置。
    /// </summary>
    public (Vector2Int Host, Vector2Int Guest) ResolveMovement(
        Vector2Int hostStart, Vector2Int hostDestination,
        Vector2Int guestStart, Vector2Int guestDestination)
    {
        Vector2Int hostOrigin = ConstrainArenaPosition(hostStart.x, hostStart.y, _hostRadius);
        Vector2Int guestOrigin = ConstrainArenaPosition(guestStart.x, guestStart.y, _guestRadius);
        Vector2Int hostEnd = ConstrainArenaPosition(hostDestination.x, hostDestination.y, _hostRadius);
        Vector2Int guestEnd = ConstrainArenaPosition(guestDestination.x, guestDestination.y, _guestRadius);
        
        var (hostPosition, guestPosition) = ResolvePlayerContact(
            hostOrigin, guestOrigin, hostEnd, guestEnd, _hostRadius + _guestRadius);
        
        // 双方原地停住，避免互挡修正把角色推过墙。
        if (ConstrainArenaPosition(hostPosition.x, hostPosition.y, _hostRadius) != hostPosition ||
            ConstrainArenaPosition(guestPosition.x, guestPosition.y, _guestRadius) != guestPosition)
        {
            return (hostOrigin, guestOrigin);
        }
        
        return (hostPosition, guestPosition);
    }

    /// <summary>
    /// 将角色位置约束到场地边界内。
    /// </summary>
    private static Vector2Int ConstrainArenaPosition(long x, long z, int radius)
    {
        int margin = radius + WallClearance;
        int diagonalMargin = (int)(((long)margin * SqrtTwoRoundedUp + UnitsPerMeter - 1) / UnitsPerMeter);
        int diagonalLimit = ArenaDiagonalLimit - diagonalMargin;

        int centerX = (int)Math.Min(Math.Abs(x), ArenaXLimit - margin);
        int centerZ = (int)Math.Min(Math.Abs(z), ArenaZLimit - margin);
        int excess = centerX + centerZ - diagonalLimit;
        if (excess > 0)
        {
            // 斜墙的两个轴等量修正。遇到奇数时，额外的一单位固定分给 X。
            centerX -= (excess + 1) / 2;
            centerZ -= excess / 2;
        }

        return new Vector2Int(Math.Sign(x) * centerX, Math.Sign(z) * centerZ);
    }

    /// <summary>
    /// 根据控制器尺寸计算角色碰撞半径。
    /// </summary>
    private static int GetBodyRadius(CharacterController controller)
    {
        Vector3 scale = controller.transform.lossyScale;
        long horizontalScale = Math.Max(Math.Abs(ToUnits(scale.x)), Math.Abs(ToUnits(scale.z)));
        return (int)((ToUnits(controller.radius) * horizontalScale + UnitsPerMeter - 1) / UnitsPerMeter);
    }

    /// <summary>
    /// 修正双方移动结果，处理角色之间的接触。
    /// </summary>
    private static (Vector2Int Host, Vector2Int Guest) ResolvePlayerContact(
        Vector2Int hostStart, Vector2Int guestStart, Vector2Int hostEnd, Vector2Int guestEnd, int minDistance)
    {
        Vector2Int separation = guestStart - hostStart;
        long lengthSquared = Dot(separation, separation);
        if (hostEnd == hostStart && guestEnd == guestStart && lengthSquared >= (long)minDistance * minDistance)
            return (hostEnd, guestEnd);

        if (separation == Vector2Int.zero)
        {
            separation = Vector2Int.right;
            lengthSquared = 1;
        }

        long overlap = minDistance * RoundedUpLength(separation, lengthSquared) -
            Dot(guestEnd - hostEnd, separation);
        if (overlap <= 0)
            return (hostEnd, guestEnd);

        // 沿双方起点的连线修正。分量向外取整，使修正不会留下重叠。
        var correction = new Vector2Int(
            RoundAwayFromZero(separation.x * overlap, lengthSquared),
            RoundAwayFromZero(separation.y * overlap, lengthSquared));

        long hostInward = Math.Max(0L, Dot(hostEnd - hostStart, separation));
        long guestInward = Math.Max(0L, Dot(guestStart - guestEnd, separation));
        long totalInward = hostInward + guestInward;
        Vector2Int hostCorrection = totalInward > 0
            ? new Vector2Int((int)(correction.x * hostInward / totalInward),
                (int)(correction.y * hostInward / totalInward))
            : new Vector2Int(correction.x / 2, correction.y / 2);

        return (hostEnd - hostCorrection, guestEnd + (correction - hostCorrection));
    }

    private static long Dot(Vector2Int a, Vector2Int b)
    {
        return (long)a.x * b.x + (long)a.y * b.y;
    }

    private static long RoundedUpLength(Vector2Int vector, long lengthSquared)
    {
        long x = Math.Abs((long)vector.x);
        long z = Math.Abs((long)vector.y);
        long lower = Math.Max(x, z);
        long upper = x + z;
        while (lower < upper)
        {
            long middle = (lower + upper) / 2;
            if (middle * middle < lengthSquared)
                lower = middle + 1;
            else
                upper = middle;
        }

        return lower;
    }

    private static int RoundAwayFromZero(long numerator, long denominator)
    {
        return (int)(Math.Sign(numerator) * ((Math.Abs(numerator) + denominator - 1) / denominator));
    }

    #endregion
    
    #region 攻击范围检测
    private const int AttackCenterHeight = 12_200;
    private const int AttackCenterForward = 3_900;
    private const int AttackHalfWidth = 3_000;
    private const int AttackHalfHeight = 1_600;
    private const int AttackHalfDepth = 2_500;
    
    //受击胶囊，高 1.70 米，半径 0.25 米
    private const int HurtCenterHeight = 8_500;
    internal const int HurtRadius = 2_500;
    private const int HurtHalfSegment = HurtCenterHeight - HurtRadius;
    
    /// <summary>
    /// 根据攻击者和目标的逻辑状态判断攻击范围。
    /// </summary>
    public bool IsInAttackRange(PlayerState attacker, PlayerState target)
    {
        long dx = (long)target.PositionXUnits - attacker.PositionXUnits;
        long dz = (long)target.PositionZUnits - attacker.PositionZUnits;
        long forwardX = attacker.ForwardXUnits;
        long forwardZ = attacker.ForwardZUnits;

        //投影后保留乘积的精度，拳框尺寸和胶囊半径也放到同一个比例
        long side = dx * forwardZ - dz * forwardX;
        long front = dx * forwardX + dz * forwardZ - AttackCenterForward * UnitsPerMeter;
        long height = (long)target.PositionYUnits + HurtCenterHeight - attacker.PositionYUnits - AttackCenterHeight;

        // 求胶囊轴线到拳框的最短距离，距离不超过半径就命中。
        long gapX = Math.Max(0L, Math.Abs(side) - AttackHalfWidth * UnitsPerMeter);
        long gapY = Math.Max(0L, Math.Abs(height) - HurtHalfSegment - AttackHalfHeight) * UnitsPerMeter;
        long gapZ = Math.Max(0L, Math.Abs(front) - AttackHalfDepth * UnitsPerMeter);
        const long radius = (long)HurtRadius * UnitsPerMeter;
        if (gapX > radius || gapY > radius || gapZ > radius)
            return false;

        return gapX * gapX + gapY * gapY + gapZ * gapZ <= radius * radius;
    }
    #endregion
    
    #region 火球碰撞检测
    /// <summary>
    /// 根据火球路径和目标状态判断是否命中。
    /// </summary>
    public bool IsFireballHit(FireballState fireball, Vector2Int step, PlayerState target, int fireballRadiusUnits)
    {
        long radius = HurtRadius + (long)fireballRadiusUnits;
        long height = (long)fireball.PositionYUnits - target.PositionYUnits - HurtCenterHeight;
        long gapY = Math.Max(0L, Math.Abs(height) - HurtHalfSegment);
        if (gapY > radius)
            return false;

        long dx = (long)target.PositionXUnits - fireball.PositionXUnits;
        long dz = (long)target.PositionZUnits - fireball.PositionZUnits;
        long stepX = step.x;
        long stepZ = step.y;
        if (dx < Math.Min(0L, stepX) - radius || dx > Math.Max(0L, stepX) + radius ||
            dz < Math.Min(0L, stepZ) - radius || dz > Math.Max(0L, stepZ) + radius)
        {
            return false;
        }

        long horizontalRadiusSquared = radius * radius - gapY * gapY;
        long projection = dx * stepX + dz * stepZ;
        if (projection <= 0)
            return dx * dx + dz * dz <= horizontalRadiusSquared;

        long stepSquared = stepX * stepX + stepZ * stepZ;
        if (projection >= stepSquared)
        {
            long endDx = dx - stepX;
            long endDz = dz - stepZ;
            return endDx * endDx + endDz * endDz <= horizontalRadiusSquared;
        }
        
        long cross = dx * stepZ - dz * stepX;
        return cross * cross <= horizontalRadiusSquared * stepSquared;
    }
    #endregion
}
