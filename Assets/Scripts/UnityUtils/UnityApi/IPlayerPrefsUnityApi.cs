namespace UnityUtils.UnityApi
{
    /// <summary>
    /// The same methods as <see cref="UnityEngine.PlayerPrefs"/>, behind an interface that tests can replace
    /// </summary>
    public interface IPlayerPrefsUnityApi
    {
        bool HasKey(string key);
        
        int GetInt(string key, int defaultValue = 0);
        void SetInt(string key, int value);
        
        float GetFloat(string key, float defaultValue = 0f);
        void SetFloat(string key, float value);
        
        string GetString(string key, string defaultValue = "");
        void SetString(string key, string value);
        
        void DeleteKey(string key);
        /// <summary> Deletes everything in PlayerPrefs, including what other packages have saved there </summary>
        void DeleteAll();
        
        /// <summary> Writes changes to the disk. Without it they can be lost when the app is killed </summary>
        void Save();
    }
}
