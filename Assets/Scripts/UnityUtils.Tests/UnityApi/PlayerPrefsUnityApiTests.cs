using System;
using FluentAssertions;
using NUnit.Framework;
using UnityEngine;
using UnityUtils.UnityApi;

namespace UnityApi
{
    /// <summary>
    /// The same tests for the real PlayerPrefs and for the one in memory, so that both behave the same
    /// </summary>
    [TestFixture(typeof(PlayerPrefsUnityApi))]
    [TestFixture(typeof(InMemoryPlayerPrefsUnityApi))]
    public class PlayerPrefsUnityApiTests<T> where T : IPlayerPrefsUnityApi, new()
    {
        private IPlayerPrefsUnityApi _prefs;
        private string _key;

        [SetUp] public void SetUp()
        {
            _prefs = new T();
            _key = $"UnityUtils test {Guid.NewGuid()}"; // Not a key of whoever works on this computer
        }

        [TearDown] public void TearDown()
        {
            PlayerPrefs.DeleteKey(_key);
            PlayerPrefs.Save();
        }

        [Test] public void MissingKey_ReturnsDefaults()
        {
            _prefs.HasKey(_key).Should().BeFalse();
            _prefs.GetInt(_key).Should().Be(0);
            _prefs.GetInt(_key, 7).Should().Be(7);
            _prefs.GetFloat(_key).Should().Be(0f);
            _prefs.GetFloat(_key, 0.7f).Should().Be(0.7f);
            _prefs.GetString(_key).Should().Be("");
            _prefs.GetString(_key, "seven").Should().Be("seven");
        }

        [Test] public void Int_IsReadBack([Values(int.MinValue, -1, 0, int.MaxValue)] int value)
        {
            _prefs.SetInt(_key, value);

            _prefs.HasKey(_key).Should().BeTrue();
            _prefs.GetInt(_key, 7).Should().Be(value);
        }

        [Test] public void Float_IsReadBack([Values(-1.5f, 0f, 0.1f, float.MaxValue)] float value)
        {
            _prefs.SetFloat(_key, value);

            _prefs.HasKey(_key).Should().BeTrue();
            _prefs.GetFloat(_key, 7f).Should().Be(value);
        }

        [Test] public void String_IsReadBack([Values("", "text", "two\nlines", "Привіт")] string value)
        {
            _prefs.SetString(_key, value);

            _prefs.HasKey(_key).Should().BeTrue();
            _prefs.GetString(_key, "default").Should().Be(value);
        }

        [Test] public void NullString_IsReadBackAsEmpty()
        {
            _prefs.SetString(_key, null);

            _prefs.HasKey(_key).Should().BeTrue();
            _prefs.GetString(_key, "default").Should().Be("");
        }

        [Test] public void ValueOfAnotherType_CountsAsMissing()
        {
            _prefs.SetString(_key, "5");
            _prefs.GetInt(_key, 7).Should().Be(7);
            _prefs.GetFloat(_key, 7f).Should().Be(7f);

            _prefs.SetInt(_key, 5);
            _prefs.GetString(_key, "default").Should().Be("default");
            _prefs.GetFloat(_key, 7f).Should().Be(7f);
        }

        [Test] public void DeletedKey_IsMissing()
        {
            _prefs.SetInt(_key, 5);
            _prefs.DeleteKey(_key);

            _prefs.HasKey(_key).Should().BeFalse();
            _prefs.GetInt(_key, 7).Should().Be(7);
        }

        [Test] public void DeletingMissingKey_IsAllowed()
        {
            _prefs.Invoking(prefs => prefs.DeleteKey(_key)).Should().NotThrow();
        }

        [Test] public void SavedValue_StaysReadable()
        {
            _prefs.SetInt(_key, 5);
            _prefs.Save();

            _prefs.GetInt(_key).Should().Be(5);
        }
    }

    [TestFixture] public class PlayerPrefsUnityApiSharingTests
    {
        [Test] public void RealOne_UsesUnityPlayerPrefs()
        {
            var key = $"UnityUtils test {Guid.NewGuid()}";
            try
            {
                new PlayerPrefsUnityApi().SetInt(key, 5);
                PlayerPrefs.GetInt(key).Should().Be(5);
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
    }

    [TestFixture] public class InMemoryPlayerPrefsUnityApiTests
    {
        [Test] public void InMemoryOne_NeverTouchesUnityPlayerPrefs_OrAnotherInstance()
        {
            var key = $"UnityUtils test {Guid.NewGuid()}";
            var prefs = new InMemoryPlayerPrefsUnityApi();
            prefs.SetInt(key, 5);
            prefs.Save();

            PlayerPrefs.HasKey(key).Should().BeFalse();
            new InMemoryPlayerPrefsUnityApi().HasKey(key).Should().BeFalse();
        }

        [Test] public void DeleteAll_RemovesEveryKey() // Never tested on the real one: it would delete the saves on this computer
        {
            var prefs = new InMemoryPlayerPrefsUnityApi();
            prefs.SetInt("one", 1);
            prefs.SetString("two", "2");
            prefs.DeleteAll();

            prefs.HasKey("one").Should().BeFalse();
            prefs.HasKey("two").Should().BeFalse();
        }

        [Test] public void HasUnsavedChanges_UntilSaveIsCalled()
        {
            var prefs = new InMemoryPlayerPrefsUnityApi();
            prefs.HasUnsavedChanges.Should().BeFalse();

            prefs.SetInt("key", 1);
            prefs.HasUnsavedChanges.Should().BeTrue();
            prefs.Save();
            prefs.HasUnsavedChanges.Should().BeFalse();

            prefs.DeleteKey("key");
            prefs.HasUnsavedChanges.Should().BeTrue();
            prefs.Save();
            prefs.HasUnsavedChanges.Should().BeFalse();
        }
    }
}
