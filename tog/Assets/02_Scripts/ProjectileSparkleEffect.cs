using UnityEngine;

[DisallowMultipleComponent]
public sealed class ProjectileSparkleEffect : MonoBehaviour
{
    [SerializeField] private ParticleSystem particles;
    [SerializeField] private TrailRenderer trail;
    [SerializeField] private Color color = new Color(0.45f, 0.8f, 1f, 0.9f);
    [Min(0.01f)]
    [SerializeField] private float size = 0.14f;
    [Min(0f)]
    [SerializeField] private float particleSpeed = 0.25f;
    [Min(0f)]
    [SerializeField] private float emissionRate = 16f;
    [Min(0.01f)]
    [SerializeField] private float brightness = 1.5f;
    [Min(0.01f)]
    [SerializeField] private float trailLifetime = 0.22f;

    public void Play()
    {
        Color brightColor = GetBrightColor();

        if (trail != null)
        {
            trail.Clear();
            trail.time = trailLifetime;
            trail.startWidth = size;
            trail.endWidth = 0f;
            trail.startColor = brightColor;
            trail.endColor = new Color(brightColor.r, brightColor.g, brightColor.b, 0f);
            trail.enabled = true;
            trail.emitting = true;
        }

        if (particles != null)
        {
            ParticleSystem.MainModule main = particles.main;
            main.startColor = brightColor;
            main.startSize = size;
            main.startSpeed = particleSpeed;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = emissionRate;
            particles.Clear(true);
            particles.Play(true);
        }
    }

    public void StopAndClear()
    {
        if (particles != null)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (trail != null)
        {
            trail.emitting = false;
            trail.Clear();
            trail.enabled = false;
        }
    }

    private Color GetBrightColor()
    {
        return new Color(
            color.r * brightness,
            color.g * brightness,
            color.b * brightness,
            color.a);
    }

    private void OnDisable()
    {
        StopAndClear();
    }
}
