using UnityEngine;

/// <summary>
/// Defines the contract for any class responsible for saving and loading game session data.
/// </summary>
public interface IStorageService
{
    SessionSnapshot FetchSession();
    void StoreSession(SessionSnapshot data);
    void DeleteSession();
}
