using UnityEngine;
using TMPro;

public abstract class MiniGame : MonoBehaviour
{

    [Header("Sus Meter Settings")]
    public float SusMeter = 0f; // Current value of the sus meter
    [SerializeField] private GameObject susMeterUI; // Reference to the sus meter UI GameObject

    [Header("Alert Settings")]
    public bool isAlertActive = false;
    public float alertDuration = 5f; // Duration for which the alert is active
    public float alertCooldown = 10f; // Cooldown before the next alert can be sent
    [SerializeField] private GameObject alertIcon; // Reference to the alert icon GameObject

    [Header("Budget Manager Settings")]
    [SerializeField] private BudgetManager budgetManager; // Reference to the BudgetManager script
    private int moneyGained = 30; // Amount of money gained on win
    private int moneyLost = 15; // Amount of money lost on loss

    /// <summary>
    /// Shows the player alert icon, creating a default exclamation mark when needed.
    /// </summary>
    public void SendPlayerAlert()
    {
        EnsureAlertIcon();
        isAlertActive = true;
        if (alertIcon != null)
        {
            alertIcon.SetActive(true);
        }
        // Implement logic to send an alert to the player
        Debug.Log("Player alert sent.");
    }

    /// <summary>
    /// Hides the player alert icon and clears its active state.
    /// </summary>
    protected void ClearPlayerAlert()
    {
        isAlertActive = false;
        if (alertIcon != null)
        {
            alertIcon.SetActive(false);
        }
    }

    /// <summary>
    /// Creates a screen-space exclamation mark when no alert icon is assigned.
    /// </summary>
    private void EnsureAlertIcon()
    {
        if (alertIcon != null)
        {
            return;
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[MiniGame] Cannot show player alert because no Canvas exists.", this);
            return;
        }

        GameObject alertObject = new GameObject(
            "Beer Pong Alert",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        RectTransform alertRect = alertObject.GetComponent<RectTransform>();
        // parent to the active canvas so the alert stays in screen space during camera movement.
        alertRect.SetParent(canvas.transform, false);

        // anchor to the top center so its position adapts to different screen resolutions.
        alertRect.anchorMin = new Vector2(0.5f, 1f);
        alertRect.anchorMax = new Vector2(0.5f, 1f);
        alertRect.pivot = new Vector2(0.5f, 1f);
        alertRect.anchoredPosition = new Vector2(0f, -40f);
        alertRect.sizeDelta = new Vector2(100f, 100f);

        TextMeshProUGUI alertText = alertObject.GetComponent<TextMeshProUGUI>();
        alertText.text = "!";
        alertText.color = Color.red;
        alertText.fontSize = 96f;
        alertText.alignment = TextAlignmentOptions.Center;
        // let pointer input pass through to the controls beneath the alert.
        alertText.raycastTarget = false;
        if (alertText.font == null && TMP_Settings.defaultFontAsset != null)
        {
            // use the project's default font when no font was supplied by the canvas.
            alertText.font = TMP_Settings.defaultFontAsset;
        }

        alertIcon = alertObject;
        alertIcon.SetActive(false);
    }

    public void UpdateSusMeter(float value)
    {
        SusMeter += value;
        // Implement logic to update the sus meter UI
        Debug.Log($"Sus Meter updated: {SusMeter}");
    }

    public void OnWin()
    {
        budgetManager.AddBudget(moneyGained);
    }
    public void OnLoss()
    {
        budgetManager.AddBudget(-moneyLost);
    }
}
