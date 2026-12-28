using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UniState;

namespace UniStateTests.EditMode.StateMachineLifecycle
{
    [TestFixture]
    public class StateMachineHistoryTests
    {
        private const int Runs = 16;

        [Test]
        public void Execute_WhenRunEnds_ReleasesPayloadsKeptInHistory()
        {
            var stateMachines = new List<StateMachine>();
            var payloads = new List<WeakReference>();

            for (var i = 0; i < Runs; i++)
            {
                RunWithPayload(stateMachines, payloads);
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var alive = 0;

            foreach (var payload in payloads)
            {
                if (payload.IsAlive)
                {
                    alive++;
                }
            }

            // The state machines are still referenced, so only their history could keep the payloads. Unity scans
            // the stack conservatively and a payload may survive by accident, but not most of them.
            Assert.Less(alive, Runs / 2);
            Assert.AreEqual(Runs, stateMachines.Count);
        }

        // The payload must not stay in a local variable of the test method.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RunWithPayload(List<StateMachine> stateMachines, List<WeakReference> payloads)
        {
            var payload = new object();
            var stateMachine = new StateMachine();

            stateMachine.SetResolver(new TestResolver());
            stateMachine.Execute<PayloadState, object>(payload, CancellationToken.None).GetAwaiter().GetResult();

            stateMachines.Add(stateMachine);
            payloads.Add(new WeakReference(payload));
        }

        private sealed class TestResolver : ITypeResolver
        {
            public object Resolve(Type type)
            {
                if (type == typeof(PayloadState))
                {
                    return new PayloadState();
                }

                if (type == typeof(LastState))
                {
                    return new LastState();
                }

                throw new InvalidOperationException(type.FullName);
            }
        }

        // The transition to the next state puts this state, together with its payload, into the history.
        private sealed class PayloadState : StateBase<object>
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoTo<LastState>());
        }

        private sealed class LastState : StateBase
        {
            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoToExit());
        }
    }
}
