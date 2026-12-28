using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityUtils.TestHelpers;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace TestHelpers
{
    /// <summary> Play mode tests can have it too </summary>
    [SetUpFixture]
    public sealed class NoWarningsHere : NoWarnings { }

    [TestFixture]
    public class GlassTests
    {
        private GameObject _events, _canvas;
        private InputSystemUIInputModule _module;
        private int _clicks;
        private InputActionAsset _actions;
        private Pointer _pointer;
        private readonly List<InputDevice> _added = new List<InputDevice>();

        [SetUp]
        public void MakeAButton()
        {
            _pointer = Pointer.current;
            _events = new GameObject("Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            _module = _events.GetComponent<InputSystemUIInputModule>();
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var button = new GameObject("Button", typeof(Image), typeof(Button));
            button.transform.SetParent(_canvas.transform, worldPositionStays: false);
            _clicks = 0;
            button.GetComponent<Button>().onClick.AddListener(() => _clicks++);
        }

        [TearDown]
        public void TakeItAway()
        {
            Object.DestroyImmediate(_canvas);
            Object.DestroyImmediate(_events);
            if (_actions != null) Object.DestroyImmediate(_actions);

            foreach (var device in _added)
            {
                InputSystem.RemoveDevice(device);
            }

            _added.Clear();
            if (_pointer != null && _pointer.added) _pointer.MakeCurrent();
        }

        private T Add<T>() where T : InputDevice
        {
            var device = InputSystem.AddDevice<T>();
            _added.Add(device);
            return device;
        }

        private static Vector2 Middle => new Vector2(Screen.width, Screen.height) / 2f;

        // The actions that the module makes for itself do not outlive it, but those of a game do
        private InputActionAsset ActionsOfAGame()
        {
            return _module.actionsAsset = _actions = Object.Instantiate(_module.actionsAsset);
        }

        private static IEnumerator Tap(Glass glass, Vector2 at)
        {
            glass.Touch(TouchPhase.Began, at);
            yield return null;
            glass.Touch(TouchPhase.Ended, at);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ATap_PressesTheButton_UnderIt()
        {
            using var glass = new Glass();
            yield return null;
            yield return Tap(glass, Middle);
            _clicks.Should().Be(1);
            yield return Tap(glass, Vector2.one);
            _clicks.Should().Be(1, because: "there is no button in the corner");
        }

        [UnityTest]
        public IEnumerator Dispose_LeavesEverything_AsItWas([Values] bool enabled, [Values] bool onlyAKeyboard)
        {
            var keyboard = Add<Keyboard>();
            var devices = InputSystem.devices.ToArray();
            var background = InputSystem.settings.backgroundBehavior;
            var actions = ActionsOfAGame();
            if (onlyAKeyboard) actions.devices = new InputDevice[] { keyboard };
            _module.enabled = enabled;

            using (new Glass(_module))
            {
                yield return null;
                _module.enabled.Should().BeTrue();
                actions.devices.Value.ToArray().Should().ContainSingle().Which.Should().BeAssignableTo<Touchscreen>();
            }

            InputSystem.devices.ToArray().Should().Equal(devices);
            InputSystem.settings.backgroundBehavior.Should().Be(background);
            _module.enabled.Should().Be(enabled);
            actions.devices.HasValue.Should().Be(onlyAKeyboard, because: "without a value, every device counts");
            if (onlyAKeyboard) actions.devices.Value.ToArray().Should().Equal(keyboard);
        }

        [UnityTest]
        public IEnumerator ATap_ReachesAnActionMap_WithDevicesOfItsOwn()
        {
            var mouse = Add<Mouse>();
            mouse.MakeCurrent();
            var map = _module.point.action.actionMap;
            map.devices = new InputDevice[] { mouse };

            using (var glass = new Glass())
            {
                yield return null;
                yield return Tap(glass, Middle);
            }

            _clicks.Should().Be(1);
            map.devices.Value.ToArray().Should().Equal(mouse);
            Pointer.current.Should().Be(mouse, because: "the touchscreen had taken its place");
        }

        [UnityTest]
        public IEnumerator Dispose_LeavesNoTouchscreen_ToAPlayerInput()
        {
            var actions = ActionsOfAGame();

            foreach (var scheme in actions.controlSchemes.ToArray())
            {
                actions.RemoveControlScheme(scheme.name); // Without them, a PlayerInput takes every new device that fits
            }

            var keyboard = Add<Keyboard>();
            _events.SetActive(false);
            _events.AddComponent<PlayerInput>().actions = actions;
            _events.SetActive(true);
            yield return null;
            var devices = actions.devices.Value.ToArray();
            devices.Should().Contain(keyboard);

            using (var glass = new Glass())
            {
                yield return null;
                yield return Tap(glass, Middle);
            }

            _clicks.Should().Be(1);
            actions.devices.Value.ToArray().Should().Equal(devices);
        }

        [UnityTest]
        public IEnumerator Dispose_Works_WhenTheSceneIsGone()
        {
            var devices = InputSystem.devices.ToArray();
            var background = InputSystem.settings.backgroundBehavior;
            var actions = ActionsOfAGame();
            var glass = new Glass();
            Object.DestroyImmediate(_events);
            yield return null;
            glass.Dispose();
            InputSystem.devices.ToArray().Should().Equal(devices);
            InputSystem.settings.backgroundBehavior.Should().Be(background);
            actions.devices.HasValue.Should().BeFalse(because: "the next scene can use the same actions");
        }

        [UnityTest]
        public IEnumerator Dispose_Works_WhenTheTestSwitchedTheModuleOff()
        {
            var actions = ActionsOfAGame();
            var glass = new Glass();
            _module.enabled = false;
            yield return null;
            glass.Dispose();
            actions.devices.HasValue.Should().BeFalse();
            _module.enabled.Should().BeTrue();
        }

        [Test]
        public void AModule_OnAnInactiveObject_ChangesNothing()
        {
            var devices = InputSystem.devices.ToArray();
            var background = InputSystem.settings.backgroundBehavior;
            var actions = ActionsOfAGame();
            _events.SetActive(false);
            Action make = () => _ = new Glass(_module);
            make.Should().Throw<InvalidOperationException>().WithMessage("*active*");
            actions.devices.HasValue.Should().BeFalse();
            InputSystem.devices.ToArray().Should().Equal(devices);
            InputSystem.settings.backgroundBehavior.Should().Be(background);
        }

        [UnityTest]
        public IEnumerator AModule_WithoutActions_ChangesNothing()
        {
            _module.UnassignActions();
            yield return null;
            var devices = InputSystem.devices.ToArray();
            var background = InputSystem.settings.backgroundBehavior;
            Action make = () => _ = new Glass(_module);
            make.Should().Throw<InvalidOperationException>().WithMessage("*no actions*");
            InputSystem.devices.ToArray().Should().Equal(devices);
            InputSystem.settings.backgroundBehavior.Should().Be(background);
        }

        [Test]
        public void WithoutAnInputModule_ItSaysWhatIsMissing()
        {
            Object.DestroyImmediate(_events);
            Action make = () => _ = new Glass();
            make.Should().Throw<InvalidOperationException>().WithMessage("*" + nameof(InputSystemUIInputModule) + "*");
        }
    }
}
