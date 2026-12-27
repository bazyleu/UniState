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
        private CancellationTokenSource _source;

        [SetUp]
        public void Setup()
        {
            _source = new CancellationTokenSource();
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
        public void Dump_WhenStateWaitsInInitialize_ShowsPhaseAndLastTransition()
        {
            Run<GoToInitializingState>();

            CollectionAssert.AreEqual(new[] { "InitializingState  Initialize  back: GoToInitializingState" },
                DumpHelper.GetStateMachines());
            Assert.AreEqual("GoToInitializingState -> InitializingState", DumpHelper.GetRecentEvents().Last());
        }

        [Test]
        public void Dump_WhenStateWaitsInExit_ShowsPhaseAndLastTransition()
        {
            Run<ExitingState>();

            CollectionAssert.AreEqual(new[] { "ExitingState  Exit" }, DumpHelper.GetStateMachines());
            Assert.AreEqual("ExitingState -> WaitingState", DumpHelper.GetRecentEvents().Last());
        }

        [Test]
        public void Dump_AfterErrorAndExit_ShowsRecentEventsOnly()
        {
            Run<GoToFailingState>();

            CollectionAssert.AreEqual(new[] { "No state machines are running." }, DumpHelper.GetStateMachines());
            CollectionAssert.AreEqual(new[]
            {
                "start -> GoToFailingState",
                "GoToFailingState -> FailingState",
                "StateExecuting in FailingState: InvalidOperationException: First line",
                "FailingState -> exit"
            }, DumpHelper.GetRecentEvents().TakeLast(4));
        }

        [Test]
        public void Dump_AfterCancellation_ShowsItInRecentEvents()
        {
            Run<WaitingState>();
            _source.Cancel();

            CollectionAssert.AreEqual(new[] { "No state machines are running." }, DumpHelper.GetStateMachines());
            Assert.AreEqual("WaitingState -> canceled", DumpHelper.GetRecentEvents().Last());
        }

        [Test]
        public void Dump_AfterManyTransitions_KeepsLimitedNumberOfRecentEvents()
        {
            for (var i = 0; i < 20; i++)
            {
                Run<GoToFailingState>();
            }

            Assert.AreEqual(12, DumpHelper.GetRecentEvents().Length);
        }

        private void Run<TState>() where TState : class, IState<EmptyPayload> =>
            new TestResolver().CreateStateMachine().Execute<TState>(_source.Token).Forget();

        private sealed class SilentStateMachine : StateMachine
        {
            protected override void HandleError(StateMachineErrorData errorData)
            {
            }
        }

        private sealed class TestResolver : ITypeResolver
        {
            private readonly Dictionary<Type, Func<object>> _factories;

            public TestResolver()
            {
                _factories = new Dictionary<Type, Func<object>>
                {
                    [typeof(RootState)] = () => new RootState(CreateStateMachine(), CreateStateMachine()),
                    [typeof(UiState)] = () => new UiState(CreateStateMachine()),
                    [typeof(LogicState)] = () => new LogicState(),
                    [typeof(WaitingState)] = () => new WaitingState(),
                    [typeof(LeakingState)] = () => new LeakingState(CreateStateMachine()),
                    [typeof(InitializingState)] = () => new InitializingState(),
                    [typeof(GoToInitializingState)] = () => new GoToInitializingState(),
                    [typeof(ExitingState)] = () => new ExitingState(),
                    [typeof(FailingState)] = () => new FailingState(),
                    [typeof(GoToFailingState)] = () => new GoToFailingState(),
                    [typeof(CompositeState)] = () => new CompositeState(),
                    [typeof(IEnumerable<ISubState<CompositeState, EmptyPayload>>)] =
                        () => new[] { new SubState(CreateStateMachine()) }
                };
            }

            public object Resolve(Type type) => _factories[type]();

            public IStateMachine CreateStateMachine()
            {
                var stateMachine = new SilentStateMachine();
                stateMachine.SetResolver(this);

                return stateMachine;
            }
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
