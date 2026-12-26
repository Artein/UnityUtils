using System;
using UnityUtils.UnityApi;

namespace Invocation.ReliableAction.Helpers
{
    public class TestsModel
    {
        private int _count;

        /// <summary> Where the actions of this model save their data. Never the real PlayerPrefs of this computer </summary>
        public IPlayerPrefsUnityApi PlayerPrefs { get; }

        public TestsModel(IPlayerPrefsUnityApi playerPrefs = null)
        {
            PlayerPrefs = playerPrefs ?? new InMemoryPlayerPrefsUnityApi();
        }

        public int Count
        {
            get => _count;
            set
            {
                if (_count != value)
                {
                    _count = value;
                    CountChanged?.Invoke(_count);
                }
            }
        }

        public event Action<int> CountChanged;
    }
}
