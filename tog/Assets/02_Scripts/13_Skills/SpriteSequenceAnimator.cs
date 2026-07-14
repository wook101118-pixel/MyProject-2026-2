using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class SpriteSequenceAnimator : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames;
    [Min(1f)]
    [SerializeField] private float framesPerSecond = 18f;
    [SerializeField] private bool loop;
    [SerializeField] private bool playOnEnable = true;

    private float elapsed;
    private int frameIndex;
    private bool playing;

    public int FrameCount => frames != null ? frames.Length : 0;
    public IReadOnlyList<Sprite> Frames => frames;
    public bool Loop => loop;

    private void Awake()
    {
        ResolveRenderer();
    }

    private void OnEnable()
    {
        if (playOnEnable)
        {
            Restart();
        }
    }

    private void Update()
    {
        if (playing == false || FrameCount <= 1)
        {
            return;
        }

        elapsed += Time.deltaTime;
        float frameDuration = 1f / Mathf.Max(1f, framesPerSecond);
        while (elapsed >= frameDuration && playing)
        {
            elapsed -= frameDuration;
            AdvanceFrame();
        }
    }

    public void Restart()
    {
        ResolveRenderer();
        elapsed = 0f;
        frameIndex = 0;
        playing = FrameCount > 0;
        ApplyFrame();
    }

    private void AdvanceFrame()
    {
        frameIndex++;
        if (frameIndex >= FrameCount)
        {
            if (loop)
            {
                frameIndex = 0;
            }
            else
            {
                frameIndex = FrameCount - 1;
                playing = false;
            }
        }

        ApplyFrame();
    }

    private void ApplyFrame()
    {
        if (spriteRenderer != null && FrameCount > 0)
        {
            spriteRenderer.sprite = frames[Mathf.Clamp(frameIndex, 0, FrameCount - 1)];
        }
    }

    private void ResolveRenderer()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    private void OnValidate()
    {
        framesPerSecond = Mathf.Max(1f, framesPerSecond);
        ResolveRenderer();
    }
}
