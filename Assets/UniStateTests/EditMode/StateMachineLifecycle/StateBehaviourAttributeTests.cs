using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UniState;

namespace UniStateTests.EditMode.StateMachineLifecycle
{
    [TestFixture]
    public class StateBehaviourAttributeTests
    {
        [Test]
        public void ProhibitReturnToState_OnStateRequestedThroughInterface_IsSkippedByGoBack()
        {
            var resolver = new TestResolver();
            var stateMachine = new ThrowingStateMachine();
            stateMachine.SetResolver(resolver);

            stateMachine.Execute<MenuState>(CancellationToken.None).GetAwaiter().GetResult();

            CollectionAssert.AreEqual(
                new[] { "MenuState", "LoadingState", "ResultState", "MenuState" },
                resolver.Log);
        }

        [Test]
        public void ProhibitReturnToState_OnStateRequestedThroughAbstractClass_IsSkippedByGoBack()
        {
            var resolver = new TestResolver { RequestLoadingStateThroughAbstractClass = true };
            var stateMachine = new ThrowingStateMachine();
            stateMachine.SetResolver(resolver);

            stateMachine.Execute<MenuState>(CancellationToken.None).GetAwaiter().GetResult();

            CollectionAssert.AreEqual(
                new[] { "MenuState", "LoadingState", "ResultState", "MenuState" },
                resolver.Log);
        }

        [Test]
        public void InitializeOnStateTransition_OnStateRequestedThroughInterface_InitializesBeforePreviousStateExits()
        {
            var resolver = new TestResolver();
            var stateMachine = new ThrowingStateMachine();
            stateMachine.SetResolver(resolver);

            stateMachine.Execute<IntroState>(CancellationToken.None).GetAwaiter().GetResult();

            CollectionAssert.AreEqual(
                new[] { "IntroState", "OutroState.Initialize", "IntroState.Exit", "OutroState" },
                resolver.Log);
        }

        private sealed class ThrowingStateMachine : StateMachine
        {
            protected override void HandleError(StateMachineErrorData errorData)
            {
                throw new Exception("State machine error.", errorData.Exception);
            }
        }

        private sealed class TestResolver : ITypeResolver
        {
            public readonly List<string> Log = new();

            public bool RequestLoadingStateThroughAbstractClass { get; set; }
            public int MenuStateExecutions { get; set; }
            public int LoadingStateExecutions { get; set; }

            public object Resolve(Type type)
            {
                if (type == typeof(MenuState))
                {
                    return new MenuState(this);
                }

                if (type == typeof(ILoadingState) || type == typeof(LoadingStateBase))
                {
                    return new LoadingState(this);
                }

                if (type == typeof(ResultState))
                {
                    return new ResultState(this);
                }

                if (type == typeof(IntroState))
                {
                    return new IntroState(this);
                }

                if (type == typeof(IOutroState))
                {
                    return new OutroState(this);
                }

                throw new InvalidOperationException(type.FullName);
            }
        }

        private interface ILoadingState : IState<EmptyPayload>
        {
        }

        private interface IOutroState : IState<EmptyPayload>
        {
        }

        private abstract class LoadingStateBase : StateBase
        {
        }

        private sealed class MenuState : StateBase
        {
            private readonly TestResolver _resolver;

            public MenuState(TestResolver resolver)
            {
                _resolver = resolver;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _resolver.Log.Add(nameof(MenuState));
                _resolver.MenuStateExecutions++;

                if (_resolver.MenuStateExecutions > 1)
                {
                    return UniTask.FromResult(Transition.GoToExit());
                }

                return UniTask.FromResult(_resolver.RequestLoadingStateThroughAbstractClass
                    ? Transition.GoTo<LoadingStateBase>()
                    : Transition.GoTo<ILoadingState>());
            }
        }

        [StateBehaviour(ProhibitReturnToState = true)]
        private sealed class LoadingState : LoadingStateBase, ILoadingState
        {
            private readonly TestResolver _resolver;

            public LoadingState(TestResolver resolver)
            {
                _resolver = resolver;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _resolver.Log.Add(nameof(LoadingState));
                _resolver.LoadingStateExecutions++;

                // Exits on a second visit, so the test fails instead of looping if the state is returned to.
                return UniTask.FromResult(_resolver.LoadingStateExecutions == 1
                    ? Transition.GoTo<ResultState>()
                    : Transition.GoToExit());
            }
        }

        private sealed class ResultState : StateBase
        {
            private readonly TestResolver _resolver;

            public ResultState(TestResolver resolver)
            {
                _resolver = resolver;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _resolver.Log.Add(nameof(ResultState));

                return UniTask.FromResult(Transition.GoBack());
            }
        }

        private sealed class IntroState : StateBase
        {
            private readonly TestResolver _resolver;

            public IntroState(TestResolver resolver)
            {
                _resolver = resolver;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _resolver.Log.Add(nameof(IntroState));

                return UniTask.FromResult(Transition.GoTo<IOutroState>());
            }

            public override UniTask Exit(CancellationToken token)
            {
                _resolver.Log.Add($"{nameof(IntroState)}.{nameof(Exit)}");

                return UniTask.CompletedTask;
            }
        }

        [StateBehaviour(InitializeOnStateTransition = true)]
        private sealed class OutroState : StateBase, IOutroState
        {
            private readonly TestResolver _resolver;

            public OutroState(TestResolver resolver)
            {
                _resolver = resolver;
            }

            public override UniTask Initialize(CancellationToken token)
            {
                _resolver.Log.Add($"{nameof(OutroState)}.{nameof(Initialize)}");

                return UniTask.CompletedTask;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _resolver.Log.Add(nameof(OutroState));

                return UniTask.FromResult(Transition.GoToExit());
            }
        }
    }
}
