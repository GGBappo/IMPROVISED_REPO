using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Base class for every clickable thing on a bomb.
///
/// Life of a part:   Locked  --Unlock()-->  Open  --right item / click-->  Solved
///
/// Using a part runs the same checks every time, in this order:
///   1. Is it open (not locked, not solved)?
///   2. If it has sub-pieces (wires, symbols), is the mouse on one?
///   3. Is the item right? If not: strike.
///   4. TryUse(): the part's own rule. This is the only thing a new part type has to write.
/// </summary>
public abstract class BombPart : MonoBehaviour
{
    #region Inspector

    [Tooltip("The group this part belongs to.")]
    [SerializeField] protected BombFragmentManager fragment;

    [NonReorderable]
    [Tooltip("Item actions that work on this part. An item works if it has at least ONE of these.")]
    public ItemActionType[] compatibleItems;

    [Tooltip("Use with a bare mouse click, no item needed.")]
    public bool interactByClick;

    [Tooltip("Stays locked when its group unlocks. Something else has to unlock it (a Part Rule or an event).")]
    public bool selfLocked = false;

    [Tooltip("Optional lock animator. Gets the bool 'IsLocked'.")]
    [SerializeField] protected Animator lockAnim;

    [Tooltip("Show a highlight while the mouse is over this part.")]
    [SerializeField] protected bool highlightable;

    [Tooltip("Object switched on while highlighted.")]
    public GameObject highlight;

    [Tooltip("A wrong item or wrong answer costs a strike.")]
    [SerializeField] private bool sendStrikeOnWrongItem = true;

    [Tooltip("When this part is solved.")]
    public UnityEvent onPartSolved = new UnityEvent();

    [Tooltip("When this part unlocks.")]
    public UnityEvent onPartUnlocked = new UnityEvent();

    [Tooltip("When the player gets it wrong.")]
    public UnityEvent onPartWrongItem = new UnityEvent();

    #endregion

    #region State

    public bool isSolved { get; protected set; }
    public bool isLocked { get; protected set; } = true;
    [HideInInspector] public bool isHighlighted;

    /// <summary> Open and waiting for the player. </summary>
    public bool CanBeUsed => !isLocked && !isSolved;
    public BombFragmentManager Fragment => fragment;

    protected BombTimer timer;
    private bool strikeHooked;

    #endregion

    #region Using the part

    /// <summary> What the player did, after all the standard checks passed. </summary>
    public readonly struct PartUse
    {
        /// <summary> Actions offered by the item, or [Empty] for a bare click. </summary>
        public readonly ItemActionType[] Actions;
        /// <summary> Index of the sub-piece under the mouse, or -1 if the part has none. </summary>
        public readonly int Element;

        public PartUse(ItemActionType[] actions, int element)
        {
            Actions = actions;
            Element = element;
        }
    }

    /// <summary> Sub-pieces the mouse must be on (wires, symbols). Leave null for a one-piece part. </summary>
    protected virtual PartElement[] Elements => null;

    /// <summary> Called by clicks and dropped items. Returns true if the part reacted. </summary>
    public virtual bool OnItemUsed(ItemActionType[] itemActions)
    {
        var ctx = new UseContext { itemActions = itemActions, elements = Elements };
        if (!UseBase(ref ctx)) return false;
        return TryUse(new PartUse(itemActions, ctx.elements != null ? ctx.hoveredIndex : -1));
    }

    /// <summary>
    /// The part's own rule. Call Solve() when it is complete, Strike() if the player got it wrong.
    /// </summary>
    protected virtual bool TryUse(PartUse use) => false;

    /// <summary> True when at least one offered action is in compatibleItems. </summary>
    protected bool IsCompatible(ItemActionType[] itemActions)
    {
        return itemActions != null && compatibleItems != null && itemActions.Any(compatibleItems.Contains);
    }

    /// <summary> The player got it wrong. </summary>
    protected void Strike() => onPartWrongItem?.Invoke();

    #endregion

    #region Older part types (kept so parts on other branches still compile)

    protected struct UseContext
    {
        public ItemActionType[] itemActions;
        public PartElement[] elements;
        public int hoveredIndex;
    }

    /// <summary> The standard checks. New parts don't need this: override TryUse instead. </summary>
    protected bool UseBase(ref UseContext ctx)
    {
        if (!CanBeUsed) return false;

        if (ctx.elements != null)
        {
            int hovered = Array.FindIndex(ctx.elements, e => e != null && e.mouseHover && !e.disabled);
            if (hovered < 0) return false;
            ctx.hoveredIndex = hovered;
        }

        if (ctx.itemActions != null && !IsCompatible(ctx.itemActions))
        {
            Strike();
            return false;
        }
        return true;
    }

    #endregion

    #region Highlighting

    public virtual void Highlight() => SetHighlight(true);
    public virtual void RemoveHighlight() => SetHighlight(false);

    private void SetHighlight(bool on)
    {
        if (highlight == null || (on && (!highlightable || !CanBeUsed))) return;
        highlight.SetActive(on);
        isHighlighted = on;
    }

    #endregion

    #region Locking and solving

    public virtual void InitializePart()
    {
        timer = FindAnyObjectByType<BombTimer>();

        if (sendStrikeOnWrongItem && !strikeHooked && timer != null)
        {
            onPartWrongItem.AddListener(timer.RegisterStrike);
            strikeHooked = true;
        }
    }

    public virtual void Unlock()
    {
        isLocked = false;
        if (lockAnim != null) lockAnim.SetBool("IsLocked", false);
        if (interactByClick && (compatibleItems == null || !compatibleItems.Contains(ItemActionType.Empty)))
        {
            compatibleItems = new[] { ItemActionType.Empty };
        }
        onPartUnlocked?.Invoke();
    }

    /// <summary> Lock without any animation or event. </summary>
    public virtual void SilentLock() => isLocked = true;

    protected virtual void Solve()
    {
        RemoveHighlight();
        isSolved = true;
        SilentLock();
        onPartSolved?.Invoke();
    }

    /// <summary> Solve from outside: Part Rules, events and the inspector test button. </summary>
    public void ForceSolve()
    {
        if (!isSolved) Solve();
    }

    #endregion

    #region Editor

    protected virtual void Reset()
    {
        fragment = GetComponentInParent<BombFragmentManager>();
    }

    #endregion
}
