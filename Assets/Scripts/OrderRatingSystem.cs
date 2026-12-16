using UnityEngine;

[CreateAssetMenu(fileName = "OrderRatingSettings", menuName = "RoboCourier/Order Rating Settings")]
public class OrderRatingSystem : ScriptableObject
{
    public float sThreshold = 0.4f;
    public float aThreshold = 0.7f;
    public float bThreshold = 1.0f;

    public float sMultiplier = 1.5f;
    public float aMultiplier = 1.2f;
    public float bMultiplier = 1.0f;
    public float cMultiplier = 0.7f;

    public int collisionPenaltyPerHit = 2;

    public OrderRatingResult Evaluate(float timeLimit, float timeUsed, int collisions, int baseReward)
    {
        OrderRatingResult result = new OrderRatingResult();
        result.timeLimit = timeLimit;
        result.timeUsed = timeUsed;
        result.collisions = collisions;
        result.baseReward = baseReward;

        float ratio = timeUsed / timeLimit;
        OrderRank rank;

        if (ratio <= sThreshold)
            rank = OrderRank.S;
        else if (ratio <= aThreshold)
            rank = OrderRank.A;
        else if (ratio <= bThreshold)
            rank = OrderRank.B;
        else
            rank = OrderRank.C;

        result.rank = rank;

        float multiplier = 1f;
        switch (rank)
        {
            case OrderRank.S: multiplier = sMultiplier; break;
            case OrderRank.A: multiplier = aMultiplier; break;
            case OrderRank.B: multiplier = bMultiplier; break;
            case OrderRank.C: multiplier = cMultiplier; break;
        }

        int reward = Mathf.RoundToInt(baseReward * multiplier);
        int collisionPenalty = collisions * collisionPenaltyPerHit;
        reward -= collisionPenalty;
        if (reward < 0) reward = 0;

        result.finalReward = reward;

        return result;
    }
}