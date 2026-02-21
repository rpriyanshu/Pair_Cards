using System.Linq.Expressions;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine.Serialization;

/// <summary>
/// Manages the game board, tile generation, turn logic, scoring, and saving.
/// </summary>
public class BoardController : MonoBehaviour
{
    [Header("Dependencies")]
    [Tooltip("Drag the component (e.g., StorageHandler) that implements IStorageService here.")]
    [FormerlySerializedAs("persistenceServiceComponent")]
    [SerializeField] private MonoBehaviour storageServiceSource;

    [Header("Configuration")]
    [Tooltip("The asset containing tile ID to sprite mapping.")]
    [FormerlySerializedAs("cardAssetConfig")]
    [SerializeField] private TileAssetLibrary tileLibrary;

    [FormerlySerializedAs("maxPoolSize")]
    [SerializeField] private int tilePoolLimit = 36;

    [FormerlySerializedAs("maxGridWidth")]
    [SerializeField] private float boardMaxWidth = 500f;

    [FormerlySerializedAs("maxGridHeight")]
    [SerializeField] private float boardMaxHeight = 500f;

    [FormerlySerializedAs("gridPadding")]
    [SerializeField] private float boardPadding = 15f;

    [FormerlySerializedAs("gridSpacing")]
    [SerializeField] private float boardCellSpacing = 10f;

    [Header("UI References")]
    [FormerlySerializedAs("cardPrefab")]
    [SerializeField] private GameObject tilePrefab;

    [FormerlySerializedAs("gridParent")]
    [SerializeField] private Transform boardContainer;

    [FormerlySerializedAs("matchesText")]
    [SerializeField] private TextMeshProUGUI pairsFoundLabel;

    [FormerlySerializedAs("turnsText")]
    [SerializeField] private TextMeshProUGUI attemptsLabel;

    [FormerlySerializedAs("debugStatusText")]
    [SerializeField] private TextMeshProUGUI gameStatusLabel;

    [Header("Audio Clips")]
    [FormerlySerializedAs("matchSound")]
    [SerializeField] private AudioClip pairFoundSound;

    [FormerlySerializedAs("mismatchSound")]
    [SerializeField] private AudioClip pairMissedSound;

    [Header("Delays and Timings")]
    [FormerlySerializedAs("InitialRevealTime")]
    [SerializeField] private float previewDuration = 2.0f;

    [FormerlySerializedAs("GameStartDelay")]
    [SerializeField] private float startDelay = 1.0f;

    [FormerlySerializedAs("MismatchFlipDelay")]
    [SerializeField] private float mismatchPauseTime = 1.0f;

    [FormerlySerializedAs("GameEndDelay")]
    [SerializeField] private float endScreenDelay = 1.0f;

    private AudioSource boardAudio;
    private IStorageService storageService;
    private int pairsFound = 0;
    private int totalAttempts = 0;
    private int requiredPairs;
    private StageSettings activeStageSettings;
    private List<TileEntity> tilePool = new List<TileEntity>();
    private List<int> shuffledTileIds = new List<int>();
    private TileEntity firstTileChoice = null;
    private TileEntity secondTileChoice = null;
    private bool isTurnLocked = false;

    void Awake()
    {
        boardAudio = GetComponent<AudioSource>();
        storageService = storageServiceSource as IStorageService;
        if (storageService == null)
        {
            Debug.LogError("Storage service not assigned or does not implement IStorageService.");
            return;
        }
        if (tileLibrary == null)
        {
            Debug.LogError("TileAssetLibrary is not assigned in BoardController.");
            return;
        }
        BuildTilePool(tilePoolLimit);
    }

    void Start()
    {
        SetupBoard();
    }

