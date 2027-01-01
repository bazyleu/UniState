using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UniState;
using UniStateTests.Common;

namespace UniStateTests.EditMode.Debugging
{
    [TestFixture]
    public class UniStateDebugTests
    {
        private static readonly string[] NoStateMachines = { "No state machines are running." };

        private static readonly string[] FailingRunEvents =
        {
            "start -> GoToFailingState",
            "GoToFailingState -> FailingState",
            "StateExecuting in FailingState: InvalidOperationException: First line",
            "FailingState -> exit"
        };

        private CancellationTokenSource _source;
        private TestResolver _resolver;

        [SetUp]
        public void Setup()
        {
            _source = new CancellationTokenSource();
            _resolver = new TestResolver();

            DumpHelper.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            _source.Cancel();
            _source.Dispose();
        }

        [Test]
        public void Dump_WithParallelNestedStateMachines_ShowsThemUnderTheirStates()
        {
            Run<RootState>();

            CollectionAssert.AreEqual(new[]
            {
                "RootState  Execute",
                "  UiState  Execute",
                "    WaitingState  Execute",
                "  LogicState  Execute"
            }, DumpHelper.GetStateMachines());
        }

        [Test]
        public void Dump_WithStateMachineInSubState_ShowsItUnderCompositeState()
        {
            Run<CompositeState>();

            CollectionAssert.AreEqual(new[]
            {
                "CompositeState  Execute",
                "  WaitingState  Execute"
            }, DumpHelper.GetStateMachines());
        }

        [Test]
        public void Dump_WhenStateMachineOutlivesItsState_ShowsItSeparately()
        {
            Run<LeakingState>();

            CollectionAssert.AreEqual(new[]
            {
                "LogicState  Execute  back: LeakingState",
                "WaitingState  Execute"
            }, DumpHelper.GetStateMachines());
        }

        [Test]
        public void Dump_AfterGoBack_ShowsStateMachineOfPreviousVisitSeparately()
        {
            Run<RevisitedState>();

            CollectionAssert.AreEqual(new[]
            {
                "RevisitedState  Execute",
                "  WaitingState  Execute",
                "WaitingState  Execute"
            }, DumpHelper.GetStateMachines());
        }

        [Test]
        public void Dump_WhenStateMachinesShareTransition_ShowsNestedOneUnderItsState()
        {
            Run<SharingSourceState>();

            CollectionAssert.AreEqual(new[]
            {
                "SharingTargetState  Execute  back: SharingSourceState",
                "  SharingTargetState  Execute  back: SharingSourceState"
            }, DumpHelper.GetStateMachines());
        }

        [Test]
        public void Dump_WithGenericState_ShowsItsTypeArguments()
        {
            Run<GenericState<int>>();

            CollectionAssert.AreEqual(new[] { "GenericState<Int32>  Execute" }, DumpHelper.GetStateMachines());
        }

        [Test]
        public void Dump_WhenFirstStateWaitsInInitialize_ShowsPhase()
        {
            Run<InitializingState>();

            CollectionAssert.AreEqual(new[] { "InitializingState  Initialize" }, DumpHelper.GetStateMachines());
        }

        [Test]
        public void Dump_WhenNextStateWaitsInInitialize_ShowsBothStates()
        {
            Run<GoToInitializingState>();

            CollectionAssert.AreEqual(new[] { "GoToInitializingState -> InitializingState  Initialize" },
                DumpHelper.GetStateMachines());
            Assert.AreEqual("GoToInitializingState -> InitializingState", DumpHelper.GetRecentEvents().Last());
        }

        [Test]
        public void Dump_WhenStateWaitsInExit_ShowsBothStates()
        {
            Run<ExitingState>();

            CollectionAssert.AreEqual(new[] { "ExitingState -> WaitingState  Exit" }, DumpHelper.GetStateMachines());
            Assert.AreEqual("ExitingState -> WaitingState", DumpHelper.GetRecentEvents().Last());
        }

        [Test]
        public void Dump_WhenNextStateInitializesBeforeExit_KeepsStateMachinesOfExitingState()
        {
            Run<GoToEarlyInitializingState>();

            CollectionAssert.AreEqual(new[]
            {
                "GoToEarlyInitializingState -> EarlyInitializingState  Initialize",
                "  WaitingState  Execute"
            }, DumpHelper.GetStateMachines());
        }

