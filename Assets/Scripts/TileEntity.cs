using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

/// <summary>
/// Manages the individual state, visuals, and interaction of a tile (card).
/// Implements IPointerClickHandler for cleaner input handling.
/// </summary>
public class TileEntity : MonoBehaviour, IPointerClickHandler
{
    [Header("Component References")]
    private Animation tileAnimator;
    private AudioSource tileAudio;

    [Header("Asset Configuration")]
    [Tooltip("The sprite to use when the tile is face-down.")]
    [FormerlySerializedAs("cardBackSprite")]
    [SerializeField] private Sprite faceDownImage;

    [Tooltip("The image component on the tile prefab.")]
    [FormerlySerializedAs("cardImage")]
    [SerializeField] private Image tileVisual;

    [Header("Audio Clips")]
    [FormerlySerializedAs("flipSound")]
    [SerializeField] private AudioClip turnSound;

    [Header("Delays and Timings")]
    [FormerlySerializedAs("cardDisappearDelay")]
    [SerializeField] private float shrinkDuration = 0.5f;

    // Public Action for the BoardController to subscribe to when this tile is clicked
    public event Action<TileEntity> OnTileSelected;
    public int TileId { get; private set; } = -1;
    public bool IsFaceUp { get; private set; } = false;
    public bool IsPaired { get; private set; } = false;
    private Sprite faceUpImage;

    void Awake()
    {
        tileAnimator = GetComponent<Animation>();
        tileAudio = GetComponent<AudioSource>();
        if (tileVisual == null)
            Debug.LogError("Tile Image component not assigned.");
    }

    /// <summary>
    /// Implements IPointerClickHandler interface. Called when the tile is clicked.
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        // Ignore clicks if tile is already face-up or already paired
        if (!IsFaceUp && !IsPaired)
        {
            // Notify the BoardController that this tile was clicked
            OnTileSelected?.Invoke(this);
        }
    }

    /// <summary>
    /// Initializes the tile state for a new game or pool retrieval.
    /// </summary>
    public void Setup(int id, Sprite frontSprite)
    {
        TileId = id;
        faceUpImage = frontSprite;
        IsFaceUp = false;
        IsPaired = false;

        // Reset scale for pooled objects that previously scaled to zero
        transform.localScale = Vector3.one;

        // Tiles start face-up in the pool, ready for the initial flip to the back in BoardController
        tileVisual.sprite = faceUpImage;
    }

    /// <summary>
    /// Starts the flip animation. The visual sprite swap happens via an
    /// Animation Event (SwapFaceSprite) at the mid-point of the flip.
    /// </summary>
    public void TriggerFlipAnim()
    {
        Debug.Log($"Playing flip animation for Tile ID {TileId} to {(IsFaceUp ? "back" : "front")}");
        PlayTurnSound();
        if (tileAnimator)
        {
            tileAnimator.Play();
        }
        else
        {
            Debug.LogError("Animation component not found on Tile prefab.");
        }
    }

    /// <summary>
    /// PUBLIC METHOD: Called by the Unity Animation Event hook at the mid-point of the flip.
    /// </summary>
    public void SwapFaceSprite()
    {
        if (!IsFaceUp)
        {
            // Show front image
            tileVisual.sprite = faceUpImage;
            IsFaceUp = true;
        }
        else
        {
            // Show back image
            tileVisual.sprite = faceDownImage;
            IsFaceUp = false;
        }
    }

    /// <summary>
    /// Instantly flips the tile to the back without animation. Used for loading saved games.
    /// </summary>
    public void ShowBackInstant()
    {
        tileVisual.sprite = faceDownImage;
        IsFaceUp = false;
    }

    /// <summary>
    /// Instantly flips the tile to the front without animation. Used for loading saved games.
    /// </summary>
    public void ShowFrontInstant()
    {
        tileVisual.sprite = faceUpImage;
        IsFaceUp = true;
    }

    /// <summary>
    /// Marks the tile as paired and plays a disappearance animation.
    /// </summary>
    public void TriggerVanish()
    {
        StartCoroutine(ShrinkAndHideRoutine());
    }

    /// <summary>
    /// Instantly makes the tile disappear (used when loading saved games).
    /// </summary>
    public void VanishInstant()
    {
        transform.localScale = Vector3.zero;
    }

    /// <summary>
    /// Permanently marks this tile as paired, preventing further interaction.
    /// Called by BoardController when a match is found.
    /// </summary>
    public void MarkAsPaired()
    {
        IsPaired = true;
    }

    private IEnumerator ShrinkAndHideRoutine()
    {
        Vector3 startScale = transform.localScale;
        Vector3 endScale = new Vector3(0f, startScale.y, startScale.z);
        float startTime = Time.time;
        while (Time.time < startTime + shrinkDuration)
        {
            float t = (Time.time - startTime) / shrinkDuration;
            transform.localScale = Vector3.Lerp(startScale, endScale, t);
            yield return null;
        }
        transform.localScale = endScale;
    }

    public void PlayTurnSound()
    {
        if (tileAudio && turnSound) tileAudio.PlayOneShot(turnSound);
    }
}
