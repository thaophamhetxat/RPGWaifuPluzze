namespace RPGWaifuPluzze.Core
{
    /// <summary>Save contract. Current impl: LocalSaveService (JSON local). Online later = swap impl, callers unchanged.</summary>
    public interface ISaveService
    {
        bool HasSave();
        PlayerSaveData Load();
        void Save(PlayerSaveData data);
        void DeleteSave();
    }
}
