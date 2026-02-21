using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// ScriptableObject to define the grid size for a specific difficulty stage.
/// </summary>
[CreateAssetMenu(fileName = "NewStageSettings", menuName = "Game/Stage Settings", order = 1)]
public class StageSettings : ScriptableObject
{
    [Header("Stage Identification")]
    [Tooltip("The difficulty index (e.g., 1 for Easy, 5 for Hardest).")]
    [FormerlySerializedAs("difficultyLevel")]
    public int stageIndex = 1;

    [Header("Grid Dimensions")]
    [Tooltip("Number of columns in the tile grid.")]
    [FormerlySerializedAs("columns")]
    public int gridColumns = 4;

    [Tooltip("Number of rows in the tile grid.")]
    [FormerlySerializedAs("rows")]
    public int gridRows = 4;

    // Computed property: Total number of pairs required for this grid size
    public int RequiredPairCount => (gridColumns * gridRows) / 2;

    private void OnValidate()
    {
        if ((gridColumns * gridRows) % 2 != 0)
        {
            Debug.LogError($"StageSettings {name}: The grid size ({gridColumns}x{gridRows}) must result in an even number of cells (to form pairs).");
        }
    }
}
