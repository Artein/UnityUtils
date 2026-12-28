using FluentAssertions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityUtils.UnityApi;

namespace UnityApi
{
    [TestFixture]
    public class CarefulPlayerPrefsUnityApiTests
    {
        /// <summary> Keeps what it has, but takes nothing new while it is full </summary>
        private sealed class FullDevice : IPlayerPrefsUnityApi
        {
            private readonly IPlayerPrefsUnityApi _saved;

            public FullDevice(IPlayerPrefsUnityApi saved)
            {
                _saved = saved;
            }

            public bool Full { get; set; } = true;

            public bool HasKey(string key)
            {
                return _saved.HasKey(key);
            }

            public int GetInt(string key, int defaultValue = 0)
            {
                return _saved.GetInt(key, defaultValue);
            }

            public void SetInt(string key, int value)
            {
                NeedRoom(key);
                _saved.SetInt(key, value);
            }

            public float GetFloat(string key, float defaultValue = 0f)
            {
                return _saved.GetFloat(key, defaultValue);
            }

            public void SetFloat(string key, float value)
            {
                NeedRoom(key);
                _saved.SetFloat(key, value);
            }

            public string GetString(string key, string defaultValue = "")
            {
                return _saved.GetString(key, defaultValue);
            }

            public void SetString(string key, string value)
            {
                NeedRoom(key);
                _saved.SetString(key, value);
            }

            public void DeleteKey(string key)
            {
                _saved.DeleteKey(key);
            }

            public void DeleteAll()
            {
                _saved.DeleteAll();
            }

            public void Save()
            {
                NeedRoom("saving");
                _saved.Save();
            }

            private void NeedRoom(string what)
            {
                if (Full) throw new PlayerPrefsException($"no room for {what}");
            }
        }

        private InMemoryPlayerPrefsUnityApi _saved;
        private FullDevice _device;
        private CarefulPlayerPrefsUnityApi _prefs;

        [SetUp]
        public void SetUp()
        {
            _saved = new InMemoryPlayerPrefsUnityApi();
            _device = new FullDevice(_saved);
            _prefs = new CarefulPlayerPrefsUnityApi(_device);
        }

        [Test]
        public void WithRoom_EverythingIsPassedOn()
        {
            _device.Full = false;
            _prefs.SetInt(key: "int", value: 1);
            _prefs.SetFloat(key: "float", value: 0.5f);
            _prefs.SetString(key: "string", value: "text");
            _prefs.Save();

            _saved.GetInt("int").Should().Be(1);
            _saved.GetFloat("float").Should().Be(0.5f);
            _saved.GetString("string").Should().Be("text");
            _saved.HasUnsavedChanges.Should().BeFalse();
            _prefs.Inner.Should().BeSameAs(_device);

            _prefs.DeleteKey("int");
            _saved.HasKey("int").Should().BeFalse();
            _prefs.DeleteAll();
            _saved.HasKey("string").Should().BeFalse();
        }

        [Test]
        public void WithoutRoom_ValuesCountUntilTheGameIsClosed_AndErrorsAreLogged()
        {
            ExpectNoRoomFor("int", "float", "string", "saving");
            _prefs.SetInt(key: "int", value: 1);
            _prefs.SetFloat(key: "float", value: 0.5f);
            _prefs.SetString(key: "string", value: "text");
            _prefs.Save();

            _prefs.HasKey("int").Should().BeTrue();
            _prefs.GetInt("int").Should().Be(1);
            _prefs.GetFloat("float").Should().Be(0.5f);
            _prefs.GetString("string").Should().Be("text");
            _saved.HasKey("int").Should().BeFalse();
        }

        [Test]
        public void WhenThereIsRoomAgain_SaveWritesWhatIsLeft()
        {
            ExpectNoRoomFor("one", "two");
            _prefs.SetInt(key: "one", value: 1);
            _prefs.SetInt(key: "two", value: 2);
            _device.Full = false;
            _prefs.Save();

            _saved.GetInt("one").Should().Be(1);
            _saved.GetInt("two").Should().Be(2);
            _saved.HasUnsavedChanges.Should().BeFalse();
        }

        [Test]
        public void TheNewestValueCounts()
        {
            ExpectNoRoomFor("key", "key");
            _prefs.SetInt(key: "key", value: 1);
            _prefs.SetInt(key: "key", value: 2);
            _prefs.GetInt("key").Should().Be(2);

            _device.Full = false;
            _prefs.SetInt(key: "key", value: 3);
            _prefs.Save();
            _saved.GetInt("key").Should().Be(3);
            _prefs.GetInt("key").Should().Be(3);
        }

        [Test]
        public void DeletedValues_AreNotWrittenLater([Values] bool all)
        {
            ExpectNoRoomFor("key");
            _prefs.SetInt(key: "key", value: 1);

            if (all) _prefs.DeleteAll();
            else _prefs.DeleteKey("key");

            _prefs.HasKey("key").Should().BeFalse();
            _device.Full = false;
            _prefs.Save();
            _saved.HasKey("key").Should().BeFalse();
        }

        [Test]
        public void ValueOfAnotherType_CountsAsMissing_AndNullIsAnEmptyText()
        {
            ExpectNoRoomFor("number", "text");
            _prefs.SetInt(key: "number", value: 1);
            _prefs.SetString(key: "text", value: null);

            _prefs.GetString(key: "number", defaultValue: "missing").Should().Be("missing");
            _prefs.GetString(key: "text", defaultValue: "missing").Should().BeEmpty();
        }

        private static void ExpectNoRoomFor(params string[] what)
        {
            foreach (var one in what)
            {
                LogAssert.Expect(LogType.Exception, $"PlayerPrefsException: no room for {one}");
            }
        }
    }
}
