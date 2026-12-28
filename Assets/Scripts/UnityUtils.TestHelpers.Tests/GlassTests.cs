using System;
using System.Collections;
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

        [SetUp]
        public void MakeAButton()
        {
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
        }

        private static Vector2 Middle => new Vector2(Screen.width, Screen.height) / 2f;

        private static IEnumerator Tap(Glass glass, Vector2 at)
        {
            glass.Touch(TouchPhase.Began, at);
            yield return null;
            glass.Touch(TouchPhase.Ended, at);
            yield return null;
        }

        // A module that is off has no actions
        private InputDevice[] HeardByTheModule()
        {
            return _module.actionsAsset != null ? _module.actionsAsset.devices?.ToArray() : null;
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
        public IEnumerator Dispose_LeavesEverything_AsItWas([Values] bool enabled)
        {
            var devices = InputSystem.devices.ToArray();
            var background = InputSystem.settings.backgroundBehavior;
            _module.enabled = enabled;
            var heard = HeardByTheModule();

            using (new Glass(_module))
            {
                yield return null;
                _module.enabled.Should().BeTrue();
                HeardByTheModule().Should().ContainSingle().Which.Should().BeAssignableTo<Touchscreen>();
            }

            InputSystem.devices.ToArray().Should().Equal(devices);
            InputSystem.settings.backgroundBehavior.Should().Be(background);
            _module.enabled.Should().Be(enabled);
            HeardByTheModule().Should().Equal(heard);
        }

        [UnityTest]
        public IEnumerator Dispose_Works_WhenTheSceneIsGone()
        {
            var glass = new Glass();
            Object.DestroyImmediate(_events);
            yield return null;
            glass.Dispose();
            InputSystem.devices.OfType<Touchscreen>().Should().BeEmpty();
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
