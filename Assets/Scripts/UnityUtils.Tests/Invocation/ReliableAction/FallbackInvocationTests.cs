using System;
using System.Collections.Generic;
using FluentAssertions;
using Invocation.ReliableAction.Helpers;
using NUnit.Framework;
using UnityUtils.Invocation.ReliableAction;
using UnityUtils.UnityApi;

namespace Invocation.ReliableAction
{
    [TestFixture]
    public class FallbackInvocationTests
    {
        private InMemoryPlayerPrefsUnityApi _playerPrefs; // Stays the same between the "app runs" of one test

        [SetUp]
        public void SetUp()
        {
            _playerPrefs = new InMemoryPlayerPrefsUnityApi();
        }

        [Test]
        public void FallbackInvocation_Performs()
        {
            {
                // First "app run"
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);
                var fallbackInvoker = new TestsFallbackInvoker(storage, fallbackInstantiator);
                var _ = new TestsModel_IncrementCounter_ReliableAction(testsModel, storage, fallbackInvoker);

                GC.Collect(0);
            }

            {
                // Consecutive "app run"
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);
                var fallbackInvoker = new TestsFallbackInvoker(storage, fallbackInstantiator);

                fallbackInvoker.Invoke();

                testsModel.Count.Should().Be(1);
            }
        }

        [Test]
        public void FallbackInvocation_DoesNotPerform_WhenNoParticularActionWasSaved()
        {
            {
                // First "app run"
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);

                var secondFallbackInvoker = new SecondTestsFallbackInvoker(storage, fallbackInstantiator);
                var ___ = new EmptyReliableAction(storage, secondFallbackInvoker);

                GC.Collect(0);
            }

            {
                // Consecutive "app run"
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);
                var fallbackInvoker = new TestsFallbackInvoker(storage, fallbackInstantiator);

                fallbackInvoker.Invoke();

                testsModel.Count.Should().Be(0);
            }
        }

        [Test]
        public void FallbackInvocation_Performs_InScheduledOrder()
        {
            {
                // First "app run"
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);
                var fallbackInvoker = new TestsFallbackInvoker(storage, fallbackInstantiator);
                var _ = new TestsModel_IncrementCounter_ReliableAction(testsModel, storage, fallbackInvoker, incrementValue: 2);
                var __ = new TestsModel_IncrementCounter_ReliableAction(testsModel, storage, fallbackInvoker, incrementValue: 3);

                GC.Collect(0);
            }

            {
                // Consecutive "app run"
                var countChanges = new List<int>(2);
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);
                var fallbackInvoker = new TestsFallbackInvoker(storage, fallbackInstantiator);

                void CountChanged(int count)
                {
                    countChanges.Add(count);
                }

                testsModel.CountChanged += CountChanged;

                fallbackInvoker.Invoke();

                testsModel.Count.Should().Be(5);

                countChanges.Should().NotBeEmpty()
                    .And.HaveCount(2)
                    .And.ContainInOrder(2, 5);
            }
        }

        [Test]
        public void FallbackInvocation_Continues_EvenThoughOneOfActions_ThrowsException()
        {
            {
                // First "app run"
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);
                var fallbackInvoker = new TestsFallbackInvoker(storage, fallbackInstantiator);
                var _ = new TestsModel_IncrementCounter_ReliableAction(testsModel, storage, fallbackInvoker);
                var __ = new ThrowsExceptionReliableAction(storage, fallbackInvoker);

                GC.Collect(0);
            }

            {
                // Consecutive "app run"
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);
                var fallbackInvoker = new TestsFallbackInvoker(storage, fallbackInstantiator);

                Action action = () => { fallbackInvoker.Invoke(); };

                action.Should().NotThrow();
                testsModel.Count.Should().Be(1);
                Assertion.Expect_LogException_NotImplementedException();
            }
        }

        [Test]
        public void FallbackInvocation_StatePersists_AcrossMultipleLaunches_WhenSomeInvoker_WasNotInvoked()
        {
            {
                // First "app run"
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);
                var fallbackInvoker = new TestsFallbackInvoker(storage, fallbackInstantiator);
                var _ = new TestsModel_IncrementCounter_ReliableAction(testsModel, storage, fallbackInvoker);
                var __ = new ThrowsExceptionReliableAction(storage, fallbackInvoker);

                var secondFallbackInvoker = new SecondTestsFallbackInvoker(storage, fallbackInstantiator);
                var ___ = new EmptyReliableAction(storage, secondFallbackInvoker);

                GC.Collect(0);
            }

            {
                // Second "app run" — only one invoker invoked
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);

                var secondFallbackInvoker = new SecondTestsFallbackInvoker(storage, fallbackInstantiator);
                secondFallbackInvoker.Invoke();

                GC.Collect(0);
            }

            {
                // Consecutive "app run"
                var testsModel = new TestsModel(_playerPrefs);
                var storage = new ReliableActionsStorage(_playerPrefs);
                var fallbackInstantiator = new TestsReliableActionFallbackInstantiator(testsModel, storage);

                var fallbackInvoker = new TestsFallbackInvoker(storage, fallbackInstantiator);
                fallbackInvoker.Invoke();

                testsModel.Count.Should().Be(1);
                Assertion.Expect_LogException_NotImplementedException();
            }
        }

        [Test]
        public void FallbackInvocation_Performs_AfterEarlierActionWasRemoved()
        {
            {
                // First "app run"
                var run = new AppRun(_playerPrefs);
                var action = run.CreateIncrementAction(incrementValue: 2);
                run.CreateIncrementAction(incrementValue: 3);

                action.Cancel();
            }

            {
                // Consecutive "app run"
                var run = new AppRun(_playerPrefs);

                run.Invoker.Invoke();

                run.CountChanges.Should().Equal(3);
            }
        }

        [Test]
        public void FallbackInvocation_Performs_InScheduledOrder_AfterMiddleActionWasRemoved_AndAnotherAdded()
        {
            {
                // First "app run"
                var run = new AppRun(_playerPrefs);
                run.CreateIncrementAction(incrementValue: 2);
                var action = run.CreateIncrementAction(incrementValue: 3);
                run.CreateIncrementAction(incrementValue: 4);

                action.Cancel();
                run.CreateIncrementAction(incrementValue: 5);
            }

            {
                // Consecutive "app run"
                var run = new AppRun(_playerPrefs);

                run.Invoker.Invoke();

                run.CountChanges.Should().Equal(2, 6, 11);
            }
        }

        [Test]
        public void FallbackInvocation_Performs_ForActionFromPreviousRun_AfterNewActionWasRemoved()
        {
            {
                // First "app run"
                var run = new AppRun(_playerPrefs);
                run.CreateIncrementAction(incrementValue: 2);
            }

            {
                // Second "app run" — no invoker invoked
                var run = new AppRun(_playerPrefs);
                var action = run.CreateIncrementAction(incrementValue: 3);

                action.Cancel();
            }

            {
                // Consecutive "app run"
                var run = new AppRun(_playerPrefs);

                run.Invoker.Invoke();

                run.CountChanges.Should().Equal(2);
            }
        }

        [Test]
        public void FallbackInvocation_Performs_ForLaterAction_AfterAnotherInvoker_TookEarlierOne()
        {
            {
                // First "app run"
                var run = new AppRun(_playerPrefs);
                var _ = new EmptyReliableAction(run.Storage, run.SecondInvoker);
                run.CreateIncrementAction(incrementValue: 3);
            }

            {
                // Second "app run" — only one invoker invoked
                var run = new AppRun(_playerPrefs);

                run.SecondInvoker.Invoke();
            }

            {
                // Consecutive "app run"
                var run = new AppRun(_playerPrefs);

                run.Storage.CreateAndTake(run.SecondInvoker, run.Instantiator).Should().BeEmpty();
                run.Invoker.Invoke();

                run.CountChanges.Should().Equal(3);
            }
        }

        [Test]
        public void FallbackInvocation_DoesNotPerform_AfterStorageWasCleared()
        {
            {
                // First "app run"
                var run = new AppRun(_playerPrefs);
                run.CreateIncrementAction(incrementValue: 2);
            }

            {
                // Second "app run" — clears the action of the first one and its own
                var run = new AppRun(_playerPrefs);
                run.CreateIncrementAction(incrementValue: 3);

                run.Storage.Clear();

                run.Storage.NewActions.Should().BeEmpty();
                _playerPrefs.HasUnsavedChanges.Should().BeFalse();
            }

            {
                // Consecutive "app run"
                var run = new AppRun(_playerPrefs);

                run.Invoker.Invoke();

                run.CountChanges.Should().BeEmpty();
            }
        }

        private class AppRun
        {
            private readonly TestsModel _testsModel;

            public ReliableActionsStorage Storage { get; }
            public TestsReliableActionFallbackInstantiator Instantiator { get; }
            public TestsFallbackInvoker Invoker { get; }
            public SecondTestsFallbackInvoker SecondInvoker { get; }
            public List<int> CountChanges { get; } = new();

            public AppRun(IPlayerPrefsUnityApi playerPrefs)
            {
                _testsModel = new TestsModel(playerPrefs);
                _testsModel.CountChanged += CountChanges.Add;
                Storage = new ReliableActionsStorage(playerPrefs);
                Instantiator = new TestsReliableActionFallbackInstantiator(_testsModel, Storage);
                Invoker = new TestsFallbackInvoker(Storage, Instantiator);
                SecondInvoker = new SecondTestsFallbackInvoker(Storage, Instantiator);
            }

            public TestsModel_IncrementCounter_ReliableAction CreateIncrementAction(int incrementValue)
            {
                return new TestsModel_IncrementCounter_ReliableAction(_testsModel, Storage, Invoker, incrementValue: incrementValue);
            }
        }
    }
}
