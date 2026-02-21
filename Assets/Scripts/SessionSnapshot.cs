using System;
using System.Collections.Generic;

/// <summary>
/// Serializable class defining the complete state of a game session.
/// Used by StorageHandler to save and load state via PlayerPrefs (JSON).
/// </summary>
[Serializable]
public class SessionSnapshot
{
    public int stageId;               // The StageSettings ID (1-5) to identify the grid size needed for resuming.
    public List<int> tileIds = new List<int>();           // The complete, shuffled list of Tile IDs that make up the current board.
    public List<int> pairedTileIndices = new List<int>(); // List of tile indices that have been paired and removed from play.
    public int totalAttempts;         // Current attempt count
    public int pairsFound;            // Current pairs found count
}
