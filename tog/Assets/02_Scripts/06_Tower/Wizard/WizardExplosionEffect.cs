using UnityEngine;

[DisallowMultipleComponent]
public sealed class WizardExplosionEffect : MonoBehaviour, IProjectileImpactVisual
{
    [SerializeField] private float lifetime = 0.85f;
    [SerializeField] private float scalePerRadius = 1.5f;

    public void Initialize(float radius)
    {
        float scale = Mathf.Max(0.1f, radius * scalePerRadius);
        transform.localScale = new Vector3(scale, scale, 1f);
        Destroy(gameObject, Mathf.Max(0.05f, lifetime));
    }
}
