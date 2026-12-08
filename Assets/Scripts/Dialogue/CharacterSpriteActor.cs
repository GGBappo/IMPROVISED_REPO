using DG.Tweening;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class CharacterSpriteActor : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;

    public DialogueCharacter Character { get; private set; }
    public CharacterFeeling Feeling { get; private set; }
    public Sprite CurrentSprite => spriteRenderer != null ? spriteRenderer.sprite : null;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        var spriteShader = Shader.Find("Sprites/Default");
        if (spriteShader == null)
        {
            Debug.LogError("[CharacterSpriteActor] Could not find the 'Sprites/Default' shader. The actor cannot render until a supported sprite shader is available.");
        }
        else
        {
            spriteRenderer.sharedMaterial = new Material(spriteShader);
        }

        spriteRenderer.color = Color.white;
        spriteRenderer.sortingOrder = 1000;
    }

    public void SetCharacter(DialogueCharacter character, CharacterFeeling feeling)
    {
        Character = character;
        Feeling = feeling;
        spriteRenderer.sprite = character != null ? character.GetActorSprite(feeling) : null;
        Debug.Log($"[CharacterSpriteActor] Set character: {character?.CharacterName}, Feeling: {feeling}, Actor sprite: {spriteRenderer.sprite?.name ?? "<none>"}, Shader: {spriteRenderer.sharedMaterial?.shader?.name ?? "<none>"}");
    }

    public void SetFeeling(CharacterFeeling feeling)
    {
        Feeling = feeling;
        spriteRenderer.sprite = Character != null ? Character.GetActorSprite(feeling) : null;
    }

    public void FadeIn()
    {
        Debug.Log($"[CharacterSpriteActor] Fading in character: {Character?.CharacterName}, Feeling: {Feeling}");
        spriteRenderer.DOFade(1f, RuntimeSettings.defaultTweenDuration)
            .SetEase(Ease.OutSine);
    }

    public void FadeOutAndDestroy()
    {
        Debug.Log($"[CharacterSpriteActor] Fading out character: {Character?.CharacterName}, Feeling: {Feeling}");
        spriteRenderer.DOFade(0f, RuntimeSettings.defaultTweenDuration)
            .SetEase(Ease.OutSine)
            .OnComplete(() => Destroy(gameObject));
    }
}
