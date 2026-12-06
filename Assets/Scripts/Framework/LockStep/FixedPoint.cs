using System;

internal static class FixedPoint
{
    public const int UnitsPerMeter = 10_000;

    /// <summary>
    /// 米——>整数单位
    /// </summary>
    /// <param name="meters"></param>
    /// <returns></returns>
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
    public static float ToMeters(long units)
    {
        return units / (float)UnitsPerMeter;
    }
}