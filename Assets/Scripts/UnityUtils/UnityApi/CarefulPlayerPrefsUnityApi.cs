using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityUtils.UnityApi
{
    /// <summary>
    /// Keeps the game going on a device that cannot save, for example because it is full. PlayerPrefs throws <see cref="PlayerPrefsException"/>
    /// for every value that it cannot keep. Here the exception goes into the log and no further, and the value counts as long as this instance
    /// lives. Every later <see cref="Save"/> tries to write it again
    /// </summary>
    public sealed class CarefulPlayerPrefsUnityApi : IPlayerPrefsUnityApi
    {
        private readonly IPlayerPrefsUnityApi _inner;
        private readonly Dictionary<string, (object value, Action write)> _unsaved = new();

        public CarefulPlayerPrefsUnityApi(IPlayerPrefsUnityApi inner)
        {
            _inner = inner;
        }

        /// <summary> Where the values are written </summary>
        public IPlayerPrefsUnityApi Inner => _inner;

        public bool HasKey(string key)
        {
            return _unsaved.ContainsKey(key) || _inner.HasKey(key);
        }

        public int GetInt(string key, int defaultValue = 0)
        {
            return _unsaved.TryGetValue(key, out var kept) ? Kept(kept.value, defaultValue) : _inner.GetInt(key, defaultValue);
        }

        public void SetInt(string key, int value)
        {
            Set(key, value, _inner.SetInt);
        }

        public float GetFloat(string key, float defaultValue = 0f)
        {
            return _unsaved.TryGetValue(key, out var kept) ? Kept(kept.value, defaultValue) : _inner.GetFloat(key, defaultValue);
        }

        public void SetFloat(string key, float value)
        {
            Set(key, value, _inner.SetFloat);
        }

        public string GetString(string key, string defaultValue = "")
        {
            return _unsaved.TryGetValue(key, out var kept) ? Kept(kept.value, defaultValue) : _inner.GetString(key, defaultValue);
        }

        public void SetString(string key, string value)
        {
            Set(key, value ?? "", _inner.SetString); // PlayerPrefs turns null into an empty text too
        }

        public void DeleteKey(string key)
        {
            _unsaved.Remove(key);
            _inner.DeleteKey(key);
        }

        public void DeleteAll()
        {
            _unsaved.Clear();
            _inner.DeleteAll();
        }

        public void Save()
        {
            WriteWhatIsLeft();
            Try(_inner.Save);
        }

        // There may be room again. What still finds none is in the log already
        private void WriteWhatIsLeft()
        {
            if (_unsaved.Count == 0) return;

            foreach (var key in new List<string>(_unsaved.Keys))
            {
                if (Try(_unsaved[key].write, quiet: true)) _unsaved.Remove(key);
            }
        }

        // Like PlayerPrefs, a value that was saved with another type counts as missing
        private static T Kept<T>(object value, T defaultValue)
        {
            return value is T mine ? mine : defaultValue;
        }

        private void Set<T>(string key, T value, Action<string, T> save)
        {
            Action write = () => save(key, value);
            if (Try(write)) _unsaved.Remove(key);
            else _unsaved[key] = (value, write);
        }

        private static bool Try(Action write, bool quiet = false)
        {
            try
            {
                write();
                return true;
            }
            catch (PlayerPrefsException e)
            {
                if (!quiet) Debug.LogException(e);
                return false;
            }
        }
    }
}
