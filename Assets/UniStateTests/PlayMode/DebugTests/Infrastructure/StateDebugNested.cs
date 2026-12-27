using System.Threading;
using Cysharp.Threading.Tasks;
using UniState;

namespace UniStateTests.PlayMode.DebugTests.Infrastructure
{
    internal class StateDebugNested : StateBase
    {
        private readonly IStateMachineDebug _innerStateMachine;

        public StateDebugNested(IStateMachineDebug innerStateMachine)
        {
            _innerStateMachine = innerStateMachine;
        }

        public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
        {
            await UniTask.Yield(token);
            await _innerStateMachine.Execute<StateDebugInner>(token);

            return Transition.GoToExit();
        }
    }
}
