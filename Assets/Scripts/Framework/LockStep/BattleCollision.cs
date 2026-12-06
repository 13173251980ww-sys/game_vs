
using UnityEngine;
using System;
using GameVs.Battle.Protocol;

public class BattleCollision
{
    #region 移动碰撞检测
    private const float WallClearance = 0.01f;
    private const int ArenaCollisionMask = 1 << 0; 
    
    private readonly CharacterController _hostController;
    private readonly CharacterController _guestController;
    private readonly float _minPlayerDistance;
    
    public BattleCollision(CharacterController hostController, CharacterController guestController)
    {
        _hostController = hostController;
        _guestController = guestController;
        _minPlayerDistance = GetBodyRadius(hostController) + GetBodyRadius(guestController);
    }
    
    public (Vector2 Host, Vector2 Guest) ResolveMovement(
        Vector2 hostStart, Vector3 hostDestination,
        Vector2 guestStart, Vector3 guestDestination)
    {
        //限制双方各自的穿墙位移
        Vector2 hostEnd = ConstrainArenaMovement(_hostController, hostDestination.y, hostStart,
            new Vector2(hostDestination.x, hostDestination.z));
        Vector2 guestEnd = ConstrainArenaMovement(_guestController, guestDestination.y, guestStart,
            new Vector2(guestDestination.x, guestDestination.z));
        
        //处理两名角色互相阻挡
        var (hostPosition, guestPosition) = ResolvePlayerContact(
            hostStart, guestStart, hostEnd, guestEnd, _minPlayerDistance);
        
        //复查角色碰撞会不会把人挤到墙里
        if (SweepArena(_hostController, hostDestination.y, hostEnd, hostPosition - hostEnd, out _) ||
            SweepArena(_guestController, guestDestination.y, guestEnd, guestPosition - guestEnd, out _))
        {
            return (hostStart, guestStart);
        }

        return (hostPosition, guestPosition);
    }
    
    private static Vector2 ConstrainArenaMovement(CharacterController controller, float height, Vector2 start, Vector2 end)
    {
        //计算计划位移
        Vector2 movement = end - start;
        
        //如果没有撞墙，直接返回end
        if (!SweepArena(controller, height, start, movement, out var wall))
            return end;
        
        //如果撞了，计算停墙点
        Vector2 direction = movement.normalized;
        Vector2 stopped = start + direction * Mathf.Max(0f, wall.distance - WallClearance);
        Vector2 remaining = direction * (movement.magnitude - wall.distance);
        Vector2 normal = new Vector2(wall.normal.x, wall.normal.z).normalized;
        Vector2 slide = remaining - normal * Vector2.Dot(remaining, normal);
        if (SweepArena(controller, height, stopped, slide, out var nextWall))
            slide = slide.normalized * Mathf.Max(0f, nextWall.distance - WallClearance);

        return stopped + slide;
    }
    
    private static bool SweepArena(CharacterController controller, float height, Vector2 start, Vector2 movement,
        out RaycastHit hit)
    {
        hit = default;
        float distance = movement.magnitude;
        if (distance < 0.00001f)
            return false;
        
        float radius = GetBodyRadius(controller);
        Vector3 scale = controller.transform.lossyScale;
        float halfSegment = Mathf.Max(0f, controller.height * Mathf.Abs(scale.y) * 0.5f - radius - WallClearance);
        Vector3 center = new Vector3(start.x, height, start.y) + controller.transform.TransformVector(controller.center);
        Vector3 axis = Vector3.up * halfSegment;
        Vector3 direction = new Vector3(movement.x, 0f, movement.y) / distance;
        return Physics.CapsuleCast(center - axis, center + axis, radius, direction, out hit,
            distance, ArenaCollisionMask, QueryTriggerInteraction.Ignore);
    }

    private static float GetBodyRadius(CharacterController controller)
    {
        Vector3 scale = controller.transform.lossyScale;
        return controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
    }

    private static (Vector2 Host, Vector2 Guest) ResolvePlayerContact(
        Vector2 hostStart, Vector2 guestStart, Vector2 hostEnd, Vector2 guestEnd, float minDistance)
    {
        Vector2 separation = guestStart - hostStart;
        float distance = separation.magnitude;
        Vector2 normal = distance > 0f ? separation / distance : Vector2.right;
        float overlap = minDistance - Vector2.Dot(guestEnd - hostEnd, normal);
        if (overlap <= 0f)
            return (hostEnd, guestEnd);

        float hostInward = Mathf.Max(0f, Vector2.Dot(hostEnd - hostStart, normal));
        float guestInward = Mathf.Max(0f, Vector2.Dot(guestStart - guestEnd, normal));
        float totalInward = hostInward + guestInward;
        float hostShare = totalInward > 0f ? hostInward / totalInward : 0.5f;
        hostEnd -= normal * (overlap * hostShare);
        guestEnd += normal * (overlap * (1f - hostShare));
        return (hostEnd, guestEnd);
    }
    

    #endregion
    
    
    #region 攻击范围检测
    private const int UnitsPerMeter = 10_000;
    private const int AttackCenterHeight = 12_200;
    private const int AttackCenterForward = 3_900;
    private const int AttackHalfWidth = 3_000;
    private const int AttackHalfHeight = 1_600;
    private const int AttackHalfDepth = 2_500;
    
    //受击胶囊，高 1.70 米，半径 0.25 米
    private const int HurtCenterHeight = 8_500;
    private const int HurtRadius = 2_500;
    private const int HurtHalfSegment = HurtCenterHeight - HurtRadius;
    
    public bool IsInAttackRange(PlayerState attacker, PlayerState target)
    {
        long dx = ToUnits(target.X) - ToUnits(attacker.X);
        long dz = ToUnits(target.Z) - ToUnits(attacker.Z);
        long forwardX = ToUnits(attacker.ForwardX);
        long forwardZ = ToUnits(attacker.ForwardZ);

        //投影后保留乘积的精度，拳框尺寸和胶囊半径也放到同一个比例
        long side = dx * forwardZ - dz * forwardX;
        long front = dx * forwardX + dz * forwardZ - AttackCenterForward * UnitsPerMeter;
        long height = ToUnits(target.Y) + HurtCenterHeight - ToUnits(attacker.Y) - AttackCenterHeight;

        // 求胶囊轴线到拳框的最短距离，距离不超过半径就命中。
        long gapX = Math.Max(0L, Math.Abs(side) - AttackHalfWidth * UnitsPerMeter);
        long gapY = Math.Max(0L, Math.Abs(height) - HurtHalfSegment - AttackHalfHeight) * UnitsPerMeter;
        long gapZ = Math.Max(0L, Math.Abs(front) - AttackHalfDepth * UnitsPerMeter);
        const long radius = (long)HurtRadius * UnitsPerMeter;
        if (gapX > radius || gapY > radius || gapZ > radius)
            return false;

        return gapX * gapX + gapY * gapY + gapZ * gapZ <= radius * radius;
    }
    
    private static long ToUnits(float value)
    {
        return (long)Math.Round((double)value * UnitsPerMeter, MidpointRounding.AwayFromZero);
    }
    #endregion
}
