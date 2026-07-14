using System;

public interface IHealthValueProvider
{
    float CurrentHealth { get; }
    float MaxHealth { get; }
    bool IsHealthBarVisible { get; }
    event Action HealthChanged;
}
