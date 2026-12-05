using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class SusMeterManager : MonoBehaviour
{
    #region Constants and Fields
    private const float MaximumSus = 100f; // im thinking of exposing this and allowing for clothes to also change maxes...
    private const float DegradationUpdateInterval = 0.1f;
    private const float GainTweenDuration = 0.35f;

    private static SusMeterManager instance;

    [Header("UI Reference")]
    [SerializeField] private Slider susSlider;
    
    [Header("Multipliers")]
    /// The multiplier applied to all sus gains. This can be modified by clothing buffs,
    /// or other game mechanics. This is set to 1 by default, given that there are no
    /// multipliers towards sus gain naturally.
    [SerializeField, Min(0f)] private float susGainMultiplier = 1f;

    /// <summary>
    /// The multiplier applied to the rate at which sus degrades over time. This can be modified by clothing buffs,
    /// or other game mechanics. 
    /// </summary>
    [SerializeField, Min(0f)] private float baseDegradationPerSecond = 0.05f;
    [SerializeField, Min(0f)] private float degradationGrowthRate = 0.01f;
    [SerializeField, Min(0f)] private float degradationMultiplier = 1f;

    [Header("Minigame specific sus gains")]
    [Header("Beer Pong")]
    [SerializeField, Min(0f)] private float susPerPingPongMiss = MaximumSus / 3f;

    private float elapsedLevelTime;
    private float degradationUpdateTime;

    public static float SusValue { get; private set; }

    // we'll expose these values in the event we want to change them
    // from sources that are not clothing buffs like game mode events
    // the set will always validate if the number is non-negative and finite
    public static float SusGainMultiplier
    {
        get => GetInstance().susGainMultiplier;
        set => GetInstance().susGainMultiplier = ValidateNonNegative(value, nameof(value));
    }

    public static float DegradationMultiplier
    {
        get => GetInstance().degradationMultiplier;
        set => GetInstance().degradationMultiplier = ValidateNonNegative(value, nameof(value));
    }
    #endregion

    private void Awake()
    {
        // on wake we'll set all values to their defaults
        // when we have saves we'll change this to load everything!
        SusValue = 0f;
        elapsedLevelTime = 0f;
        degradationUpdateTime = 0f;

        if (susSlider == null)
        {
            Debug.LogError("Assign a Slider to SusMeterManager.", this);
            return;
        }

        susSlider.minValue = 0f;
        susSlider.maxValue = MaximumSus;
        susSlider.wholeNumbers = false;
        susSlider.interactable = false;
        susSlider.value = SusValue;
    }

    private void OnEnable()
    {
        if (instance != null && instance != this)
        {
            Debug.LogError("Only one SusMeterManager can be active at a time.", this);
            enabled = false;
            return;
        }
        instance = this;
        GameEvents.OnPingPongBallMissedCup += HandleMiss;
    }

    private void OnDisable()
    {
        GameEvents.OnPingPongBallMissedCup -= HandleMiss;
        if (instance == this){
            instance = null;
        }

        if (susSlider != null){
            susSlider.DOKill();
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        elapsedLevelTime += deltaTime;
        degradationUpdateTime += deltaTime;

        if (SusValue <= 0f || deltaTime <= 0f || degradationMultiplier <= 0f){
            return;
        }

        // degradation is calculated via an exponential function
        float exponent = Mathf.Min(degradationGrowthRate * elapsedLevelTime, 80f);
        float degradationRate = baseDegradationPerSecond * Mathf.Exp(exponent) *
            degradationMultiplier;
        SusValue = Mathf.Max(0f, SusValue - degradationRate * deltaTime);

        if (degradationUpdateTime >= DegradationUpdateInterval || SusValue <= 0f)
        {
            degradationUpdateTime = 0f;
            TweenSlider(SusValue, DegradationUpdateInterval, Ease.Linear);
        }
    }

    public static void AddSus(float amount)
    {
        // check if the amount is valid (not NaN, not Infinity, and non-negative)
        if (float.IsNaN(amount) || float.IsInfinity(amount) || amount < 0f){
            throw new ArgumentOutOfRangeException(nameof(amount), "Sus gain must be a finite, non-negative value.");
        }

        SusMeterManager manager = GetInstance();

        // if clothes play a role in sus gain
        // we'll change the multiplier's value
        // else we'll leave it alone and keep it at 1
        float clothingMultiplier = 1f;
        Clothing_SO clothing = GameSessionData.equippedClothing;

        if (clothing != null && clothing.buffType == BuffType.Sus){
            clothingMultiplier = Mathf.Max(0f, 1f + clothing.buffAmount / 100f);
        }

        SusValue = Mathf.Clamp(
            SusValue + amount * manager.susGainMultiplier * clothingMultiplier,
            0f,
            MaximumSus);
        
        // tweeeeen!
        TweenSlider(SusValue, GainTweenDuration, Ease.OutQuad);

        // game over
        if (SusValue >= MaximumSus)
        {
            GameEvents.RequestShowGameOverScreen();            
        }
    }

    private static void HandleMiss()
    {
        AddSus(GetInstance().susPerPingPongMiss);
    }

    private static void TweenSlider(float value, float duration, Ease ease)
    {
        Slider slider = GetInstance().susSlider;
        if (slider == null){
            return;
        }

        slider.DOKill();
        slider.DOValue(value, duration).SetEase(ease);
    }

    private static SusMeterManager GetInstance()
    {
        if (instance == null || !instance.isActiveAndEnabled){
            throw new InvalidOperationException("No active SusMeterManager is available in this level.");
        }

        return instance;
    }

    private static float ValidateNonNegative(float value, string parameterName)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f){
            throw new ArgumentOutOfRangeException(parameterName, "Multiplier must be a finite, non-negative value.");
        }

        return value;
    }
}