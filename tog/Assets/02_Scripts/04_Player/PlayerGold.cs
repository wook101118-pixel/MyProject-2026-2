using System;
using UnityEngine;

public class PlayerGold : MonoBehaviour
{
    [SerializeField] private int currentGold = 100;

    public event Action<int> GoldChanged;

    public int CurrentGold
    {
        get => currentGold; 
        set
        {
            int clampedGold = Mathf.Max(0, value);
            if (currentGold == clampedGold)
            {
                return;
            }

            currentGold = clampedGold;
            GoldChanged?.Invoke(currentGold);
        }
    }

    private void OnValidate()
    {
        currentGold = Mathf.Max(0, currentGold);
    }
}
