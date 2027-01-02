using UnityEngine;

/// <summary>
/// Optional add-on: show/hide objects and play sounds as a part changes,
/// without writing a new part type. Put it next to any part.
/// </summary>
[AddComponentMenu("Improv/Bomb/Part Feedback")]
public class PartFeedback : MonoBehaviour
{
    [Tooltip("The part to react to. Empty = the part on this object.")]
    [SerializeField] BombPart part;

    [Header("Status objects (for example red and green lamps)")]
    [SerializeField] GameObject[] shownWhileLocked;
    [SerializeField] GameObject[] shownWhileOpen;
    [SerializeField] GameObject[] shownWhenSolved;

    [Header("Sounds")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip unlockSound;
    [SerializeField] AudioClip solveSound;
    [SerializeField] AudioClip wrongSound;

    private int shown = -1;

    private void Awake()
    {
        if (part == null) part = GetComponent<BombPart>();
    }

    private void OnEnable()
    {
        if (part == null) return;
        part.onPartUnlocked.AddListener(PlayUnlock);
        part.onPartSolved.AddListener(PlaySolve);
        part.onPartWrongItem.AddListener(PlayWrong);
    }

    private void OnDisable()
    {
        if (part == null) return;
        part.onPartUnlocked.RemoveListener(PlayUnlock);
        part.onPartSolved.RemoveListener(PlaySolve);
        part.onPartWrongItem.RemoveListener(PlayWrong);
    }

    // Read the state instead of relying on events: locking has none.
    private void LateUpdate()
    {
        if (part == null) return;

        int state = part.isSolved ? 2 : part.isLocked ? 0 : 1;
        if (state == shown) return;
        shown = state;

        Show(shownWhileLocked, false);
        Show(shownWhileOpen, false);
        Show(shownWhenSolved, false);
        Show(state == 0 ? shownWhileLocked : state == 1 ? shownWhileOpen : shownWhenSolved, true);
    }

    private static void Show(GameObject[] objects, bool on)
    {
        if (objects == null) return;
        foreach (GameObject o in objects)
        {
            if (o != null) o.SetActive(on);
        }
    }

    private void PlayUnlock() => Play(unlockSound);
    private void PlaySolve() => Play(solveSound);
    private void PlayWrong() => Play(wrongSound);

    private void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    private void Reset()
    {
        part = GetComponent<BombPart>();
        audioSource = GetComponent<AudioSource>();
    }
}
