using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UniState;
using UniStateTests.Common;
using UniStateTests.PlayMode.DebugTests.Infrastructure;
using UnityEngine.TestTools;
using VContainer;

namespace UniStateTests.PlayMode.DebugTests
{
    [TestFixture]
    public class DebugVContainerTests : VContainerTestsBase
    {
        [UnityTest]
        public IEnumerator RunNestedStateMachines_Dump_ShowsThemUnderParentStates() =>
            UniTask.ToCoroutine(async () => { await RunAndVerify<IStateMachineDebug, StateDebugRoot>(); });

        protected override void SetupBindings(IContainerBuilder builder)
        {
            base.SetupBindings(builder);

            builder.RegisterStateMachine<IStateMachineDebug, StateMachineDebug>();
            builder.RegisterState<StateDebugRoot>();
            builder.RegisterState<StateDebugNested>();
            builder.RegisterState<StateDebugInner>();
        }
    }
}
