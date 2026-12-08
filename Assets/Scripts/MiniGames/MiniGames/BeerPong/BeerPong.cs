using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static RuntimeSettings;

public class BeerPong : MiniGame
{
    #region Variables
    [Header("Gameplay Settings")]
    [Header("Throw Settings")]
    [SerializeField] private int chances;
    [SerializeField] private float baseStrenght;
    [SerializeField] private float strenghtModifier;
    [SerializeField] private float angle = 45f;
    public bool useQTE = true; // after finishing creating this feature im gonna change it into a state based trigger to suit the game events system we have

    [Header("AI Settings")]
    [SerializeField] private bool enableErrorMargins = true;
    [SerializeField] private Vector2 xErrorMarginRange = new Vector2(-0.05f, 0.05f);
    [SerializeField] private Vector2 zErrorMarginRange = new Vector2(-0.05f, 0.05f);

    [Header("Return-to-bomb flow")]
    [SerializeField, Min(0f)] private float susPerSecondWhileWaiting = 1f;
    [SerializeField, Min(0.1f)] private float susUpdateInterval = 1f;

    [Header("References")]
    [Header("UI References")]
    [SerializeField] private QTE qte; // Reference to the QTE script
    [SerializeField] private PullBack pullBack; // Reference to the PullBack script
    [SerializeField] private BeerPongStateManager stateManager;
    [SerializeField] private CanvasGroup shotsCanvasGroup;
    [SerializeField] private Image shotOne;
    [SerializeField] private Image shotTwo;
    
    [Header("Cup References")]
    [Tooltip("Cups that are closest to the player, NOT the ones they are shooting at.")]
    [SerializeField] private BeerPongCup[] playerCups;
    private Dictionary<int,Transform> playerCupsDict = new Dictionary<int,Transform>();
    private Dictionary<int,Transform> playerWonCups = new Dictionary<int,Transform>();

    [Tooltip("Cups that are closest to the AI, NOT the ones they are shooting at.")]
    [SerializeField] private BeerPongCup[] aiCups;
    private Dictionary<int,Transform> aiCupsDict = new Dictionary<int,Transform>();
    private Dictionary<int,Transform> aiWonCups = new Dictionary<int,Transform>();

    [Header("Ball References")]
    [SerializeField] private DraggableBall dragBall;
    [SerializeField] private PhysicsMaterial bounceMaterial; // Bouncy material for the ball
    
    [Header("Position References")]
    [SerializeField] private Transform aiBallPosition;

    [Header("Won Cup Area References")]
    [SerializeField] private BoxCollider playerWonCupsArea;
    [SerializeField] private BoxCollider aiWonCupsArea;
    
    private int shotsTaken;

    // ball miss monitoring
    private Coroutine activeMonitor;
    private Coroutine waitingForPlayerCoroutine;
    private bool isTransitioning = false;
    private bool shotInFlight; // safe gaurd in order to prevent one shot getting counted as several shots
    private bool isMinigameViewActive;
    private MiniGameSwitch miniGameSwitch;

    // line renderer future ball positions
    private Vector3[] futureBallPositions = new Vector3[10];

    #endregion

    #region Unity Methods
    void OnEnable()
    {
        GameEvents.OnRequestShowQTE += ShowQTE;
        GameEvents.OnRequestHideQTE += HideQTE;
        GameEvents.OnPingPongBallEnterCup += HandleCupWin;
        GameEvents.OnRequestHideLevelUI += HandleMinigameViewShown;
        GameEvents.OnRequestShowLevelUI += HandleBombViewShown;
    }

    void OnDisable()
    {
        GameEvents.OnRequestShowQTE -= ShowQTE;
        GameEvents.OnRequestHideQTE -= HideQTE;
        GameEvents.OnPingPongBallEnterCup -= HandleCupWin;
        GameEvents.OnRequestHideLevelUI -= HandleMinigameViewShown;
        GameEvents.OnRequestShowLevelUI -= HandleBombViewShown;

        if (activeMonitor != null)
        {
            StopCoroutine(activeMonitor);
        }

        if (waitingForPlayerCoroutine != null)
        {
            StopCoroutine(waitingForPlayerCoroutine);
        }
    }

    /// <summary>
    /// Enables the minigame controls and clears any pending player alert.
    /// </summary>
    private void HandleMinigameViewShown()
    {
        isMinigameViewActive = true;
        if (waitingForPlayerCoroutine != null)
        {
            StopCoroutine(waitingForPlayerCoroutine);
            waitingForPlayerCoroutine = null;
        }
        ClearPlayerAlert();
        ShowShotCount();
    }

