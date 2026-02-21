using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine.Serialization;

public class MenuController : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("List of StageSettings ScriptableObjects, indexed by level (Level 1 is index 0).")]
    [FormerlySerializedAs("levelConfigs")]
    [SerializeField] private List<StageSettings> stageCatalog = new List<StageSettings>();

    [Header("UI Elements")]
    [FormerlySerializedAs("difficultyButtonsParent")]
    [SerializeField] private GameObject difficultyPanel;

    [FormerlySerializedAs("playNewGameButton")]
    [SerializeField] private Button freshStartButton;

    [FormerlySerializedAs("resumeLastGameButton")]
    [SerializeField] private Button continueGameButton;

    [Header("Dependencies")]
    [Tooltip("Drag the required StorageHandler component that implements IStorageService here.")]
    [FormerlySerializedAs("persistenceServiceComponent")]
    [SerializeField] private MonoBehaviour storageServiceSource;

    private IStorageService storageService;
    private int chosenStageIndex = -1;
    private SessionSnapshot retrievedSession;
    private bool hasExistingSession = false;
    private const string GameplaySceneName = "GameScene";

    private void Awake()
    {
        storageService = storageServiceSource as IStorageService;
        if (storageService == null)
        {
            Debug.LogError("Storage service not assigned or does not implement IStorageService.");
            return;
        }
        retrievedSession = storageService.FetchSession();
        hasExistingSession = retrievedSession != null;
        Debug.Log($"Has saved session? {hasExistingSession}");
        BindDifficultyButtons();
        RefreshActionButtons(false);
    }

    private void BindDifficultyButtons()
    {
        if (difficultyPanel == null)
        {
            Debug.LogError("Difficulty Panel is not assigned.");
            return;
        }
        foreach (Transform child in difficultyPanel.transform)
        {
            if (child.TryGetComponent<Button>(out var button))
            {
                TextMeshProUGUI textComponent = child.GetComponentInChildren<TextMeshProUGUI>();
                if (textComponent != null)
                {
                    int level;
                    if (int.TryParse(textComponent.text, out level))
                    {
                        int levelIndex = level - 1;
                        if (levelIndex >= 0 && levelIndex < stageCatalog.Count)
                        {
                            button.onClick.RemoveAllListeners();
                            button.onClick.AddListener(() => ChooseStage(levelIndex));
                        }
                        else
                        {
                            Debug.LogError($"Difficulty text '{textComponent.text}' maps to index {levelIndex}, which is outside the range of StageSettings.");
                        }
                    }
                    else
                    {
                        Debug.LogError($"Could not parse text '{textComponent.text}' as a difficulty level integer.");
                    }
                }
                else
                {
                    Debug.LogError($"Button '{child.name}' is missing a TextMeshProUGUI component in its hierarchy.");
                }
            }
            else
            {
                Debug.LogWarning($"Child '{child.name}' under Difficulty Panel does not have a Button component.");
            }
        }
    }

    private void RefreshActionButtons(bool isDifficultySelected)
    {
        if (freshStartButton != null)
        {
            freshStartButton.gameObject.SetActive(isDifficultySelected);
        }
        if (continueGameButton != null)
        {
            continueGameButton.gameObject.SetActive(!isDifficultySelected && hasExistingSession);
        }
    }

    public void ChooseStage(int levelIndex)
    {
        if (chosenStageIndex == levelIndex) return;
        if (hasExistingSession && retrievedSession.stageId != levelIndex)
        {
            storageService.DeleteSession();
            retrievedSession = null;
            hasExistingSession = false;
        }
        chosenStageIndex = levelIndex;
        RefreshActionButtons(true);
    }

    public void LaunchFreshGame()
    {
        if (chosenStageIndex == -1)
        {
            Debug.LogError("No stage selected.");
            return;
        }
        storageService.DeleteSession();
        SceneBridge.ActiveStage = stageCatalog[chosenStageIndex];
        SceneBridge.IsSessionResumed = false;
        SceneBridge.RestoredSession = null;
        SceneManager.LoadScene(GameplaySceneName);
    }

    public void ContinueSavedGame()
    {
        if (!hasExistingSession || retrievedSession == null)
        {
            Debug.LogError("Attempted to resume game, but no valid save data found.");
            return;
        }
        SceneBridge.ActiveStage = stageCatalog[retrievedSession.stageId - 1];
        SceneBridge.IsSessionResumed = true;
        SceneBridge.RestoredSession = retrievedSession;
        chosenStageIndex = retrievedSession.stageId;
        SceneManager.LoadScene(GameplaySceneName);
    }

    public void ExitApplication()
    {
        Debug.Log("Quitting application...");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
