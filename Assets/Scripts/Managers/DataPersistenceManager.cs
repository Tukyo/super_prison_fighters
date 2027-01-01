using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Owns the save file. There is one for each player, loaded when the game starts.
/// </summary>
public class DataPersistenceManager : MonoBehaviour
{
    public static DataPersistenceManager Instance { get; private set; }

    [Header("Config")]
    [SerializeField] private bool useEncryption = false; // Changes the file's name too, so it starts a new save
    [SerializeField] private bool disableDataPersistence = false;

    private const string FileName = "save"; // FileDataHandler adds the extension

    private readonly List<IDataPersistence> dataPersistenceObjects = new();
    private GameData gameData;
    private FileDataHandler dataHandler;

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        string savesPath = GetSavesPath();
        Directory.CreateDirectory(savesPath);
        dataHandler = new FileDataHandler(savesPath, FileName, useEncryption);

        if (disableDataPersistence) Debug.LogWarning("Data persistence is DISABLED!");
        else gameData = dataHandler.Load();

        gameData ??= new GameData(); // The first time ever
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// The folder holding the save. The editor and debug builds each keep their own, and so do extra players in the editor.
    /// Steam's Auto-Cloud will sync "Saves" by name.
    /// </summary>
    public static string GetSavesPath()
    {
        string savesFolder = "Saves";
        if (Application.isEditor) savesFolder = "Saves_Editor";
        else if (Debug.isDebugBuild) savesFolder = "Saves_Debug";

#if UNITY_EDITOR
        if (!Unity.Multiplayer.Playmode.CurrentPlayer.IsMainEditor) savesFolder += "_Extra";
#endif

        return Path.Combine(Application.persistentDataPath, savesFolder);
    }

    public void RegisterDataPersistenceObject(IDataPersistence dataPersistenceObj)
    {
        dataPersistenceObjects.Add(dataPersistenceObj);
        dataPersistenceObj.LoadData(gameData);
    }

    public void UnregisterDataPersistenceObject(IDataPersistence dataPersistenceObj) { dataPersistenceObjects.Remove(dataPersistenceObj); }

    public void SaveGame()
    {
        if (disableDataPersistence) return;

        foreach (IDataPersistence dataPersistenceObj in dataPersistenceObjects) dataPersistenceObj.SaveData(gameData);

        gameData.lastUpdated = System.DateTime.Now.ToBinary();
        dataHandler.Save(gameData);
    }
}
