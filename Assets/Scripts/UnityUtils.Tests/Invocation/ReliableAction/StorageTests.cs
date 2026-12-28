using System;
using System.Collections.Generic;
using FluentAssertions;
using Invocation.ReliableAction.Helpers;
using NSubstitute;
using NUnit.Framework;
using UnityUtils.Invocation.ReliableAction;
using UnityUtils.UnityApi;

namespace Invocation.ReliableAction
{
    [TestFixture]
    public class StorageTests
    {
        private IPlayerPrefsUnityApi _playerPrefs;
        private IReliableActionsStorage _storage;
        private IFallbackInvoker _invoker;
        private TestsModel _testsModel;
        private IReliableActionFallbackInstantiator _fallbackInstantiator;

        [SetUp]
        public void OnSetUp()
        {
            _playerPrefs = new InMemoryPlayerPrefsUnityApi();
            _storage = new ReliableActionsStorage(_playerPrefs);
            _invoker = Substitute.For<IFallbackInvoker>();
            _testsModel = new TestsModel(_playerPrefs);
            _fallbackInstantiator = new TestsReliableActionFallbackInstantiator(_testsModel, _storage);
        }

        [Test]
        public void ReliableActionsStorage_ContainsReliableAction_AfterItWasCreated()
        {
            var reliableAction = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker);

            _storage.NewActions.Should().ContainSingle(a => a.Equals(reliableAction));
        }

        [Test]
        public void ReliableActionsStorage_ContainsNoReliableAction_AfterItWasInvoked()
        {
            var action = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker);
            action.TryInvoke();

