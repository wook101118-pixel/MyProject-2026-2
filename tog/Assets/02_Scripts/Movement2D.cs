using System.Collections.Generic;
using UnityEngine;

public class Movement2D : MonoBehaviour
{
     private float moveSpeed;

    private readonly Dictionary<object, SpeedModifier> speedModifiers = new Dictionary<object, SpeedModifier>();
    private float baseMoveSpeed;

    public float Movespeed => moveSpeed;
    public float BaseMoveSpeed => baseMoveSpeed;

    public void Setup(float moveSpeed)
    {
        baseMoveSpeed = moveSpeed;
        ClearSpeedModifiers();
    }

    public bool MoveTo(Vector3 targetPosition)
    {
        if (moveSpeed <= 0f)
        {
            return false;
        }

        targetPosition.z = transform.position.z;

        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);

        return Vector3.Distance(transform.position, targetPosition) <= 0.001f;
    }

    public void Move(Vector3 direction)
    {
        if (moveSpeed <= 0f || direction.sqrMagnitude <= 0f) return;
        

        transform.position += direction.normalized * moveSpeed * Time.deltaTime;
    }

    public void SetSpeedModifier(object source, string category, float multiplier)
    {
        if (source == null || string.IsNullOrWhiteSpace(category))
        {
            return;
        }

        speedModifiers[source] = new SpeedModifier(category, Mathf.Max(0f, multiplier));
        RecalculateMoveSpeed();
    }

    public void RemoveSpeedModifier(object source)
    {
        if (source == null || speedModifiers.Remove(source) == false)
        {
            return;
        }

        RecalculateMoveSpeed();
    }

    public void ClearSpeedModifiers()
    {
        speedModifiers.Clear();
        moveSpeed = baseMoveSpeed;
    }

    private void RecalculateMoveSpeed()
    {
        float multiplier = 1f;
        Dictionary<string, float> categoryMultipliers = new Dictionary<string, float>();

        foreach (SpeedModifier modifier in speedModifiers.Values)
        {
            if (categoryMultipliers.TryGetValue(modifier.Category, out float current))
            {
                categoryMultipliers[modifier.Category] = Mathf.Max(current, modifier.Multiplier);
                continue;
            }

            categoryMultipliers.Add(modifier.Category, modifier.Multiplier);
        }

        foreach (float categoryMultiplier in categoryMultipliers.Values)
        {
            multiplier *= categoryMultiplier;
        }

        moveSpeed = baseMoveSpeed * multiplier;
    }

    private readonly struct SpeedModifier
    {
        public SpeedModifier(string category, float multiplier)
        {
            Category = category;
            Multiplier = multiplier;
        }

        public string Category { get; }
        public float Multiplier { get; }
    }
}
