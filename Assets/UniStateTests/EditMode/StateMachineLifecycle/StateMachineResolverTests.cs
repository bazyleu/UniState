using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UniState;

namespace UniStateTests.EditMode.StateMachineLifecycle
{
    [TestFixture]
    public class StateMachineResolverTests
    {
        [Test]
        public void SetResolver_DuringExecution_ResolvesNextStateThroughNewResolver()
        {
            var scenario = new Scenario();

            scenario.StateMachine.Execute<SwitchResolverState>(CancellationToken.None).GetAwaiter().GetResult();

            CollectionAssert.AreEqual(
                new[] { "first:SwitchResolverState", "second:LastState" },
                scenario.Resolved);
        }

        [Test]
        public void SetResolver_DuringExecution_ResolvesStateFromHistoryThroughNewResolver()
        {
            var scenario = new Scenario { GoBackAfterSwitch = true };

            scenario.StateMachine.Execute<FirstState>(CancellationToken.None).GetAwaiter().GetResult();

            CollectionAssert.AreEqual(
                new[] { "first:FirstState", "first:SwitchResolverState", "second:FirstState" },
                scenario.Resolved);
        }

        [Test]
        public void SetResolver_BetweenRuns_ResolvesStatesOfNextRunThroughNewResolver()
        {
            var scenario = new Scenario();

            scenario.StateMachine.Execute<LastState>(CancellationToken.None).GetAwaiter().GetResult();
            scenario.StateMachine.SetResolver(scenario.SecondResolver);
            scenario.StateMachine.Execute<LastState>(CancellationToken.None).GetAwaiter().GetResult();

            CollectionAssert.AreEqual(
                new[] { "first:LastState", "second:LastState" },
                scenario.Resolved);
        }

        private sealed class Scenario
        {
            public readonly List<string> Resolved = new();
            public readonly StateMachine StateMachine = new ThrowingStateMachine();
            public readonly ITypeResolver SecondResolver;

            public bool GoBackAfterSwitch { get; set; }
            public int FirstStateExecutions { get; set; }

            public Scenario()
            {
                SecondResolver = new NamedResolver("second", this);
                StateMachine.SetResolver(new NamedResolver("first", this));
            }
        }

        private sealed class ThrowingStateMachine : StateMachine
        {
            protected override void HandleError(StateMachineErrorData errorData)
            {
                throw new Exception("State machine error.", errorData.Exception);
            }
        }

        private sealed class NamedResolver : ITypeResolver
        {
            private readonly string _name;
            private readonly Scenario _scenario;

            public NamedResolver(string name, Scenario scenario)
            {
                _name = name;
                _scenario = scenario;
            }

            public object Resolve(Type type)
            {
                _scenario.Resolved.Add($"{_name}:{type.Name}");

                if (type == typeof(FirstState))
                {
                    return new FirstState(_scenario);
                }

                if (type == typeof(SwitchResolverState))
                {
                    return new SwitchResolverState(_scenario);
                }

                if (type == typeof(LastState))
                {
                    return new LastState();
                }

                throw new InvalidOperationException(type.FullName);
            }
        }

        private sealed class FirstState : StateBase
        {
            private readonly Scenario _scenario;

            public FirstState(Scenario scenario)
            {
                _scenario = scenario;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _scenario.FirstStateExecutions++;

                return UniTask.FromResult(_scenario.FirstStateExecutions == 1
                    ? Transition.GoTo<SwitchResolverState>()
                    : Transition.GoToExit());
            }
        }

        private sealed class SwitchResolverState : StateBase
        {
            private readonly Scenario _scenario;

            public SwitchResolverState(Scenario scenario)
            {
                _scenario = scenario;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
            {
                _scenario.StateMachine.SetResolver(_scenario.SecondResolver);

                return UniTask.FromResult(_scenario.GoBackAfterSwitch
                    ? Transition.GoBack()
                    : Transition.GoTo<LastState>());
            }
        }

        private sealed class LastState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoToExit());
        }
    }
}