    /// <summary>
    /// Initializes the tile pool by instantiating tiles up to the max capacity.
    /// </summary>
    private void BuildTilePool(int poolSize)
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject tileObject = Instantiate(tilePrefab, boardContainer);
            TileEntity tile = tileObject.GetComponent<TileEntity>();
            if (tile != null)
            {
                tile.gameObject.SetActive(false);
                tile.OnTileSelected += OnTileClicked;
                tilePool.Add(tile);
            }
        }
    }

    /// <summary>
    /// Core game setup logic, reading data passed from the StartScene.
    /// </summary>
    private void SetupBoard()
    {
        SessionSnapshot loadedData = SceneBridge.RestoredSession;
        activeStageSettings = SceneBridge.ActiveStage;
        if (activeStageSettings == null)
        {
            Debug.LogError("Stage configuration is missing. Returning to StartScene.");
            UnityEngine.SceneManagement.SceneManager.LoadScene("StartScene");
            return;
        }
        int totalCells = activeStageSettings.gridColumns * activeStageSettings.gridRows;
        ResizeTileCells(activeStageSettings.gridColumns, activeStageSettings.gridRows);
        requiredPairs = totalCells / 2;
        PrepareGridLayout(activeStageSettings.gridColumns, activeStageSettings.gridRows);

        if (SceneBridge.IsSessionResumed && loadedData != null && loadedData.tileIds != null && loadedData.tileIds.Count == totalCells)
        {
            // Resume Game
            shuffledTileIds = loadedData.tileIds;
            pairsFound = loadedData.pairsFound;
            totalAttempts = loadedData.totalAttempts;
            PlaceTilesOnBoard(true, loadedData.pairedTileIndices);
        }
        else
        {
            // New Game
            pairsFound = 0;
            totalAttempts = 0;
            ShuffleTileIds(requiredPairs);
            PlaceTilesOnBoard(false, null);
        }
        RefreshScoreDisplay();

        if (!SceneBridge.IsSessionResumed)
        {
            StartCoroutine(PreviewAndCoverRoutine());
        }
        else
        {
            gameStatusLabel.text = "Continue Matching!";
        }
    }

    /// <summary>
    /// Adjusts tile size dynamically based on the grid dimensions and parent container size.
    /// </summary>
    private void ResizeTileCells(int columns, int rows)
    {
        GridLayoutGroup gridLayout = boardContainer.GetComponent<GridLayoutGroup>();
        if (gridLayout != null)
        {
            RectTransform parentRect = boardContainer.GetComponent<RectTransform>();
            parentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, boardMaxWidth);
            parentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, boardMaxHeight);
            gridLayout.padding = new RectOffset((int)boardPadding, (int)boardPadding, (int)boardPadding, (int)boardPadding);
            gridLayout.spacing = new Vector2(boardCellSpacing, boardCellSpacing);
            int maxGridDimensionUnit = Mathf.Max(columns, rows);
            float maxGridDimension = Mathf.Max(boardMaxWidth, boardMaxHeight);
            float totalSpacing = boardCellSpacing * (maxGridDimensionUnit - 1) + 2 * boardPadding;
            float cellSize = (maxGridDimension - totalSpacing) / maxGridDimensionUnit;
            gridLayout.cellSize = new Vector2(cellSize, cellSize);
        }
    }

    /// <summary>
    /// Resets the Grid Layout Group and deactivates all tiles in the pool.
    /// </summary>
    private void PrepareGridLayout(int width, int height)
    {
        GridLayoutGroup gridLayout = boardContainer.GetComponent<GridLayoutGroup>();
        if (gridLayout != null)
        {
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = width;
        }
        foreach (TileEntity tile in tilePool)
        {
            tile.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Generates a randomized list of tile IDs for the board.
    /// </summary>
    private void ShuffleTileIds(int pairsCount)
    {
        shuffledTileIds.Clear();
        List<int> uniqueIDs = tileLibrary.tileCollection.Select(a => a.tileId)
                                                         .OrderBy(x => Random.value)
                                                         .Take(pairsCount)
                                                         .ToList();
        shuffledTileIds.AddRange(uniqueIDs);
        shuffledTileIds.AddRange(uniqueIDs);
        shuffledTileIds = shuffledTileIds.OrderBy(x => Random.value).ToList();
    }

    /// <summary>
    /// Sets up the visual grid using the tile pool and initializes each tile.
    /// </summary>
    private void PlaceTilesOnBoard(bool isResuming, List<int> pairedTileIndices)
    {
        for (int i = 0; i < shuffledTileIds.Count; i++)
        {
            if (i >= tilePool.Count)
            {
                Debug.LogError("Tile pool is too small for this level!");
                return;
            }
            TileEntity tile = tilePool[i];
            int tileId = shuffledTileIds[i];
            Sprite frontSprite = tileLibrary.tileCollection.Find(a => a.tileId == tileId)?.faceSprite;
            if (frontSprite == null) continue;
            tile.Setup(tileId, frontSprite);
            tile.gameObject.SetActive(true);

            if (isResuming)
            {
                bool isTilePaired = pairedTileIndices != null && pairedTileIndices.Contains(i);
                if (isTilePaired)
                {
                    tile.MarkAsPaired();
                    tile.VanishInstant();
                }
                else
                {
                    tile.ShowBackInstant();
                }
            }
            else
            {
                tile.ShowFrontInstant();
            }
        }
    }

    /// <summary>
    /// Coroutine for initial tile preview and flip-back animation for new games.
    /// </summary>
    private IEnumerator PreviewAndCoverRoutine()
    {
        isTurnLocked = true;
        gameStatusLabel.text = "Memorize the Cards!";
        yield return new WaitForSeconds(previewDuration);

        foreach (TileEntity tile in tilePool.Where(t => t.gameObject.activeSelf && !t.IsPaired))
        {
            tile.TriggerFlipAnim();
        }

        yield return new WaitForSeconds(startDelay);
        gameStatusLabel.text = "Start Matching!";
        isTurnLocked = false;
        PersistCurrentState();
    }

    /// <summary>
    /// Handles the click event from the individual TileEntity components.
    /// </summary>
    private void OnTileClicked(TileEntity clickedTile)
    {
        if (isTurnLocked || clickedTile.IsFaceUp || clickedTile.IsPaired)
        {
            return;
        }
        clickedTile.TriggerFlipAnim();
        if (firstTileChoice == null)
        {
            firstTileChoice = clickedTile;
        }
        else if (secondTileChoice == null && clickedTile != firstTileChoice)
        {
            secondTileChoice = clickedTile;
            isTurnLocked = true;
            StartCoroutine(EvaluateTurnRoutine());
        }
    }

    /// <summary>
    /// Waits for the mismatch pause, then resolves the current turn.
    /// </summary>
    private IEnumerator EvaluateTurnRoutine()
    {
        yield return new WaitForSeconds(mismatchPauseTime);
        totalAttempts++;
        bool isPair = firstTileChoice.TileId == secondTileChoice.TileId;
        if (isPair)
        {
            pairsFound++;
            PlayPairFoundSound();
            firstTileChoice.MarkAsPaired();
            secondTileChoice.MarkAsPaired();
            firstTileChoice.TriggerVanish();
            secondTileChoice.TriggerVanish();
        }
        else
        {
            PlayPairMissedSound();
            firstTileChoice.TriggerFlipAnim();
            secondTileChoice.TriggerFlipAnim();
        }
        RefreshScoreDisplay();
        PersistCurrentState();
        firstTileChoice = null;
        secondTileChoice = null;
        isTurnLocked = false;
        VerifyBoardCleared();
    }

    /// <summary>
    /// Updates the UI text elements for pairs found and attempts.
    /// </summary>
    private void RefreshScoreDisplay()
    {
        pairsFoundLabel.text = $"{pairsFound}";
        attemptsLabel.text = $"{totalAttempts}";
    }

    /// <summary>
    /// Checks if all pairs have been matched and ends the game if so.
    /// </summary>
    private void VerifyBoardCleared()
    {
        if (pairsFound >= requiredPairs)
        {
            StartCoroutine(TransitionToResultsRoutine());
        }
    }

    /// <summary>
    /// Saves the current game state.
    /// </summary>
    private void PersistCurrentState()
    {
        List<int> pairedIndices = new List<int>();
        for (int i = 0; i < tilePool.Count; i++)
        {
            TileEntity tile = tilePool[i];
            if (i < shuffledTileIds.Count && tile.gameObject.activeSelf && tile.IsPaired)
            {
                pairedIndices.Add(i);
            }
        }
        SessionSnapshot data = new SessionSnapshot
        {
            stageId = activeStageSettings.stageIndex,
            tileIds = shuffledTileIds,
            pairedTileIndices = pairedIndices,
            totalAttempts = totalAttempts,
            pairsFound = pairsFound,
        };
        storageService.StoreSession(data);
    }

    /// <summary>
    /// Handles the transition to the results screen.
    /// </summary>
    private IEnumerator TransitionToResultsRoutine()
    {
        isTurnLocked = true;
        SceneBridge.CompletedPairs = pairsFound;
        SceneBridge.TotalAttempts = totalAttempts;
        yield return new WaitForSeconds(endScreenDelay);
        UnityEngine.SceneManagement.SceneManager.LoadScene("EndScene");
    }

    public void ReturnToMenu()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("StartScene");
    }

    public void ExitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void PlayPairMissedSound()
    {
        if (boardAudio && pairMissedSound) boardAudio.PlayOneShot(pairMissedSound);
    }

    private void PlayPairFoundSound()
    {
        if (boardAudio && pairFoundSound) boardAudio.PlayOneShot(pairFoundSound);
    }
}
