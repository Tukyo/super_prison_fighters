/// <summary>
/// Saves to and loads from the save file on disk.
/// Implementers register with DataPersistenceManager, which loads them right then, and asks all of them on every save.
/// </summary>
public interface IDataPersistence
{
    void LoadData(GameData data);
    void SaveData(GameData data);
}
