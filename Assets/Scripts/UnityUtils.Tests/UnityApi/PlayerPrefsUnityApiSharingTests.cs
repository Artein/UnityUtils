using System;
using FluentAssertions;
using NUnit.Framework;
using UnityEngine;
using UnityUtils.UnityApi;

namespace UnityApi
{
    [TestFixture]
    public class PlayerPrefsUnityApiSharingTests
    {
        [Test]
        public void RealOne_UsesUnityPlayerPrefs()
        {
            var key = $"UnityUtils test {Guid.NewGuid()}";

            try
            {
                new PlayerPrefsUnityApi().SetInt(key, value: 5);
                PlayerPrefs.GetInt(key).Should().Be(5);
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
    }
}
