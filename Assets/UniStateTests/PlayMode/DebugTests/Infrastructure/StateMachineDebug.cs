using UniState;
using UniStateTests.Common;

namespace UniStateTests.PlayMode.DebugTests.Infrastructure
{
    internal class StateMachineDebug : VerifiableStateMachine, IStateMachineDebug
    {
        protected override string ExpectedLog =>
            "Dump (StateDebugRoot  Execute,   StateDebugNested  Execute,     StateDebugInner  Execute)";

        public StateMachineDebug(ExecutionLogger logger) : base(logger)
        {
        }
    }

    internal interface IStateMachineDebug : IVerifiableStateMachine
    {
    }
}
