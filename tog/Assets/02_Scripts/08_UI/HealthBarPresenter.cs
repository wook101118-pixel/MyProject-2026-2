using UnityEngine;

[DisallowMultipleComponent]
public sealed class HealthBarPresenter : MonoBehaviour
{
    [SerializeField] private Vector3 screenOffset = new Vector3(0f, 40f, 0f);

    private HealthBarViewer activeViewer;

    public void Show(
        IHealthValueProvider provider,
        IHealthBarSpawner spawner,
        Transform followTarget)
    {
        Hide();

        if (provider == null || spawner == null || followTarget == null)
        {
            return;
        }

        activeViewer = spawner.Spawn(provider, followTarget, true, screenOffset);
    }

    public void Hide()
    {
        if (activeViewer != null)
        {
            activeViewer.Close();
        }

        activeViewer = null;
    }

    private void OnDisable()
    {
        Hide();
    }
}