    /// <summary>
    /// Disables the minigame shot display while the player is on the bomb.
    /// </summary>
    private void HandleBombViewShown()
    {
        isMinigameViewActive = false;
        HideShotCount();
    }

    private void Start()
    {
        if (stateManager == null)
        {
            stateManager = FindFirstObjectByType<BeerPongStateManager>();
        }

        if (stateManager == null)
        {
            Debug.LogError("[BeerPong] A BeerPongStateManager is required.");
            enabled = false;
            return;
        }

        miniGameSwitch = FindFirstObjectByType<MiniGameSwitch>();
        if (miniGameSwitch == null)
        {
            Debug.LogError("[BeerPong] A MiniGameSwitch is required for turn transitions.", this);
            enabled = false;
            return;
        }

        dragBall.SetBeerPong(this);
        foreach (BeerPongCup cup in playerCups)
        {
            playerCupsDict.Add(cup.GetID(), cup.transform);
        }
        foreach (BeerPongCup cup in aiCups)
        {
            aiCupsDict.Add(cup.GetID(), cup.transform);
        }
        HideQTE();
        HideShotCount();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            StartCoroutine(ResetMinigame(stateManager.CurrentState));
        }
        if (IsPlayerTurn() && dragBall.Rb.isKinematic)
        {
            CalculateFutureBall();
            dragBall.lineRenderer.positionCount = futureBallPositions.Length;
            dragBall.lineRenderer.SetPositions(futureBallPositions);
        }
        else if (dragBall.lineRenderer != null)
        {
            dragBall.lineRenderer.positionCount = 0;
        }
    }
    #endregion
    
    #region Turn Handling
    /// <summary>
    /// Applies the player's throw force, stops the throw QTE, and begins monitoring the ball.
    /// </summary>
    public void OnBallRelease()
    {
        if (!IsPlayerTurn() || shotInFlight)
        {
            return;
        }

        // Calculate throw direction and force based on mouse movement
        Vector3 throwDirection = (dragBall.transform.forward).normalized;
        float throwForce;
        if (useQTE)
        {
            throwForce = baseStrenght + strenghtModifier * qte.Strenght;
        }
        else
        {
            throwForce = baseStrenght + strenghtModifier * pullBack.Strenght;
        }
        
        dragBall.Rb.AddForce(throwDirection * throwForce, ForceMode.Impulse);
        qte.Stop();
        GameEvents.RequestCameraFOVChange(60f, false, 0.2f);
        Debug.Log("[BeerPong] Threw ball with force: " + throwForce);
        shotInFlight = true;
        activeMonitor = StartCoroutine(MonitorBall());
    }

    /// <summary>
    /// Reports a missed ball through the shared shot-resolution path.
    /// </summary>
    public void RegisterMissedShot()
    {
        ResolveShot(false);
    }

    /// <summary>
    /// Moves the ball to the AI side, selects a target cup, and performs the AI throw.
    /// </summary>
    private IEnumerator AIMoveTurn()
    {
        // okay for this im gonna have to emulate the player ball movement
        // given that the AI cant use a mouse
        float fixedY = 1.6f; // value taken from `DraggableBall`
        Sequence moveToAISideSequence = DOTween.Sequence();
        moveToAISideSequence.Append(dragBall.transform.DOMoveY(fixedY, 0.5f));
        moveToAISideSequence.Append(dragBall.transform.DOMove(aiBallPosition.position, 0.5f));
        
        yield return moveToAISideSequence.WaitForCompletion();
        isTransitioning = false;
        yield return new WaitForSeconds(1f);

        // random error margins should later be based on seeded values with these ranges maybe?
        float randomX = UnityEngine.Random.Range(xErrorMarginRange.x, xErrorMarginRange.y);
        float randomZ = UnityEngine.Random.Range(zErrorMarginRange.x, zErrorMarginRange.y);
        Vector3 errorMargin = new Vector3(randomX, 0, randomZ);

        var targetCupID = CalculateNearestCupNeighbour();

        Vector3 targetCupTransform = playerCupsDict[targetCupID].position;

        // i also think in the future the player should get to replay minigames and choose if they want to make the AI cracked kinda like FNAF
        if (!enableErrorMargins)
        {
            errorMargin = Vector3.zero;
        }
        Vector3 e_targetCupTransform = targetCupTransform + errorMargin;

        float cupHeight = 0.5f;

        e_targetCupTransform.y += cupHeight; // im adding the cup's height in order for the ball to hit the rim, rather than hit the bottom of the cup
        Vector3 requiredVel = CalculateDistanceToCup(dragBall.transform.position, e_targetCupTransform);
        Rigidbody ballRigidbody = dragBall.Rb;

        // firing sequence
        ballRigidbody.linearVelocity = Vector3.zero;
        ballRigidbody.angularVelocity = Vector3.zero;
        ballRigidbody.isKinematic = false;
        ballRigidbody.useGravity = true;
        Debug.Log($"[BeerPong] AI is shooting at cup ID: {targetCupID}, with a vel of {requiredVel}, with error margin: {errorMargin}");
        shotInFlight = true;
        ballRigidbody.AddForce(requiredVel, ForceMode.VelocityChange);
        activeMonitor = StartCoroutine(MonitorBall());
    }
    #endregion

    #region Win/Loss Handling
    /// <summary>
    /// Records a successful cup hit, moves the cup to the winning area, and advances the turn.
    /// </summary>
    /// <param name="ID">The identifier of the cup that was hit.</param>
    /// <param name="cupTransform">The transform of the cup that was hit.</param>
    private void HandleCupWin(int ID, Transform cupTransform)
    {
        if (!shotInFlight || isTransitioning || cupTransform == null)
        {
            return;
        }

        Dictionary<int, Transform> targetCups =
            stateManager.CurrentState == BeerPongMinigameStates.PlayerTurn ? aiCupsDict : playerCupsDict;
        Dictionary<int, Transform> wonCups =
            stateManager.CurrentState == BeerPongMinigameStates.PlayerTurn ? playerWonCups : aiWonCups;
        BoxCollider wonCupsArea =
            stateManager.CurrentState == BeerPongMinigameStates.PlayerTurn ? playerWonCupsArea : aiWonCupsArea;

        if (!targetCups.TryGetValue(ID, out Transform expectedCup) || expectedCup != cupTransform)
        {
            return;
        }

        targetCups.Remove(ID);
        wonCups.Add(ID, cupTransform);
        PositionWonCup(cupTransform, wonCupsArea, wonCups.Count - 1, wonCups.Count);

        if (cupTransform.TryGetComponent<Collider>(out Collider cupCollider))
        {
            cupCollider.enabled = false;
        }

        ResolveShot(true);
    }

    /// <summary>
    /// Resolves one scored or missed shot and advances the turn after the second attempt.
    /// </summary>
    private void ResolveShot(bool scored)
    {
        if (!shotInFlight || isTransitioning)
        {
            return;
        }

        shotInFlight = false;
        isTransitioning = true;
        if (activeMonitor != null)
        {
            StopCoroutine(activeMonitor);
            activeMonitor = null;
        }

        if (!scored)
        {
            GameEvents.PingPongBallMissedCup();
        }

        Image shotIndicator = shotsTaken == 0 ? shotOne : shotTwo;
        if (shotIndicator != null)
        {
            shotIndicator.color = scored ? Color.green : Color.red;
        }

        shotsTaken++;
        BeerPongMinigameStates nextState = stateManager.CurrentState;
        if (shotsTaken >= 2)
        {
            shotsTaken = 0;
            ResetShotIndicators();
            nextState = stateManager.CurrentState == BeerPongMinigameStates.PlayerTurn
                ? BeerPongMinigameStates.AITurn
                : BeerPongMinigameStates.PlayerTurn;
        }

        StartCoroutine(ResetMinigame(nextState));
    }

    /// <summary>
    /// Waits for the ball to settle and reports a miss if no cup hit is received in time.
    /// </summary>
    private IEnumerator MonitorBall()
    {
        yield return new WaitForSeconds(1f); // give leway for flight time
        float totalTime = 0f;
        while (totalTime < 3f){
            if (dragBall.Rb.linearVelocity.sqrMagnitude < 0.05f && dragBall.Rb.angularVelocity.sqrMagnitude < 0.05f)
            {
                RegisterMissedShot();
                yield break;
            }
            totalTime += Time.deltaTime;
            yield return null;
        }
        RegisterMissedShot();
    }
    #endregion

    #region AI Logic
    // i'd like to point out that the functions are placed in their execution order
    /// <summary>
    /// Selects the player cup with the most nearby neighbors, using distance as a tie-breaker.
    /// </summary>
    private int CalculateNearestCupNeighbour()
    {
        // key value pair is ID, score
        Dictionary<int, int> cupScoreMap = new Dictionary<int, int>();
        var radius = 0.15f;

        foreach (KeyValuePair<int, Transform> cupOne in playerCupsDict)
        {
            cupScoreMap.Add(cupOne.Key, 0);
            foreach (KeyValuePair<int, Transform> cupTwo in playerCupsDict)
            {
                Debug.Log($"Comparing cup with ID: {cupOne.Key} againt: {cupTwo.Key}");
                if (cupOne.Key == cupTwo.Key)
                {
                    continue;
                }
                else
                {
                    var distance = cupOne.Value.position - cupTwo.Value.position;
                    var magnitueOfDistance = distance.magnitude;

                    if (magnitueOfDistance <= radius)
                    {
                        cupScoreMap[cupOne.Key]++;
                    }
                }
            }
        }

        var highestScore = -1;
        int targetID = 0;
        foreach (KeyValuePair<int, int> cup in cupScoreMap)
        {
            if (cup.Value > highestScore)
            {
                targetID = cup.Key;
                highestScore = cup.Value;
            } 
            // for ties, im doing what i would do in beer pong if i ever played and going for the easiest shot
            // which is what cup is closest
            else if (cup.Value == highestScore)
            {
                var targetIDPosition_BallPosition = playerCupsDict[targetID].position - aiBallPosition.position;
                var currentCupIDPosition_BallPosition = playerCupsDict[cup.Key].position - aiBallPosition.position;

                if (currentCupIDPosition_BallPosition.magnitude < targetIDPosition_BallPosition.magnitude)
                {
                    targetID = cup.Key;
                }
            }
        }
        return targetID;
    }

    /// <summary>
    /// Places a scored cup in a centered rack within its designated area.
    /// </summary>
    private void PositionWonCup(Transform cup, BoxCollider area, int cupIndex, int cupCount)
    {
        if (area == null)
        {
            Debug.LogError("[BeerPong] A won-cup area is not assigned.", this);
            return;
        }

        Bounds bounds = area.bounds;
        const int columns = 3;
        int rows = Mathf.CeilToInt(cupCount / (float)columns);
        int row = cupIndex / columns;
        int column = cupIndex % columns;
        int cupsInRow = Mathf.Min(columns, cupCount - row * columns);

        float spacingX = bounds.size.x / columns;
        float spacingZ = bounds.size.z / columns;
        float x = bounds.center.x + (column - (cupsInRow - 1) * 0.5f) * spacingX;
        float z = bounds.center.z + (row - (rows - 1) * 0.5f) * spacingZ;
        cup.position = new Vector3(x, cup.position.y, z);
    }

    /// <summary>
    /// Resets both shot indicators when a turn is complete.
    /// </summary>
    private void ResetShotIndicators()
    {
        if (shotOne != null)
        {
            shotOne.color = Color.white;
        }
        if (shotTwo != null)
        {
            shotTwo.color = Color.white;
        }
    }

    /// <summary>
    /// Calculates the velocity required to launch the ball toward a cup at the configured angle.
    /// </summary>
    /// <param name="startPosition">The starting world position of the ball.</param>
    /// <param name="targetPosition">The target world position for the ball.</param>
    private Vector3 CalculateDistanceToCup(Vector3 startPosition, Vector3 targetPosition)
    {
        float verticalDistance = targetPosition.y - startPosition.y;

        Vector3 distance = targetPosition - startPosition;
        distance.y = 0f;

        var horizontalDistance = distance.magnitude;

        var flatDirection = distance.normalized;
        var forwardVector = flatDirection * Mathf.Cos(Mathf.Deg2Rad * angle);
        var upwardsVector = Vector3.up * Mathf.Sin(Mathf.Deg2Rad * angle);
        var finalDirectionVector = forwardVector + upwardsVector;

        float requiredSpeed = CalculateVelocity(horizontalDistance, verticalDistance);
        var finalVelocity = requiredSpeed * finalDirectionVector;
        return finalVelocity;
    }

    // this is just the kinematic equaiton :D
    /// <summary>
    /// Calculates the launch speed needed to cover a horizontal and vertical distance.
    /// </summary>
    /// <param name="x">The horizontal distance to the target.</param>
    /// <param name="y">The vertical distance to the target.</param>
    private float CalculateVelocity(float x, float y)
    {
        // when im in an anti-magic number competition and my opponent is myself
        var tan = Mathf.Tan(Mathf.Deg2Rad * angle);
        var cos = Mathf.Cos(Mathf.Deg2Rad * angle);
        var gravity = Mathf.Abs(Physics.gravity.y);

        var velocity = Mathf.Sqrt(
            gravity * Mathf.Pow(x, 2) 
            / 
            (2 * Mathf.Pow(cos, 2) * (x * tan - y) )
        );

        return velocity;
    }
    #endregion
    /// <summary>
    /// Determines whether the player can currently aim and throw the ball.
    /// </summary>
    public bool IsPlayerTurn()
    {
        return isMinigameViewActive
            && stateManager != null
            && stateManager.CurrentState == BeerPongMinigameStates.PlayerTurn
            && !isTransitioning
            && !shotInFlight;
    }
    /// <summary>
    /// Resets the ball, starts the next turn, and launches the AI turn when requested.
    /// </summary>
    /// <param name="beerState">The state to apply after the reset completes.</param>
    public IEnumerator ResetMinigame(BeerPongMinigameStates beerState)
    {
        BeerPongMinigameStates previousState = stateManager.CurrentState;
        dragBall.transform.rotation = Quaternion.Euler(-30, 0, 0);
        dragBall.ResetMiniGame();

        Sequence resetSequence = DOTween.Sequence();
        if (beerState == BeerPongMinigameStates.PlayerTurn)
        {
            resetSequence.Append(dragBall.transform.DOMove(dragBall.ballStartPosition, 0.75f));
            yield return resetSequence.WaitForCompletion();
            isTransitioning = false;
        }
        qte.Start();

        GameEvents.ChangeBeerPongState(beerState);
        
        if (beerState == BeerPongMinigameStates.AITurn)
        {
            miniGameSwitch.OnClickSwitchToMainGame();
            StartCoroutine(AIMoveTurn());
        }
        else if (previousState == BeerPongMinigameStates.AITurn)
        {
            SendPlayerAlert();
            waitingForPlayerCoroutine = StartCoroutine(WaitForPlayerReturn());
        }
        
    }

    /// <summary>
    /// Adds sus at a fixed interval until the player returns to Beer Pong.
    /// </summary>
    private IEnumerator WaitForPlayerReturn()
    {
        float interval = Mathf.Max(0.1f, susUpdateInterval);
        while (!isMinigameViewActive
            && stateManager.CurrentState == BeerPongMinigameStates.PlayerTurn)
        {
            yield return new WaitForSeconds(interval);
            if (!isMinigameViewActive
                && stateManager.CurrentState == BeerPongMinigameStates.PlayerTurn
                && susPerSecondWhileWaiting > 0f)
            {
                SusMeterManager.AddSus(susPerSecondWhileWaiting * interval);
            }
        }

        waitingForPlayerCoroutine = null;
    }

    #region UI & State
    /// <summary>
    /// Displays the throw timing interface.
    /// </summary>
    private void ShowQTE()
    {
        qte.enabled = true;
        pullBack.enabled = true;
        Debug.Log("[BeerPong] Showing QTE and PullBack UI.");
    }

    /// <summary>
    /// Hides the throw timing interface.
    /// </summary>
    private void HideQTE()
    {
        qte.enabled = false;
        pullBack.enabled = false;
        Debug.Log("[BeerPong] Hiding QTE and PullBack UI.");
    }

    /// <summary>
    /// Fades in the shot count interface.
    /// </summary>
    private void ShowShotCount()
    {
        GameEvents.RequestFadeInUIElement(defaultTweenDuration, shotsCanvasGroup);
    }
    /// <summary>
    /// Fades out the shot count interface.
    /// </summary>
    private void HideShotCount()
    {
        GameEvents.RequestFadeOutUIElement(defaultTweenDuration, shotsCanvasGroup);
    }

    /// <summary>
    /// Calculates several future positions for the ball using its current throw direction and force. Intended for LineRenderer.
    /// </summary>
    public void CalculateFutureBall()
    {
        var startPosition = dragBall.transform.position;
        var timeInterval = 0.1f;
        Vector3 throwDirection = (dragBall.transform.forward).normalized;
        float throwForce;
        if (useQTE)
        {
            throwForce = baseStrenght + strenghtModifier * qte.Strenght;
        }
        else
        {
            throwForce = baseStrenght + strenghtModifier * pullBack.Strenght;
        }
        
        for (int i = 0; i <= futureBallPositions.Length - 1; i++){
            
            var simulatedTime = i * timeInterval;

            var initialVelocity = (throwDirection * throwForce) * simulatedTime;

            var gravity = 0.5f * (Physics.gravity * Mathf.Pow(simulatedTime, 2));

            var calculatedFuturePosition = startPosition + initialVelocity + gravity;
            futureBallPositions[i] = calculatedFuturePosition;
        }
    }
    #endregion
}
