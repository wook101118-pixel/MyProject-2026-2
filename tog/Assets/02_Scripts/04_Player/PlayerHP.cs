using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHP : MonoBehaviour
{
    [SerializeField]
    private float maxpHp = 20;
    private float currentHp;

    [SerializeField] private Image imageScreenRed;

    public float MaxHp => maxpHp;
    public float CurrentHp => currentHp;

    private void Awake()
    {
        currentHp = maxpHp;
    }

    public void TakeDamage(float damage)
    {
        currentHp -= damage;

        StopCoroutine(nameof(HitAlphaAnimation));
        StartCoroutine(nameof(HitAlphaAnimation));

        if(currentHp <= 0)
        {

        }
    }

    private IEnumerator HitAlphaAnimation()
    {
        Color color = imageScreenRed.color;
        color.a = 0.4f;
        imageScreenRed.color = color;

        while(color.a >= 0.0f)
        {
            color.a -= Time.deltaTime;
            imageScreenRed.color = color;

            yield return null;
        }
    }
}
