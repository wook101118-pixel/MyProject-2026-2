using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class HealthBarViewer : MonoBehaviour
{
    private IHealthValueProvider provider;
    private Slider slider;
    private bool isClosing;

    public void Setup(IHealthValueProvider valueProvider)
    {
        Unbind();
        provider = valueProvider;
        slider = GetComponent<Slider>();

        if (provider == null || slider == null)
        {
            Close();
            return;
        }

        provider.HealthChanged += Refresh;
        Refresh();
    }

    public void Close()
    {
        if (isClosing)
        {
            return;
        }

        isClosing = true;
        Unbind();
        if (gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }
        Destroy(gameObject);
    }

    private void LateUpdate()
    {
        if (provider == null || provider.IsHealthBarVisible == false)
        {
            Close();
            return;
        }

        // Events update normal health changes immediately. This also keeps the
        // view safe if another provider implementation forgets to raise one.
        Refresh();
    }

    private void Refresh()
    {
        if (provider == null || slider == null)
        {
            return;
        }

        float maxHealth = provider.MaxHealth;
        float ratio = maxHealth > 0f ? provider.CurrentHealth / maxHealth : 0f;
        slider.value = Mathf.Clamp01(ratio);

        if (provider.IsHealthBarVisible == false)
        {
            Close();
        }
    }

    private void Unbind()
    {
        if (provider != null)
        {
            provider.HealthChanged -= Refresh;
        }

        provider = null;
    }

    protected virtual void OnDisable()
    {
        Unbind();
    }
}
