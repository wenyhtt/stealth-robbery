using UnityEngine;

/// <summary>
/// Pure fuzzy logic math utilities.
/// Membership functions + operators + Sugeno defuzzification.
/// No Unity dependencies beyond Mathf.
/// </summary>
public static class FuzzyLogic
{
    // ----------------------------------------------------------------
    // Membership Functions
    // ----------------------------------------------------------------

    /// <summary>
    /// Full membership at or below <paramref name="peak"/>,
    /// linearly drops to 0 at <paramref name="end"/>.
    /// Shape: ‾‾‾\___
    /// </summary>
    public static float LeftShoulder(float x, float peak, float end)
    {
        if (x <= peak) return 1f;
        if (x >= end)  return 0f;
        return (end - x) / (end - peak);
    }

    /// <summary>
    /// Zero at or below <paramref name="start"/>,
    /// linearly rises to full membership at <paramref name="peak"/>.
    /// Shape: ___/‾‾‾
    /// </summary>
    public static float RightShoulder(float x, float start, float peak)
    {
        if (x <= start) return 0f;
        if (x >= peak)  return 1f;
        return (x - start) / (peak - start);
    }

    /// <summary>
    /// Triangle peaking at <paramref name="center"/>,
    /// zero at <paramref name="left"/> and <paramref name="right"/>.
    /// Shape: __/\__
    /// </summary>
    public static float Triangle(float x, float left, float center, float right)
    {
        if (x <= left || x >= right) return 0f;
        if (x <= center) return (x - left) / (center - left);
        return (right - x) / (right - center);
    }

    /// <summary>
    /// Flat top between <paramref name="peakLeft"/> and <paramref name="peakRight"/>,
    /// linear slopes on both sides.
    /// Shape: __/‾‾\__
    /// </summary>
    public static float Trapezoid(float x, float left, float peakLeft, float peakRight, float right)
    {
        if (x <= left || x >= right)       return 0f;
        if (x >= peakLeft && x <= peakRight) return 1f;
        if (x < peakLeft) return (x - left) / (peakLeft - left);
        return (right - x) / (right - peakRight);
    }

    // ----------------------------------------------------------------
    // Fuzzy Operators
    // ----------------------------------------------------------------

    public static float And(float a, float b) => Mathf.Min(a, b);
    public static float Or(float a, float b)  => Mathf.Max(a, b);
    public static float Not(float a)           => 1f - a;

    // ----------------------------------------------------------------
    // Sugeno (Order-0) Defuzzification
    // ----------------------------------------------------------------

    /// <summary>
    /// Weighted average: sum(w[i]*z[i]) / sum(w[i]).
    /// Returns <paramref name="fallback"/> when total weight is near zero.
    /// </summary>
    public static float DefuzzifySugeno(float[] weights, float[] outputs, float fallback = 0f)
    {
        float sumWZ = 0f;
        float sumW  = 0f;
        int count = Mathf.Min(weights.Length, outputs.Length);

        for (int i = 0; i < count; i++)
        {
            sumWZ += weights[i] * outputs[i];
            sumW  += weights[i];
        }

        return sumW > 0.0001f ? sumWZ / sumW : fallback;
    }
}
