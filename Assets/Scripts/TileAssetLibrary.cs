using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Serialization;

/// <summary>
/// Structure to map a unique Tile ID to its front visual.
/// </summary>
[System.Serializable]
public class TileAssetEntry
{
    [Tooltip("Unique ID for matching purposes (1-29 for 29 unique tiles).")]
    [FormerlySerializedAs("id")]
    public int tileId;

    [Tooltip("The front image/symbol for this tile ID.")]
    [FormerlySerializedAs("frontSprite")]
    public Sprite faceSprite;
}

/// <summary>
/// ScriptableObject containing the full pool of 29 unique tile assets.
/// </summary>
[CreateAssetMenu(fileName = "TileAssetLibrary", menuName = "Game/Tile Asset Library", order = 2)]
public class TileAssetLibrary : ScriptableObject
{
    [Tooltip("List of all 29 unique tile assets (ID and Sprite).")]
    [FormerlySerializedAs("allUniqueAssets")]
    public List<TileAssetEntry> tileCollection = new List<TileAssetEntry>();
}
