using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Utilities;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace UnityUtils.TestHelpers
{
    /// <summary>
    /// A touchscreen for a test whose taps go the whole way through Unity to the UI. Real fingers and mice stay out as long as it is there. The
    /// UI hears of a touch in the next frame. Dispose takes the touchscreen away and leaves the input of the UI as it was
    /// </summary>
    public sealed class Glass : IDisposable
    {
        private readonly InputSystemUIInputModule _module;
        private readonly bool _enabled;
        private readonly ReadOnlyArray<InputDevice>? _devices;
        private readonly Unwatched _unwatched;
        private readonly Touchscreen _glass;

        /// <param name="module"> The input of the UI. Without it, the one of the loaded scenes </param>
        public Glass(InputSystemUIInputModule module = null)
        {
            _module = module != null ? module : Object.FindAnyObjectByType<InputSystemUIInputModule>();

            if (_module == null)
                throw new InvalidOperationException($"The scene needs an {nameof(InputSystemUIInputModule)}, or no touch would reach the UI");

            _unwatched = new Unwatched();
            _glass = InputSystem.AddDevice<Touchscreen>();
            _enabled = _module.enabled;
            _module.enabled = true;
            _devices = _module.actionsAsset.devices;
            _module.actionsAsset.devices = new InputDevice[] { _glass }; // A mouse that moves would win over the finger
        }

        /// <param name="at"> In pixels of the screen, from its bottom left </param>
        /// <param name="finger"> Another number is another finger. 0 is none </param>
        public void Touch(TouchPhase phase, Vector2 at, int finger = 1)
        {
            InputSystem.QueueStateEvent(_glass, new TouchState { touchId = finger, phase = phase, position = at });
        }

        public void Dispose()
        {
            // The test may have taken the scene away already
            if (_module != null)
            {
                _module.actionsAsset.devices = _devices;
                _module.enabled = _enabled;
            }

            InputSystem.RemoveDevice(_glass);
            _unwatched.Dispose();
        }
    }
}
