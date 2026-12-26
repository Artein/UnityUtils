using System;
using FluentAssertions;
using NUnit.Framework;
using UnityEngine;
using UnityUtils.UnityApi;

namespace UnityApi
{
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
