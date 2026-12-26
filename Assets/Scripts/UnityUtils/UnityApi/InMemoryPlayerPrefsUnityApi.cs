using System.Collections.Generic;

namespace UnityUtils.UnityApi
{
    /// <summary>
    /// For tests: behaves like <see cref="PlayerPrefsUnityApi"/>, but forgets everything together with the instance
    /// </summary>
    public sealed class InMemoryPlayerPrefsUnityApi : IPlayerPrefsUnityApi
    {
        private readonly Dictionary<string, object> _values = new();

        /// <summary> True when there are changes that <see cref="Save"/> has not written yet </summary>
        public bool HasUnsavedChanges { get; private set; }

        public bool HasKey(string key)
        {
            return _values.ContainsKey(key);
        }

        public int GetInt(string key, int defaultValue = 0)
        {
            return Get(key, defaultValue);
        }

        public void SetInt(string key, int value)
        {
            Set(key, value);
        }

        public float GetFloat(string key, float defaultValue = 0f)
        {
            return Get(key, defaultValue);
        }

        public void SetFloat(string key, float value)
        {
            Set(key, value);
        }

        public string GetString(string key, string defaultValue = "")
        {
            return Get(key, defaultValue);
        }

        public void SetString(string key, string value)
        {
            Set(key, value ?? "");
        }

        public void DeleteKey(string key)
        {
            HasUnsavedChanges |= _values.Remove(key);
        }

        public void DeleteAll()
        {
            HasUnsavedChanges |= _values.Count > 0;
            _values.Clear();
        }

        public void Save()
        {
            HasUnsavedChanges = false;
        }

        // Like PlayerPrefs, a value that was saved with another type counts as missing
        private T Get<T>(string key, T defaultValue)
        {
            return _values.TryGetValue(key, out var value) && value is T typed ? typed : defaultValue;
        }

        private void Set(string key, object value)
        {
            _values[key] = value;
            HasUnsavedChanges = true;
        }
    }
}
