using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Reads and writes the save file. Beside it is a .bak, always the last save that could be read back.
/// </summary>
public class FileDataHandler
{
    private const string EncryptedCodeWord = "profectio";
    private const string BackupExtension = ".bak";

    private readonly string fullPath;
    private readonly bool useEncryption;

    // The file is .dat when encrypted, .json otherwise
    public FileDataHandler(string dataDirPath, string dataFileName, bool useEncryption)
    {
        fullPath = Path.Combine(dataDirPath, dataFileName + (useEncryption ? ".dat" : ".json"));
        this.useEncryption = useEncryption;
    }

    /// <summary>
    /// If it can't be read, restores the .bak and tries once more. Null when there's no save or both copies fail.
    /// </summary>
    public GameData Load(bool allowRestoreFromBackup = true)
    {
        if (!File.Exists(fullPath)) return null;

        try
        {
            string dataToLoad = File.ReadAllText(fullPath);
            if (useEncryption) dataToLoad = EncryptDecrypt(dataToLoad);

            GameData data = JsonUtility.FromJson<GameData>(dataToLoad);
            if (data == null) throw new Exception("The file is empty."); // JsonUtility doesn't complain about that
            return data;
        }
        catch (Exception e)
        {
            if (!allowRestoreFromBackup)
            {
                Debug.LogError("Error occured when trying to load file at path: " + fullPath + "\n" + e);
                return null;
            }

            Debug.LogWarning("Error occured when trying to load data, attempting to roll back. \n" + e);
            return AttemptRollback() ? Load(false) : null;
        }
    }

    /// <summary>
    /// Writes the save, then reads it back. Only one that reads back cleanly replaces the .bak.
    /// </summary>
    public void Save(GameData data)
    {
        try
        {
            string dataToStore = JsonUtility.ToJson(data, true);
            if (useEncryption) dataToStore = EncryptDecrypt(dataToStore);

            File.WriteAllText(fullPath, dataToStore);

            bool isVerified = Load(false) != null;
            if (!isVerified) throw new Exception("Save file could not be verified, and a backup could not be created...");

            File.Copy(fullPath, fullPath + BackupExtension, true);
        }
        catch (Exception e)
        {
            Debug.LogError("Error occured when trying to save data to file: " + fullPath + "\n" + e);
        }
    }

    // Running it twice gives back the original, so it both scrambles and unscrambles
    private static string EncryptDecrypt(string data)
    {
        System.Text.StringBuilder modifiedData = new(data.Length);
        for (int i = 0; i < data.Length; i++)
        {
            modifiedData.Append((char)(data[i] ^ EncryptedCodeWord[i % EncryptedCodeWord.Length]));
        }

        return modifiedData.ToString();
    }

    private bool AttemptRollback()
    {
        string backupFilePath = fullPath + BackupExtension;
        if (!File.Exists(backupFilePath))
        {
            Debug.LogError("Tried to roll back, but there is no backup at: " + backupFilePath);
            return false;
        }

        try
        {
            File.Copy(backupFilePath, fullPath, true);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("Error occured when trying to roll back to backup file at: " + backupFilePath + "\n" + e);
            return false;
        }
    }
}
