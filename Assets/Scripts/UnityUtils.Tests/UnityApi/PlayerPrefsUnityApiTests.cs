using System;
using FluentAssertions;
using NUnit.Framework;
using UnityUtils.UnityApi;

namespace UnityApi
{
    /// <summary>
    /// The same tests for the real PlayerPrefs and for the one in memory, so that both behave the same
    /// </summary>
    [TestFixture(typeof(PlayerPrefsUnityApi)), TestFixture(typeof(InMemoryPlayerPrefsUnityApi))]
    public class PlayerPrefsUnityApiTests<T> where T : IPlayerPrefsUnityApi, new()
    {
        private IPlayerPrefsUnityApi _prefs;
        private string _key;

        [SetUp]
        public void SetUp()
        {
            _prefs = new T();
            _key = $"UnityUtils test {Guid.NewGuid()}"; // Not a key of whoever works on this computer
        }

        [TearDown]
        public void TearDown()
        {
            _prefs.DeleteKey(_key);
            _prefs.Save();
        }

        [Test]
        public void MissingKey_ReturnsDefaults()
        {
            _prefs.HasKey(_key).Should().BeFalse();
            _prefs.GetInt(_key).Should().Be(0);
            _prefs.GetInt(_key, defaultValue: 7).Should().Be(7);
            _prefs.GetFloat(_key).Should().Be(0f);
            _prefs.GetFloat(_key, defaultValue: 0.7f).Should().Be(0.7f);
            _prefs.GetString(_key).Should().Be("");
            _prefs.GetString(_key, defaultValue: "seven").Should().Be("seven");
        }

        [Test]
        public void Int_IsReadBack([Values(int.MinValue, -1, 0, int.MaxValue)] int value)
        {
            _prefs.SetInt(_key, value);

            _prefs.HasKey(_key).Should().BeTrue();
            _prefs.GetInt(_key, defaultValue: 7).Should().Be(value);
        }

        [Test]
        public void Float_IsReadBack([Values(-1.5f, 0f, 0.1f, float.MaxValue)] float value)
        {
            _prefs.SetFloat(_key, value);

            _prefs.HasKey(_key).Should().BeTrue();
            _prefs.GetFloat(_key, defaultValue: 7f).Should().Be(value);
        }

        [Test]
        public void String_IsReadBack([Values("", "text", "two\nlines", "Привіт")] string value)
        {
            _prefs.SetString(_key, value);

            _prefs.HasKey(_key).Should().BeTrue();
            _prefs.GetString(_key, defaultValue: "default").Should().Be(value);
        }

        [Test]
        public void NullString_IsReadBackAsEmpty()
        {
            _prefs.SetString(_key, value: null);

            _prefs.HasKey(_key).Should().BeTrue();
            _prefs.GetString(_key, defaultValue: "default").Should().Be("");
        }

        [Test]
        public void ValueOfAnotherType_CountsAsMissing()
        {
            _prefs.SetString(_key, value: "5");
            _prefs.GetInt(_key, defaultValue: 7).Should().Be(7);
            _prefs.GetFloat(_key, defaultValue: 7f).Should().Be(7f);

            _prefs.SetInt(_key, value: 5);
            _prefs.GetString(_key, defaultValue: "default").Should().Be("default");
            _prefs.GetFloat(_key, defaultValue: 7f).Should().Be(7f);
        }

        [Test]
        public void DeletedKey_IsMissing()
        {
            _prefs.SetInt(_key, value: 5);
            _prefs.DeleteKey(_key);

            _prefs.HasKey(_key).Should().BeFalse();
            _prefs.GetInt(_key, defaultValue: 7).Should().Be(7);
        }

        [Test]
        public void DeletingMissingKey_IsAllowed()
        {
            _prefs.Invoking(prefs => prefs.DeleteKey(_key)).Should().NotThrow();
        }

        [Test]
        public void SavedValue_StaysReadable()
        {
            _prefs.SetInt(_key, value: 5);
            _prefs.Save();

            _prefs.GetInt(_key).Should().Be(5);
        }
    }
}
