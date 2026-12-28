using System.Threading;
using Cysharp.Threading.Tasks;
using UniState;

namespace UniStateTests.PlayMode.DebugTests.Infrastructure
{
    internal class StateDebugRoot : StateBase
    {
        private readonly IStateMachineDebug _nestedStateMachine;

        public StateDebugRoot(IStateMachineDebug nestedStateMachine)
        {
            _nestedStateMachine = nestedStateMachine;
        }

        public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
        {
            await UniTask.Yield(token);
            await _nestedStateMachine.Execute<StateDebugNested>(token);

            return Transition.GoToExit();
        }
    }
}
