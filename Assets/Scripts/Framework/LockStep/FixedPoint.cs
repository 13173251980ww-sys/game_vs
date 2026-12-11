using System;

/// <summary>
/// 提供战斗逻辑坐标使用的定点数换算。
/// </summary>
public static class FixedPoint
{
    public const int UnitsPerMeter = 10_000;

    /// <summary>
    /// 米——>整数单位
    /// </summary>
    /// <param name="meters"></param>
    /// <returns></returns>
    /// <summary>
    /// 将以米表示的坐标转换为定点数单位。
    /// </summary>
    public static long ToUnits(float meters)
    {
        return (long)Math.Round(
            (double)meters * UnitsPerMeter,
            MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// 整数单位 → 米
    /// </summary>
    /// <param name="units"></param>
    /// <returns></returns>
    /// <summary>
    /// 将定点数单位换算回米，供场景表现使用。
    /// </summary>
    public static float ToMeters(long units)
    {
        return units / (float)UnitsPerMeter;
    }
}