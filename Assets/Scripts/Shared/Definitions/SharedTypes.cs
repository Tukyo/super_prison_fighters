using UnityEngine;

[System.Serializable]
public struct FloatRange
{
    public float Min;
    public float Max;

    public FloatRange(float min, float max)
    {
        Min = min;
        Max = max;
    }

    public readonly float Clamp(float value) { return Mathf.Clamp(value, Min, Max); }
    public readonly float GetRandom() { return Random.Range(Min, Max); }
}

[System.Serializable]
public struct IntRange
{
    public int Min;
    public int Max;

    public IntRange(int min, int max)
    {
        Min = min;
        Max = max;
    }

    public readonly int Clamp(int value) { return Mathf.Clamp(value, Min, Max); }
    public readonly int GetRandom() { return Random.Range(Min, Max + 1); }
}
