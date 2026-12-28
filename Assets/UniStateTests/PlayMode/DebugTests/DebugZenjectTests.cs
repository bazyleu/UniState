using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UniState;
using UniStateTests.Common;
using UniStateTests.PlayMode.DebugTests.Infrastructure;
using UnityEngine.TestTools;
using Zenject;

namespace UniStateTests.PlayMode.DebugTests
{
    [TestFixture]
    public class DebugZenjectTests : ZenjectTestsBase
    {
        [UnityTest]
        public IEnumerator RunNestedStateMachines_Dump_ShowsThemUnderParentStates() =>
            UniTask.ToCoroutine(async () => { await RunAndVerify<IStateMachineDebug, StateDebugRoot>(); });

        protected override void SetupBindings(DiContainer container)
        {
            base.SetupBindings(container);

            container.BindStateMachine<IStateMachineDebug, StateMachineDebug>();
            container.BindState<StateDebugRoot>();
            container.BindState<StateDebugNested>();
            container.BindState<StateDebugInner>();
        }
    }
}