            _storage.NewActions.Should().BeEmpty();
        }

        [Test]
        public void ReliableActionsStorage_ContainsNoReliableAction_AfterItWasCancelled()
        {
            var action = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker);
            action.Cancel();

            _storage.NewActions.Should().BeEmpty();
        }

        [Test]
        public void ReliableActionsStorage_TakeMethod_ReturnsAllActions_WithPassedFallbackInvoker()
        {
            var invoker2 = Substitute.For<IFallbackInvoker>();
            var action = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker);
            var action2 = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, invoker2);
            var action3 = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker);

            var takenActions = _storage.CreateAndTake(_invoker, _fallbackInstantiator);

            takenActions.Should().NotBeEmpty()
                .And.HaveCount(2)
                .And.Contain(action)
                .And.Contain(action3)
                .And.NotContain(action2);
        }

        [Test]
        public void ReliableActionsStorage_HasNoActions_After_TakeMethod_WithPassedFallbackInvoker()
        {
            var invoker2 = Substitute.For<IFallbackInvoker>();
            var action = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker);
            var action2 = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, invoker2);
            var action3 = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker);

            var _ = _storage.CreateAndTake(_invoker, _fallbackInstantiator);

            _storage.NewActions.Should().NotBeEmpty()
                .And.HaveCount(1)
                .And.Contain(action2)
                .And.NotContain(action)
                .And.NotContain(action3);
        }

        [Test]
        public void ReliableActionsStorage_Remove_Method_ReturnsFalse_WhenNothingWasRemoved()
        {
            var secondStorage = new ReliableActionsStorage(_playerPrefs);
            var actionFromSecondStorage = new TestsModel_IncrementCounter_ReliableAction(_testsModel, secondStorage, _invoker);

            var wasRemoved = _storage.Remove(actionFromSecondStorage);

            wasRemoved.Should().Be(false);
        }

        [Test]
        public void ReliableActionsStorage_ContainsNoReliableActions_AfterAllWereInvoked_InScheduledOrder()
        {
            var action = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker, incrementValue: 2);
            var action2 = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker, incrementValue: 3);

            action.TryInvoke();
            action2.TryInvoke();

            _testsModel.Count.Should().Be(5);
            _storage.NewActions.Should().BeEmpty();
        }

        [Test]
        public void ReliableActionsStorage_TakeMethod_LeavesNewAction_OfAnotherInvoker_WithSameSupportedTypes()
        {
            var invoker = new TestsFallbackInvoker(_storage, _fallbackInstantiator);
            var invoker2 = new TestsFallbackInvoker(_storage, _fallbackInstantiator);
            var action = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, invoker);
            var action2 = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, invoker2);

            var takenActions = _storage.CreateAndTake(invoker, _fallbackInstantiator);

            takenActions.Should().Equal(action);
            _storage.NewActions.Should().Equal(action2);
        }

        [Test]
        public void ReliableActionsStorage_TakeMethod_DeletesSave_OfActionFromPreviousRun()
        {
            var _ = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker);
            var nextRunStorage = new ReliableActionsStorage(_playerPrefs);
            var fallbackAction = Substitute.For<IReliableAction>();
            var fallbackInstantiator = Substitute.For<IReliableActionFallbackInstantiator>();
            fallbackInstantiator.Instantiate(typeof(TestsModel_IncrementCounter_ReliableAction)).Returns(fallbackAction);
            var invoker = new TestsFallbackInvoker(nextRunStorage, fallbackInstantiator);
            string loadedSaveKey = null;
            fallbackAction.Load(Arg.Do<string>(saveKey => loadedSaveKey = saveKey));

            var takenActions = nextRunStorage.CreateAndTake(invoker, fallbackInstantiator);

            takenActions.Should().Equal(fallbackAction);
            loadedSaveKey.Should().NotBeNullOrEmpty();

            Received.InOrder(() =>
            {
                fallbackAction.Load(loadedSaveKey);
                fallbackAction.DeleteSave(loadedSaveKey);
            });
        }

        [Test]
        public void ReliableActionsStorage_TakeMethod_ReturnsAllActions_EvenThoughOneOfThem_FailsToDeleteItsSave()
        {
            var fallbackAction = Substitute.For<IReliableAction>();
            var fallbackAction2 = Substitute.For<IReliableAction>();
            fallbackAction.When(a => a.DeleteSave(Arg.Any<string>())).Do(_ => throw new NotImplementedException());
            var (nextRunStorage, fallbackInstantiator) = SaveTwoActions_AndRestart(fallbackAction, fallbackAction2);
            var invoker = new TestsFallbackInvoker(nextRunStorage, fallbackInstantiator);

            var takenActions = nextRunStorage.CreateAndTake(invoker, fallbackInstantiator);

            takenActions.Should().Equal(fallbackAction, fallbackAction2);
            Assertion.Expect_LogException_NotImplementedException();
        }

        [Test]
        public void ReliableActionsStorage_TakeMethod_LosesNoActions_WhenOneOfThem_FailsToLoad()
        {
            var fallbackAction = Substitute.For<IReliableAction>();
            var fallbackAction2 = Substitute.For<IReliableAction>();
            fallbackAction2.When(a => a.Load(Arg.Any<string>())).Do(_ => throw new NotImplementedException());
            var (nextRunStorage, fallbackInstantiator) = SaveTwoActions_AndRestart(fallbackAction, fallbackAction2);
            var invoker = new TestsFallbackInvoker(nextRunStorage, fallbackInstantiator);

            nextRunStorage.Invoking(s => s.CreateAndTake(invoker, fallbackInstantiator)).Should().Throw<NotImplementedException>();

            var laterRunStorage = new ReliableActionsStorage(_playerPrefs);
            laterRunStorage.CreateAndTake(invoker, _fallbackInstantiator).Should().HaveCount(2);
        }

        [Test]
        public void ReliableActionsStorage_ReusesSaveKeys_OfRemovedActions()
        {
            var saveKeys = new HashSet<string>();
            var action = CreateAction();
            _storage.Add(action);

            for (var i = 0; i < 10; i += 1)
            {
                var nextAction = CreateAction();
                _storage.Add(nextAction);
                _storage.Remove(action);
                action = nextAction;
            }

            saveKeys.Should().HaveCount(2); // There were never more than two actions at once

            IReliableAction CreateAction()
            {
                var newAction = Substitute.For<IReliableAction>();
                newAction.Save(Arg.Do<string>(saveKey => saveKeys.Add(saveKey)));
                return newAction;
            }
        }

        private (ReliableActionsStorage, IReliableActionFallbackInstantiator) SaveTwoActions_AndRestart(IReliableAction fallbackAction,
            IReliableAction fallbackAction2)
        {
            var _ = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker);
            var __ = new TestsModel_IncrementCounter_ReliableAction(_testsModel, _storage, _invoker);

            var fallbackInstantiator = Substitute.For<IReliableActionFallbackInstantiator>();
            fallbackInstantiator.Instantiate(typeof(TestsModel_IncrementCounter_ReliableAction)).Returns(fallbackAction, fallbackAction2);
            return (new ReliableActionsStorage(_playerPrefs), fallbackInstantiator);
        }
    }
}
