using FluentAssertions;
using NUnit.Framework;
using UnityEngine;
using UnityUtils.Notification.Animator;

namespace Notification
{
    [TestFixture]
    public class AnimatorStateNotifierTests
    {
        [Test]
        public void EnteredStateAnimatorNotifier_Fires_OnlyWhenStateIsEntered()
        {
            var notifier = ScriptableObject.CreateInstance<EnteredStateAnimatorNotifier>();
            var firedCount = 0;
            notifier.Entered += (_, _, _) => firedCount += 1;

            AssertFiresOnlyOnEnter(notifier, () => firedCount);
        }

        [Test]
        public void EnteredStateAllAnimatorsNotifier_Fires_OnlyWhenStateIsEntered()
        {
            var notifier = ScriptableObject.CreateInstance<EnteredStateAllAnimatorsNotifier>();
            var firedCount = 0;
            notifier.Entered += (_, _, _) => firedCount += 1;

            AssertFiresOnlyOnEnter(notifier, () => firedCount);
        }

        private static void AssertFiresOnlyOnEnter(StateMachineBehaviour notifier, System.Func<int> firedCount)
        {
            try
            {
                notifier.OnStateEnter(animator: null, stateInfo: default, layerIndex: 0);
                firedCount().Should().Be(1);

                notifier.OnStateExit(animator: null, stateInfo: default, layerIndex: 0);
                firedCount().Should().Be(1);
            }
            finally
            {
                Object.DestroyImmediate(notifier);
            }
        }
    }
}
