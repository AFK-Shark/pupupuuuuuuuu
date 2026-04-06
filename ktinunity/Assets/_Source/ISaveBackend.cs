public interface ISaveBackend
{
    void Save(GameData data);
    GameData Load();
    bool HasSave();
    void Delete();
}