using DG.Tweening;
using UnityEngine;

/// <summary>
/// Creates and crossfades full-screen world-space backgrounds for environment dialogue nodes.
/// </summary>
public sealed class EnvironmentBackgroundController : MonoBehaviour
{
    private SpriteRenderer _currentBackground;
    private Sprite _currentSprite;

    /// Summary: Sets or resets the active environment background.
    public void SetBackground(Sprite sprite)
    {
        if (sprite == null)
        {
            ResetBackground();
            return;
        }

        if (_currentBackground != null && _currentSprite == sprite)
        {
            return;
        }

        var incoming = CreateBackground(sprite);
        incoming.color = new Color(1f, 1f, 1f, 0f);

        incoming.DOFade(1f, RuntimeSettings.defaultTweenDuration)
            .SetEase(Ease.OutSine);

        if (_currentBackground != null)
        {
            var outgoing = _currentBackground;
            outgoing.DOFade(0f, RuntimeSettings.defaultTweenDuration)
                .SetEase(Ease.OutSine)
                .OnComplete(() =>
                {
                    if (outgoing != null)
                    {
                        Destroy(outgoing.gameObject);
                    }
                });
        }

        _currentBackground = incoming;
        _currentSprite = sprite;
    }

    /// Summary: Fades out and destroys the active environment background.
    public void ResetBackground()
    {
        if (_currentBackground == null)
        {
            return;
        }

        var outgoing = _currentBackground;
        _currentBackground = null;
        _currentSprite = null;

        outgoing.DOFade(0f, RuntimeSettings.defaultTweenDuration)
            .SetEase(Ease.OutSine)
            .OnComplete(() =>
            {
                if (outgoing != null)
                {
                    Destroy(outgoing.gameObject);
                }
            });
    }

    private SpriteRenderer CreateBackground(Sprite sprite)
    {
        var camera = Camera.main;
        var gameObject = new GameObject("EnvironmentBackground_" + sprite.name);
        gameObject.transform.SetParent(transform, false);

        var renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = -1000;
        renderer.color = Color.white;

        if (camera != null)
        {
            float depth = 10f;
            gameObject.transform.position = camera.ViewportToWorldPoint(
                new Vector3(0.5f, 0.5f, depth));
            gameObject.transform.rotation = camera.transform.rotation;

            Vector3 bottomLeft = camera.ViewportToWorldPoint(
                new Vector3(0f, 0f, depth));
            Vector3 topRight = camera.ViewportToWorldPoint(
                new Vector3(1f, 1f, depth));
            float worldWidth = Mathf.Abs(topRight.x - bottomLeft.x);
            float worldHeight = Mathf.Abs(topRight.y - bottomLeft.y);

            var bounds = renderer.bounds;
            if (bounds.size.x > 0f && bounds.size.y > 0f)
            {
                float scale = Mathf.Max(
                    worldWidth / bounds.size.x,
                    worldHeight / bounds.size.y);
                gameObject.transform.localScale = Vector3.one * scale;
            }
        }

        return renderer;
    }
}
