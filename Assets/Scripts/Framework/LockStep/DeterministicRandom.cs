
using UnityEngine;

/// <summary>
/// 确定性随机数
/// </summary>
public class DeterministicRandom
{
    private static int _seed;
    
    public static void SetSeed(int seed)
    {
        _seed = seed;
    }
    
    public static float Range(float min, float max)
    {
        _seed = unchecked(_seed*214013+2531011) & int.MaxValue;
        
        float t = _seed / (float)int.MaxValue;
        return Mathf.Lerp(min, max, t);
    }
}
