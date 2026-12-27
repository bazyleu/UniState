using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UniState;
using UniStateTests.Common;

namespace UniStateTests.PlayMode.DebugTests.Infrastructure
{
    internal class StateDebugInner : StateBase
    {
        private readonly ExecutionLogger _logger;

        public StateDebugInner(ExecutionLogger logger)
        {
            _logger = logger;
        }

        public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
        {
            await UniTask.Yield(token);

            foreach (var line in DumpHelper.GetStateMachines().Where(line => line.Contains("StateDebug")))
            {
                _logger.LogStep("Dump", line);
            }

            return Transition.GoToExit();
        }
    }
}