        [Test]
        public void Dump_AfterExit_ShowsItInRecentEvents()
        {
            Run<GoToExitState>();

            CollectionAssert.AreEqual(NoStateMachines, DumpHelper.GetStateMachines());
            CollectionAssert.AreEqual(new[] { "start -> GoToExitState", "GoToExitState -> exit" },
                DumpHelper.GetRecentEvents());
        }

        [Test]
        public void Dump_AfterErrorAndExit_ShowsRecentEventsOnly()
        {
            Run<GoToFailingState>();

            CollectionAssert.AreEqual(NoStateMachines, DumpHelper.GetStateMachines());
            CollectionAssert.AreEqual(FailingRunEvents, DumpHelper.GetRecentEvents());
        }

        [Test]
        public void Dump_WhenStateCannotBeCreated_ShowsFailedTransition()
        {
            Run<GoToUnregisteredState>();

            CollectionAssert.AreEqual(NoStateMachines, DumpHelper.GetStateMachines());
            CollectionAssert.AreEqual(new[]
            {
                "start -> GoToUnregisteredState",
                "GoToUnregisteredState -> UnregisteredState",
                "StateMachineFail in GoToUnregisteredState -> UnregisteredState: " +
                "InvalidOperationException: UnregisteredState is not registered",
                "GoToUnregisteredState -> UnregisteredState -> failed"
            }, DumpHelper.GetRecentEvents());
        }

        [Test]
        public void Dump_WhenExceptionMessageThrows_ShowsExceptionTypeAndRecovery()
        {
            Run<BrokenExceptionState>();

            CollectionAssert.AreEqual(new[]
            {
                "start -> BrokenExceptionState",
                "StateExecuting in BrokenExceptionState: BrokenException",
                "BrokenExceptionState -> exit"
            }, DumpHelper.GetRecentEvents());
        }

        [Test]
        public void Dump_AfterCancellation_ShowsItInRecentEvents()
        {
            Run<WaitingState>();
            _source.Cancel();

            CollectionAssert.AreEqual(NoStateMachines, DumpHelper.GetStateMachines());
            CollectionAssert.AreEqual(new[] { "start -> WaitingState", "WaitingState -> canceled" },
                DumpHelper.GetRecentEvents());
        }

        [Test]
        public void Dump_AfterManyTransitions_KeepsLatestRecentEvents()
        {
            for (var i = 0; i < 20; i++)
            {
                Run<GoToFailingState>();
            }

            CollectionAssert.AreEqual(FailingRunEvents.Concat(FailingRunEvents).Concat(FailingRunEvents),
                DumpHelper.GetRecentEvents());
        }

        [Test]
        public void Dump_AfterReset_ShowsRunningStateMachineAgainAfterItsNextTransition()
        {
            Run<SignalState>();
            DumpHelper.Reset();

            CollectionAssert.AreEqual(NoStateMachines, DumpHelper.GetStateMachines());

            _resolver.Signal.TrySetResult();

            CollectionAssert.AreEqual(new[] { "WaitingState  Execute  back: SignalState" },
                DumpHelper.GetStateMachines());
        }

        [Test]
        public void Dump_WhenStateMachineIsCanceledAfterReset_ShowsCancellation()
        {
            Run<WaitingState>();
            DumpHelper.Reset();
            _source.Cancel();

            CollectionAssert.AreEqual(NoStateMachines, DumpHelper.GetStateMachines());
            CollectionAssert.AreEqual(new[] { "WaitingState -> canceled" }, DumpHelper.GetRecentEvents());
        }

        [Test]
        public void Dump_AfterRunWithCanceledToken_ShowsNewStateMachineSeparately()
        {
            Run<RestartingState>();
            Run<WaitingState>();

            CollectionAssert.AreEqual(new[]
            {
                "RestartingState  Execute",
                "WaitingState  Execute"
            }, DumpHelper.GetStateMachines());
        }

        private void Run<TState>() where TState : class, IState<EmptyPayload> =>
            _resolver.CreateStateMachine().Execute<TState>(_source.Token).Forget();

        private sealed class SilentStateMachine : StateMachine
        {
            protected override void HandleError(StateMachineErrorData errorData)
            {
            }
        }

