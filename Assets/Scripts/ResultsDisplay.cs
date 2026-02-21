using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.Serialization;

public class ResultsDisplay : MonoBehaviour
{
    [Header("UI Elements")]
    [FormerlySerializedAs("matchesText")]
    [SerializeField] private TextMeshProUGUI pairsLabel;

    [FormerlySerializedAs("turnsText")]
    [SerializeField] private TextMeshProUGUI attemptsLabel;

    [FormerlySerializedAs("totalScoreText")]
    [SerializeField] private TextMeshProUGUI finalScoreLabel;

    [Header("Dependencies")]
    [Tooltip("Drag the component StorageHandler that implements IStorageService here.")]
    [FormerlySerializedAs("persistenceServiceComponent")]
    [SerializeField] private MonoBehaviour storageServiceSource;

    [Header("Audio Clips")]
    [FormerlySerializedAs("gameOverSound")]
    [SerializeField] private AudioClip completionSound;

    private IStorageService storageService;
    private AudioSource resultsAudio;

    private void Awake()
    {
        resultsAudio = GetComponent<AudioSource>();
        if (resultsAudio && completionSound)
        {
            resultsAudio.PlayOneShot(completionSound);
        }
        storageService = storageServiceSource as IStorageService;
        if (storageService == null)
        {
            Debug.LogError("FATAL: IStorageService dependency not assigned or does not implement IStorageService on ResultsDisplay.");
            return;
        }
        ShowFinalResults();
    }

    private void ShowFinalResults()
    {
        if (SceneBridge.CompletedPairs == 0 && SceneBridge.TotalAttempts == 0)
        {
            pairsLabel.text = "0";
            attemptsLabel.text = "0";
            finalScoreLabel.text = "0";
            return;
        }
        int pairs = SceneBridge.CompletedPairs;
        int attempts = SceneBridge.TotalAttempts;

        // Penalty = (attempts - pairs) / attempts * pairs
        float penalty = 0f;
        if (attempts > 0)
        {
            penalty = (float)(attempts - pairs) / attempts * pairs;
        }
        // Total Score = pairs - penalty
        float totalScore = pairs - penalty;

        pairsLabel.text = $"{pairs}";
        attemptsLabel.text = $"{attempts}";
        finalScoreLabel.text = $"{totalScore * 100:F0}";

        storageService.DeleteSession();
        SceneBridge.Reset();
    }

    public void NavigateToMenu()
    {
        SceneManager.LoadScene("StartScene");
    }

    public void ExitApplication()
    {
        Debug.Log("Quitting application from Results Screen...");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
