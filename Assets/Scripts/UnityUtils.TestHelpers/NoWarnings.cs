using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_6000_7_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace UnityUtils.TestHelpers
{
    /// <summary>
    /// Makes a test fail when a warning is logged that the test did not announce with <see cref="Expect"/>. Unity does that only for errors, so
    /// warnings would pile up unseen. Every assembly of tests needs a class of its own for it. It holds for all tests in the namespace of that
    /// class and below, because NUnit runs a set-up fixture around them:
    /// <code>
    /// [SetUpFixture]
    /// public sealed class NoWarningsHere : NoWarnings { }
    /// </code>
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [NoAutoStaticsCleanup] // Every run of the tests begins with empty lists
#endif
    [NoWarningsAfterEveryTest]
    public abstract class NoWarnings
    {
        // Unity's own sound says this. It depends on the computer and the moment, and not on the tests
        private static readonly string[] OfTheComputer =
        {
            // The computer is busy, for example while scripts load
            "ADTM: Control thread waiting for realtime thread timed out",
            // Somebody connected headphones, and they were not ready at once. Unity tries again by itself
            "Default audio device was changed, but the audio system failed to initialize it. Attempting to reset sound system."
        };

        // Somebody who stops the tests in the Editor also stops the end below, and then this goes on listening. It must not collect for ever
        private const int Enough = 50;

        private static readonly List<string> Surprises = new();
        private static readonly List<string> Expected = new();

        [OneTimeSetUp]
        public void Listen()
        {
            Application.logMessageReceivedThreaded -= Hear;
            Take();
            Application.logMessageReceivedThreaded += Hear;
        }

        [OneTimeTearDown]
        public void Stop()
        {
            Application.logMessageReceivedThreaded -= Hear;
            Check();
        }

        /// <summary> From now on the test provokes one warning with these words. It fails when the warning does not come </summary>
        public static void Expect(string words)
        {
            lock (Surprises)
            {
                Expected.Add(words);
            }
        }

        /// <summary> Runs after every test and its tear-down. What was seen so far is forgotten, so that the next test does not fail too </summary>
        public static void Check()
        {
            var (surprises, missing) = Take();
            Assert.That(surprises, Is.Empty, $"warnings that no test expects: {surprises.Length}");
            Assert.That(missing, Is.Empty, $"expected warnings that did not come: {missing.Length}");
        }

        // Any thread can log
        private static void Hear(string text, string stack, LogType type)
        {
            if (type != LogType.Warning || OfTheComputer.Any(text.StartsWith)) return;

            lock (Surprises)
            {
                var at = Expected.FindIndex(text.Contains);

                if (at >= 0) Expected.RemoveAt(at);
                else if (Surprises.Count < Enough) Surprises.Add(text + "\n" + stack);
            }
        }

        private static (string[] surprises, string[] missing) Take()
        {
            lock (Surprises)
            {
                var all = (Surprises.ToArray(), Expected.ToArray());
                Surprises.Clear();
                Expected.Clear();
                return all;
            }
        }
    }

    /// <summary> Unity ends a test with it when the tear-down is over too, so a warning there makes the right test fail </summary>
    internal sealed class NoWarningsAfterEveryTestAttribute : Attribute, IOuterUnityTestAction
    {
        public IEnumerator BeforeTest(ITest test)
        {
            yield break;
        }

        public IEnumerator AfterTest(ITest test)
        {
            NoWarnings.Check();
            yield break;
        }
    }
}
