using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BombHoveringManager : MonoBehaviour
{
    public Camera mainCamera;
    public LayerMask bombPartMask;
    public LayerMask partElementMask;

    [Tooltip("How near the cursor has to be to a small target, in pixels on a 900-high screen.")]
    [SerializeField] float pickRadius = 14f;

    static public BombPart hoveredBombPart;
    static public PartElement hoveredPartElement;

    /// <summary> The verb set a bare mouse click offers. </summary>
    private static readonly ItemActionType[] bareClickActions = { ItemActionType.Empty };
    private bool canInteractWithBomb = true;

    /// <summary>
    /// Subscribes to level-view changes to control bomb interaction.
    /// </summary>
    private void OnEnable()
    {
        GameEvents.OnRequestHideLevelUI += DisableBombInteraction;
        GameEvents.OnRequestShowLevelUI += EnableBombInteraction;
    }

    /// <summary>
    /// Unsubscribes from view changes and clears current hover state.
    /// </summary>
    private void OnDisable()
    {
        GameEvents.OnRequestHideLevelUI -= DisableBombInteraction;
        GameEvents.OnRequestShowLevelUI -= EnableBombInteraction;
        ClearHoveredTargets();
    }

    void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
    }

    void Update()
    {
        if (!canInteractWithBomb)
        {
            ClearHoveredTargets();
            return;
        }

        Pick(mainCamera, Input.mousePosition, bombPartMask | partElementMask,
             pickRadius * Screen.height / 900f, out BombPart part, out PartElement element);
        Hover(part, element);
        if (Input.GetMouseButtonDown(0) && hoveredBombPart != null && hoveredBombPart.interactByClick)
        {
            hoveredBombPart.OnItemUsed(bareClickActions);
        }
    }

    /// <summary>
    /// Disables bomb interactions and clears highlighted targets.
    /// </summary>
    private void DisableBombInteraction()
    {
        canInteractWithBomb = false;
        ClearHoveredTargets();
    }

    /// <summary>
    /// Enables bomb interactions when the bomb view is active.
    /// </summary>
    private void EnableBombInteraction()
    {
        canInteractWithBomb = true;
    }

    /// <summary>
    /// Clears hovered bomb parts and their highlights.
    /// </summary>
    private static void ClearHoveredTargets()
    {
        if (hoveredBombPart != null)
        {
            hoveredBombPart.RemoveHighlight();
        }
        hoveredBombPart = null;

        if (hoveredPartElement != null)
        {
            hoveredPartElement.RemoveHighlight();
            hoveredPartElement.SetHover(false);
        }
        hoveredPartElement = null;
    }

    private static readonly RaycastHit[] hits = new RaycastHit[32];

    /// <summary>
    /// What the cursor is on. An exact hit wins. Otherwise the nearest thing within
    /// the radius, so thin wires and small keys do not need pixel-perfect aim.
    /// Only the piece belonging to the top-most part can be picked, so covers block what is under them.
    /// </summary>
    public static bool Pick(Camera cam, Vector2 point, int mask, float radius, out BombPart part, out PartElement element)
    {
        for (int ring = 0; ring <= 2; ring++)
        {
            int samples = ring == 0 ? 1 : 8 * ring;
            for (int i = 0; i < samples; i++)
            {
                float angle = i * Mathf.PI * 2f / samples;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * ring / 2f);
                if (PickExact(cam.ScreenPointToRay(point + offset), mask, out part, out element)) return true;
            }
        }

        part = null;
        element = null;
        return false;
    }

    private static bool PickExact(Ray ray, int mask, out BombPart part, out PartElement element)
    {
        part = null;
        element = null;
        int count = Physics.RaycastNonAlloc(ray, hits, 100f, mask);
        System.Array.Sort(hits, 0, count, ByDistance);

        for (int i = 0; i < count; i++)
        {
            PartElement piece = hits[i].collider.GetComponentInParent<PartElement>();
            if (part == null) part = piece != null ? piece.Part : hits[i].collider.GetComponentInParent<BombPart>();
            if (piece != null && !piece.disabled && piece.Part == part)
            {
                element = piece;
                break;
            }
        }
        return part != null;
    }

    private static readonly IComparer<RaycastHit> ByDistance =
        Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

    private static void Hover(BombPart part, PartElement element)
    {
        if (hoveredBombPart != part && hoveredBombPart != null) hoveredBombPart.RemoveHighlight();
        hoveredBombPart = part;

        if (hoveredPartElement != element && hoveredPartElement != null)
        {
            hoveredPartElement.RemoveHighlight();
            hoveredPartElement.SetHover(false);
        }
        hoveredPartElement = element;

        // Every frame, so a part that unlocks under the cursor lights up straight away.
        if (part != null) part.Highlight();
        if (element != null)
        {
            element.SetHover(true);
            element.Highlight();
        }
    }
}