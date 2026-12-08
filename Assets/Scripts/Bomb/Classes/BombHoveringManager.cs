using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BombHoveringManager : MonoBehaviour
{
    public Camera mainCamera;
    public LayerMask bombPartMask;
    public LayerMask partElementMask;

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

        CheckBombPart();
        CheckPartElement();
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

    private void CheckBombPart()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, bombPartMask))
        {
            BombPart part = hit.collider.GetComponentInParent<BombPart>();

            if (part != null)
            {
                if (hoveredBombPart != part)
                {
                    if (hoveredBombPart != null)
                    {
                        hoveredBombPart.RemoveHighlight();
                    }

                    hoveredBombPart = part;
                    part.Highlight();
                }
                return;
            }
        }

        if (hoveredBombPart != null)
        {
            hoveredBombPart.RemoveHighlight();
            hoveredBombPart = null;
        }
    }

    private void CheckPartElement()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, partElementMask))
        {
            PartElement partElement = hit.collider.GetComponent<PartElement>();

            if (partElement != null)
            {
                if (hoveredPartElement != partElement)
                {
                    if (hoveredPartElement != null)
                    {
                        hoveredPartElement.RemoveHighlight();
                        hoveredPartElement.SetHover(false);
                    }

                    hoveredPartElement = partElement;
                    partElement.Highlight();
                    partElement.SetHover(true);
                }
                return;
            }
        }

        if (hoveredPartElement != null)
        {
            hoveredPartElement.RemoveHighlight();
            hoveredPartElement.SetHover(false);
            hoveredPartElement = null;
        }
    }
}