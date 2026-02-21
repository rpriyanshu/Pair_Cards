using UnityEngine;

/// <summary>
/// A static class used to transfer non-persistent data (like configuration and scores)
/// reliably between scenes.
/// </summary>
public static class SceneBridge
{
    // The configuration for the selected difficulty stage.
    public static StageSettings ActiveStage { get; set; }
    // Flag indicating if the game is being resumed from a saved session.
    public static bool IsSessionResumed { get; set; }
    // The saved session data loaded from storage when resuming.
    public static SessionSnapshot RestoredSession { get; set; }
    // Final count of matched pairs.
    public static int CompletedPairs { get; set; } = 0;
    // Final count of total attempts taken.
    public static int TotalAttempts { get; set; } = 0;

    /// <summary>
    /// Clears the score data after it has been used and displayed by the ResultsDisplay scene.
    /// </summary>
    public static void Reset()
    {
        CompletedPairs = 0;
        TotalAttempts = 0;
        ActiveStage = null;
        RestoredSession = null;
        IsSessionResumed = false;
    }
}
