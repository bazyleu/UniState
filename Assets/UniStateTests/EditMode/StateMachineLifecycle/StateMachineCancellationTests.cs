using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UniState;
using UniStateTests.Common;

namespace UniStateTests.EditMode.StateMachineLifecycle
{
    [TestFixture]
    public class StateMachineCancellationTests
    {
        private Scenario _scenario;

        [SetUp]
        public void Setup()
        {
            _scenario = new Scenario();

            DumpHelper.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            _scenario.Source.Dispose();
        }

        [Test]
        public void Execute_WhenStateReturnsGoToAfterCancellation_DoesNotCreateNextState()
        {
            _scenario.EndOfCanceledState = transition => transition.GoTo<NextState>();

            var canceled = RunUntilCanceled<CancelingState>();

            CollectionAssert.AreEqual(new[] { nameof(CancelingState) }, _scenario.CreatedStates);
            CollectionAssert.IsEmpty(_scenario.Errors);
            Assert.AreEqual(typeof(CancelingState), canceled.PreviousStateType);
            Assert.AreEqual(typeof(NextState), canceled.RequestedTransition.Creator.StateType);
        }

        [Test]
        public void Execute_WhenStateReturnsGoBackAfterCancellation_DoesNotCreatePreviousState()
        {
            _scenario.EndOfCanceledState = transition => transition.GoBack();

            RunUntilCanceled<FirstState>();

            CollectionAssert.AreEqual(
                new[] { nameof(FirstState), nameof(CancelingState) },
                _scenario.CreatedStates);
            CollectionAssert.IsEmpty(_scenario.Errors);
        }

        [Test]
        public void Execute_WhenStateThrowsAfterCancellation_ReportsErrorAndDoesNotRecover()
        {
            _scenario.EndOfCanceledState = _ => throw new InvalidOperationException("Failure after cancellation.");

            RunUntilCanceled<FirstState>();

            CollectionAssert.AreEqual(
                new[] { nameof(FirstState), nameof(CancelingState) },
                _scenario.CreatedStates);
            CollectionAssert.AreEqual(new[] { StateMachineErrorType.StateExecuting }, _scenario.Errors);
        }

        [Test]
        public void Execute_WhenStateExitsAfterCancellation_IsListedAsCanceledOnly()
        {
            _scenario.EndOfCanceledState = transition => transition.GoToExit();

            RunUntilCanceled<CancelingState>();

            CollectionAssert.AreEqual(
                new[] { "start -> CancelingState", "CancelingState -> canceled" },
                DumpHelper.GetRecentEvents());
        }

        [Test]
        public void Execute_WithCanceledToken_DoesNotCreateInitialState()
        {
            _scenario.Source.Cancel();

            var canceled = RunUntilCanceled<FirstState>();

            CollectionAssert.IsEmpty(_scenario.CreatedStates);
            CollectionAssert.IsEmpty(_scenario.Errors);
            Assert.AreEqual(1, _scenario.Changes.Count);
            Assert.IsNull(canceled.PreviousStateType);
            Assert.IsNull(canceled.RequestedTransition);
            CollectionAssert.AreEqual(
                new[] { "start -> FirstState", "FirstState -> canceled" },
                DumpHelper.GetRecentEvents());
        }

        private StateMachineStateChangedData RunUntilCanceled<TState>() where TState : class, IState<EmptyPayload>
        {
            var stateMachine = new TrackingStateMachine(_scenario);
            stateMachine.SetResolver(new TestResolver(_scenario));

            Assert.Catch<OperationCanceledException>(() =>
                stateMachine.Execute<TState>(_scenario.Source.Token).GetAwaiter().GetResult());

            var lastChange = _scenario.Changes.Last();

            Assert.IsFalse(stateMachine.IsExecuting);
            Assert.AreEqual(StateMachineStateChangeType.Canceled, lastChange.ChangeType);

            return lastChange;
        }

        private sealed class Scenario
        {
            public readonly CancellationTokenSource Source = new();
            public readonly List<string> CreatedStates = new();
            public readonly List<StateMachineErrorType> Errors = new();
            public readonly List<StateMachineStateChangedData> Changes = new();

            public Func<IStateTransitionFacade, StateTransitionInfo> EndOfCanceledState { get; set; }
        }

        private sealed class TrackingStateMachine : StateMachine
        {
            private readonly Scenario _scenario;

            public TrackingStateMachine(Scenario scenario)
            {
                _scenario = scenario;
            }

            protected override void HandleStateChanged(StateMachineStateChangedData changeData)
            {
                _scenario.Changes.Add(changeData);
            }

            protected override void HandleError(StateMachineErrorData errorData)
            {
                _scenario.Errors.Add(errorData.ErrorType);
            }
        }

        private sealed class TestResolver : ITypeResolver
        {
            private readonly Scenario _scenario;

            public TestResolver(Scenario scenario)
            {
                _scenario = scenario;
            }

            public object Resolve(Type type)
            {
                _scenario.CreatedStates.Add(type.Name);

                if (type == typeof(FirstState))
                {
                    return new FirstState();
                }

                if (type == typeof(CancelingState))
                {
                    return new CancelingState(_scenario);
                }

                if (type == typeof(NextState))
                {
                    return new NextState();
                }

                throw new InvalidOperationException(type.FullName);
            }
        }

        private sealed class FirstState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoTo<CancelingState>());
        }

        // The run is canceled while the state waits for an operation that ignores the token.
        private sealed class CancelingState : StateBase
        {
            private readonly Scenario _scenario;

            public CancelingState(Scenario scenario)
            {
                _scenario = scenario;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _scenario.Source.Cancel();

                return UniTask.FromResult(_scenario.EndOfCanceledState(Transition));
            }
        }

        private sealed class NextState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoToExit());
        }
    }
}
