using UnityEngine;

/// <summary> One clickable piece inside a part, such as a single wire or symbol. </summary>
public abstract class PartElement : MonoBehaviour
{
    [Tooltip("Ignores the mouse (for example a wire that is already cut).")]
    public bool disabled;

    public bool mouseHover { get; private set; }

    [Tooltip("The part this piece belongs to. Filled in automatically if empty.")]
    [SerializeField] BombPart parentPart;

    [Tooltip("Show a highlight while the mouse is over this piece.")]
    [SerializeField] protected bool highlightable;

    [Tooltip("Object switched on while highlighted.")]
    public GameObject highlight;

    public BombPart Part => parentPart != null ? parentPart : parentPart = GetComponentInParent<BombPart>();

    public void SetHover(bool value) => mouseHover = value;

    public virtual void Highlight() => SetHighlight(true);
    public virtual void RemoveHighlight() => SetHighlight(false);

    private void SetHighlight(bool on)
    {
        if (highlight == null || (on && (!highlightable || disabled || Part == null || !Part.CanBeUsed))) return;
        highlight.SetActive(on);
    }

    protected virtual void Reset()
    {
        parentPart = GetComponentInParent<BombPart>();
    }
}
