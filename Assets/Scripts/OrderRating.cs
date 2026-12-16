using UnityEngine;

public enum OrderRank
{
    S,
    A,
    B,
    C
}

[System.Serializable]
public class OrderRatingResult
{
    public OrderRank rank;
    public float timeUsed;
    public float timeLimit;
    public int collisions;
    public int baseReward;
    public int finalReward;
}