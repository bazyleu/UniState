using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Reflex.Core;
using UniState;
using UniStateTests.Common;
using UniStateTests.PlayMode.DebugTests.Infrastructure;
using UnityEngine.TestTools;

namespace UniStateTests.PlayMode.DebugTests
{
    [TestFixture]
    public class DebugReflexTests : ReflexTestsBase
    {
        [UnityTest]
        public IEnumerator RunNestedStateMachines_Dump_ShowsThemUnderParentStates() =>
            UniTask.ToCoroutine(async () => { await RunAndVerify<IStateMachineDebug, StateDebugRoot>(); });

        protected override void SetupBindings(ContainerBuilder builder)
        {
            base.SetupBindings(builder);

            builder.RegisterStateMachine(typeof(StateMachineDebug), typeof(IStateMachineDebug));
            builder.RegisterState(typeof(StateDebugRoot));
            builder.RegisterState(typeof(StateDebugNested));
            builder.RegisterState(typeof(StateDebugInner));
        }
    }
}