        private sealed class TestResolver : ITypeResolver
        {
            private readonly Dictionary<Type, Func<object>> _factories;
            private readonly HashSet<Type> _createdStates = new();

            public UniTaskCompletionSource Signal { get; } = new();
            public StateTransitionInfo SharedTransition { get; set; }

            public TestResolver()
            {
                _factories = new Dictionary<Type, Func<object>>
                {
                    [typeof(RootState)] = () => new RootState(CreateStateMachine(), CreateStateMachine()),
                    [typeof(UiState)] = () => new UiState(CreateStateMachine()),
                    [typeof(LogicState)] = () => new LogicState(),
                    [typeof(WaitingState)] = () => new WaitingState(),
                    [typeof(LeakingState)] = () => new LeakingState(CreateStateMachine()),
                    [typeof(RevisitedState)] =
                        () => new RevisitedState(CreateStateMachine(), IsFirst<RevisitedState>()),
                    [typeof(GoBackState)] = () => new GoBackState(),
                    [typeof(SharingSourceState)] = () => new SharingSourceState(this),
                    [typeof(SharingTargetState)] =
                        () => new SharingTargetState(CreateStateMachine(), IsFirst<SharingTargetState>()),
                    [typeof(GenericState<int>)] = () => new GenericState<int>(),
                    [typeof(InitializingState)] = () => new InitializingState(),
                    [typeof(GoToInitializingState)] = () => new GoToInitializingState(),
                    [typeof(ExitingState)] = () => new ExitingState(),
                    [typeof(EarlyInitializingState)] = () => new EarlyInitializingState(),
                    [typeof(GoToEarlyInitializingState)] =
                        () => new GoToEarlyInitializingState(CreateStateMachine()),
                    [typeof(GoToExitState)] = () => new GoToExitState(),
                    [typeof(FailingState)] = () => new FailingState(),
                    [typeof(GoToFailingState)] = () => new GoToFailingState(),
                    [typeof(GoToUnregisteredState)] = () => new GoToUnregisteredState(),
                    [typeof(BrokenExceptionState)] = () => new BrokenExceptionState(),
                    [typeof(SignalState)] = () => new SignalState(Signal),
                    [typeof(RestartingState)] = () => new RestartingState(CreateStateMachine()),
                    [typeof(CompositeState)] = () => new CompositeState(),
                    [typeof(IEnumerable<ISubState<CompositeState, EmptyPayload>>)] =
                        () => new[] { new SubState(CreateStateMachine()) }
                };
            }

            public object Resolve(Type type) => _factories.TryGetValue(type, out var factory)
                ? factory()
                : throw new InvalidOperationException($"{type.Name} is not registered");

            public IStateMachine CreateStateMachine()
            {
                var stateMachine = new SilentStateMachine();
                stateMachine.SetResolver(this);

                return stateMachine;
            }

            private bool IsFirst<TState>() => _createdStates.Add(typeof(TState));
        }

        private sealed class RootState : StateBase
        {
            private readonly IStateMachine _uiMachine;
            private readonly IStateMachine _logicMachine;

            public RootState(IStateMachine uiMachine, IStateMachine logicMachine)
            {
                _uiMachine = uiMachine;
                _logicMachine = logicMachine;
            }

            public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _uiMachine.Execute<UiState>(token).Forget();
                await _logicMachine.Execute<LogicState>(token);

                return Transition.GoToExit();
            }
        }

        private sealed class UiState : StateBase
        {
            private readonly IStateMachine _nestedMachine;

            public UiState(IStateMachine nestedMachine)
            {
                _nestedMachine = nestedMachine;
            }

            public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                await _nestedMachine.Execute<WaitingState>(token);

