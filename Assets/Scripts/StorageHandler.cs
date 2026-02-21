using UnityEngine;

/// <summary>
/// Handles session persistence using PlayerPrefs. Implements IStorageService
/// to decouple the saving mechanism from the game logic (Dependency Inversion).
/// </summary>
public class StorageHandler : MonoBehaviour, IStorageService
{
    private const string SessionStoreKey = "MemoryMatchSaveData";

    /// <summary>
    /// Loads the game session from PlayerPrefs, parsing the JSON string.
    /// </summary>
    public SessionSnapshot FetchSession()
    {
        if (PlayerPrefs.HasKey(SessionStoreKey))
        {
            string json = PlayerPrefs.GetString(SessionStoreKey);
            SessionSnapshot data = JsonUtility.FromJson<SessionSnapshot>(json);
            return data;
        }
        return null;
    }

    /// <summary>
    /// Saves the current game session object to PlayerPrefs as a JSON string.
    /// </summary>
    public void StoreSession(SessionSnapshot data)
    {
        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(SessionStoreKey, json);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Deletes the saved game session data.
    /// </summary>
    public void DeleteSession()
    {
        PlayerPrefs.DeleteKey(SessionStoreKey);
    }
}
