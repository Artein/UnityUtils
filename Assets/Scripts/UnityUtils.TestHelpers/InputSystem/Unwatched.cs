using System;
using UnityEngine.InputSystem;

namespace UnityUtils.TestHelpers
{
    /// <summary>
    /// Lets a test press something while Unity is in the background. An input device that is added without focus stays off, and nothing on it is
    /// ever pressed. Whether Unity has the focus is luck, so make one of these before you add a device. Dispose brings the settings back
    /// </summary>
    public sealed class Unwatched : IDisposable
    {
        private readonly InputSettings.BackgroundBehavior _before = InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
        private readonly InputSettings.EditorInputBehaviorInPlayMode _routed = InputSystem.settings.editorInputBehaviorInPlayMode;
#endif

        public Unwatched()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        }

        public void Dispose()
        {
            InputSystem.settings.backgroundBehavior = _before;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _routed;
#endif
        }
    }
}
