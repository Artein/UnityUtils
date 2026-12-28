using NUnit.Framework;
using UnityEngine;
using UnityUtils.TestHelpers;

namespace TestHelpers
{
    /// <summary> This is all that a namespace needs </summary>
    [SetUpFixture]
    public sealed class NoWarningsHere : NoWarnings { }

    [TestFixture]
    public class NoWarningsTests
    {
        // If nobody listened, this warning would not be seen here either
        [Test]
        public void AWarning_ThatNobodyExpects_FailsTheTest()
        {
            Debug.LogWarning("A surprise");
            AssertFails("A surprise");
            Assert.That(NoWarnings.Check, Throws.Nothing, message: "one warning fails one test, and not the next one too");
        }

        [Test]
        public void AnExpectedWarning_IsFine_Once()
        {
            NoWarnings.Expect("(planned)");
            Debug.LogWarning("This is (planned).");
            Assert.That(NoWarnings.Check, Throws.Nothing);

            NoWarnings.Expect("(planned)");
            Debug.LogWarning("This is (planned).");
            Debug.LogWarning("This is (planned), but not twice.");
            AssertFails("but not twice");
        }

        [Test]
        public void AWarning_BeforeItIsExpected_FailsTheTest()
        {
            Debug.LogWarning("Too early");
            NoWarnings.Expect("Too early");
            AssertFails("Too early");
        }

        [Test]
        public void AnExpectedWarning_ThatDoesNotCome_FailsTheTest()
        {
            NoWarnings.Expect("Still to come");
            AssertFails(words: "Still to come", reason: "expected warnings that did not come");
        }

        [Test]
        public void Messages_AreNoWarnings()
        {
            Debug.Log("All is well");
            Assert.That(NoWarnings.Check, Throws.Nothing);
        }

        // The words are exactly those of Unity. Anything else about the sound is still a surprise
        [Test]
        public void HeadphonesThatConnect_FailNoTest()
        {
            Debug.LogWarning("Default audio device was changed, but the audio system failed to initialize it. Attempting to reset sound system. ");
            Assert.That(NoWarnings.Check, Throws.Nothing);

            Debug.LogWarning("Default audio device is gone");
            AssertFails("Default audio device is gone");
        }

        // The number makes sure that these tests do not swallow a real warning
        private static void AssertFails(string words, string reason = "warnings that no test expects")
        {
            Assert.That(NoWarnings.Check, Throws.InstanceOf<AssertionException>().With.Message.Contains(words).And.Message.Match(reason + @": 1\b"));
        }
    }
}
