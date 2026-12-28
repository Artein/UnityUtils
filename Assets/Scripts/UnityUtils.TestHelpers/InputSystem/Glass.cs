using System;
using System.Linq;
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
        private readonly InputActionAsset _actions;
        private readonly InputDevice[] _devices;
        private readonly (InputActionMap map, InputDevice[] devices)[] _ownDevices;
        private readonly Pointer _pointer;
        private readonly Unwatched _unwatched;
        private readonly Touchscreen _glass;

        /// <param name="module"> The input of the UI. Without it, the one of the loaded scenes </param>
        public Glass(InputSystemUIInputModule module = null)
        {
            _module = module != null ? module : Object.FindAnyObjectByType<InputSystemUIInputModule>();

            if (_module == null)
                throw new InvalidOperationException($"The scene needs an {nameof(InputSystemUIInputModule)}, or no touch would reach the UI");

            if (!_module.gameObject.activeInHierarchy)
                throw new InvalidOperationException($"The object of the {nameof(InputSystemUIInputModule)} is not active, so no touch would reach the UI");

            _enabled = _module.enabled;
            _module.enabled = true;
            _actions = _module.actionsAsset; // The module forgets it when it goes off

            if (_actions == null)
            {
                _module.enabled = _enabled;
                throw new InvalidOperationException($"The {nameof(InputSystemUIInputModule)} has no actions, so no touch would reach the UI");
            }

            _pointer = Pointer.current;
            // Copies, because the lists are written into below. They come first, because a PlayerInput takes a new touchscreen at once
            _devices = _actions.devices?.ToArray();
            var ofMaps = _actions.actionMaps.Select(m => (map: m, devices: m.devices?.ToArray())).ToArray();
            _unwatched = new Unwatched();
            _glass = InputSystem.AddDevice<Touchscreen>();
            var only = new InputDevice[] { _glass }; // A mouse that moves would win over the finger
            _actions.devices = only;
            // An action map can have devices of its own, which count more than those of the asset
            _ownDevices = ofMaps.Where(m => !m.map.devices.Value.SequenceEqual(only)).ToArray();

            foreach (var (map, _) in _ownDevices)
            {
                map.devices = only;
            }
        }

        /// <param name="at"> In pixels of the screen, from its bottom left </param>
        /// <param name="finger"> Another number is another finger. 0 is none </param>
        public void Touch(TouchPhase phase, Vector2 at, int finger = 1)
        {
            InputSystem.QueueStateEvent(_glass, new TouchState { touchId = finger, phase = phase, position = at });
        }

        public void Dispose()
        {
            InputSystem.RemoveDevice(_glass);
            _unwatched.Dispose();
            if (_pointer != null && _pointer.added) _pointer.MakeCurrent();

            foreach (var (map, devices) in _ownDevices)
            {
                map.devices = devices;
            }

            // Without the cast, null would become an empty list, and then no device at all would count
            var before = _devices != null ? new ReadOnlyArray<InputDevice>(_devices) : (ReadOnlyArray<InputDevice>?)null;
            // The test may have taken the scene away already, and the actions can live longer than it
            if (_actions != null) _actions.devices = before;
            if (_module != null) _module.enabled = _enabled;
        }
    }
}