                return Transition.GoToExit();
            }
        }

        private sealed class LogicState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.Never<StateTransitionInfo>(token);
        }

        private sealed class WaitingState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.Never<StateTransitionInfo>(token);
        }

        private sealed class LeakingState : StateBase
        {
            private readonly IStateMachine _nestedMachine;

            public LeakingState(IStateMachine nestedMachine)
            {
                _nestedMachine = nestedMachine;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _nestedMachine.Execute<WaitingState>(token).Forget();

                return UniTask.FromResult(Transition.GoTo<LogicState>());
            }
        }

        private sealed class RevisitedState : StateBase
        {
            private readonly IStateMachine _nestedMachine;
            private readonly bool _isFirstVisit;

            public RevisitedState(IStateMachine nestedMachine, bool isFirstVisit)
            {
                _nestedMachine = nestedMachine;
                _isFirstVisit = isFirstVisit;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _nestedMachine.Execute<WaitingState>(token).Forget();

                return _isFirstVisit
                    ? UniTask.FromResult(Transition.GoTo<GoBackState>())
                    : UniTask.Never<StateTransitionInfo>(token);
            }
        }

        private sealed class GoBackState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoBack());
        }

        private sealed class SharingSourceState : StateBase
        {
            private readonly TestResolver _resolver;

            public SharingSourceState(TestResolver resolver)
            {
                _resolver = resolver;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(_resolver.SharedTransition ??= Transition.GoTo<SharingTargetState>());
        }

        private sealed class SharingTargetState : StateBase
        {
            private readonly IStateMachine _nestedMachine;
            private readonly bool _startsNestedMachine;

            public SharingTargetState(IStateMachine nestedMachine, bool startsNestedMachine)
            {
                _nestedMachine = nestedMachine;
                _startsNestedMachine = startsNestedMachine;
            }

            public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                if (_startsNestedMachine)
                {
                    await _nestedMachine.Execute<SharingSourceState>(token);
                }

                return await UniTask.Never<StateTransitionInfo>(token);
            }
        }

        private sealed class GenericState<T> : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.Never<StateTransitionInfo>(token);
        }

        private sealed class GoToInitializingState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoTo<InitializingState>());
        }

        private sealed class InitializingState : StateBase
        {
            public override UniTask Initialize(CancellationToken token) => UniTask.Never(token);

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoToExit());
        }

        private sealed class ExitingState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoTo<WaitingState>());

            public override UniTask Exit(CancellationToken token) => UniTask.Never(token);
        }

        private sealed class GoToEarlyInitializingState : StateBase
        {
            private readonly IStateMachine _nestedMachine;

            public GoToEarlyInitializingState(IStateMachine nestedMachine)
            {
                _nestedMachine = nestedMachine;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _nestedMachine.Execute<WaitingState>(token).Forget();

                return UniTask.FromResult(Transition.GoTo<EarlyInitializingState>());
            }
        }

        [StateBehaviour(InitializeOnStateTransition = true)]
        private sealed class EarlyInitializingState : StateBase
        {
            public override UniTask Initialize(CancellationToken token) => UniTask.Never(token);

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoToExit());
        }

        private sealed class GoToExitState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoToExit());
        }

        [StateBehaviour(ProhibitReturnToState = true)]
        private sealed class GoToFailingState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoTo<FailingState>());
        }

        private sealed class FailingState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                throw new InvalidOperationException("First line\nSecond line");
        }

        private sealed class GoToUnregisteredState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoTo<UnregisteredState>());
        }

        private sealed class UnregisteredState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoToExit());
        }

        private sealed class BrokenExceptionState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                throw new BrokenException();
        }

        private sealed class BrokenException : Exception
        {
            public override string Message => throw new InvalidOperationException();
        }

        private sealed class SignalState : StateBase
        {
            private readonly UniTaskCompletionSource _signal;

            public SignalState(UniTaskCompletionSource signal)
            {
                _signal = signal;
            }

            public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                await _signal.Task;

                return Transition.GoTo<WaitingState>();
            }
        }

        // Runs its state machine while it is being created, and once more with a canceled token.
        private sealed class RestartingState : StateBase
        {
            private readonly IStateMachine _nestedMachine;

            public RestartingState(IStateMachine nestedMachine)
            {
                _nestedMachine = nestedMachine;
                _nestedMachine.Execute<GoToExitState>(CancellationToken.None).Forget();
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _nestedMachine.Execute<GoToExitState>(new CancellationToken(true)).Forget();

                return UniTask.Never<StateTransitionInfo>(token);
            }
        }

        private sealed class CompositeState : DefaultCompositeState
        {
        }

        private sealed class SubState : SubStateBase<CompositeState>
        {
            private readonly IStateMachine _nestedMachine;

            public SubState(IStateMachine nestedMachine)
            {
                _nestedMachine = nestedMachine;
            }

            public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                await _nestedMachine.Execute<WaitingState>(token);

                return Transition.GoToExit();
            }
        }
    }
}
