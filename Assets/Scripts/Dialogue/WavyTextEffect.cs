using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Applies wavy text via a sine wave to configured TMP character ranges.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public sealed class WavyTextEffect : MonoBehaviour
{
    [SerializeField] private float baseAmplitude = 2f;
    [SerializeField] private float frequency = 3f;
    [SerializeField] private float speed = 4f;
    [SerializeField] private float strengthAmplitude = 8f;

    private TMP_Text _text;
    private readonly List<DialogueWavyText> _ranges = new List<DialogueWavyText>();

    private void Awake()
    {
        _text = GetComponent<TMP_Text>();
    }

    /// <summary>
    /// Replaces the active character ranges with parsed wavy ranges.
    /// </summary>
    public void SetRanges(IReadOnlyList<DialogueWavyText> ranges)
    {
        _ranges.Clear();
        if (ranges != null)
        {
            _ranges.AddRange(ranges);
        }
    }

    private void Update()
    {
        if (_text == null)
        {
            _text = GetComponent<TMP_Text>();
        }

        if (_text == null || _ranges.Count == 0)
        {
            return;
        }

        _text.ForceMeshUpdate();
        var textInfo = _text.textInfo;
        if (textInfo == null)
        {
            return;
        }

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            var character = textInfo.characterInfo[i];
            if (!character.isVisible)
            {
                continue;
            }

            float strength = 0f;
            bool affected = false;
            foreach (var range in _ranges)
            {
                if (range.Contains(i))
                {
                    affected = true;
                    strength = Mathf.Max(strength, range.Strength);
                }
            }

            if (!affected)
            {
                continue;
            }

            float amplitude = baseAmplitude + strength * strengthAmplitude;
            float offset = Mathf.Sin(Time.unscaledTime * speed + i * frequency * 0.25f) * amplitude;
            int materialIndex = character.materialReferenceIndex;
            int vertexIndex = character.vertexIndex;
            var vertices = textInfo.meshInfo[materialIndex].vertices;

            for (int v = 0; v < 4; v++)
            {
                vertices[vertexIndex + v].y += offset;
            }
        }

        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            textInfo.meshInfo[i].mesh.vertices = textInfo.meshInfo[i].vertices;
            _text.UpdateGeometry(textInfo.meshInfo[i].mesh, i);
        }
    }
}
