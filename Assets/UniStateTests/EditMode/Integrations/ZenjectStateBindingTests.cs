using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UniState;
using UniStateTests.Common;
using Zenject;

namespace UniStateTests.EditMode.Integrations
{
    [TestFixture]
    public class ZenjectStateBindingTests : ZenjectTestsBase
    {
        [Test]
        public void BindState_WhenContainerStarts_DoesNotCreateState()
        {
            var counter = new StateCounter();
            Container.BindInstance(counter);
            Container.BindStateMachine<IStateMachine, StateMachine>();
            Container.BindState<CountedState>();

            StartContainer(Container);

            Assert.AreEqual(0, counter.CreatedStates);

            Container.Resolve<IStateMachine>().Execute<CountedState>(CancellationToken.None).GetAwaiter().GetResult();

            Assert.AreEqual(1, counter.CreatedStates);
        }

        [Test]
        public void BindState_BindsStateAsItsTypeAndItsInterfaces()
        {
            Container.BindInstance(new StateCounter());
            Container.BindState<CountedState>();

            Assert.IsInstanceOf<CountedState>(Container.Resolve<CountedState>());
            Assert.IsInstanceOf<CountedState>(Container.Resolve<ICountedState>());
            Assert.IsInstanceOf<CountedState>(Container.Resolve<IState<EmptyPayload>>());
        }

        [Test]
        public void BindState_WhenContainerIsValidated_ReportsMissingDependency()
        {
            var container = new DiContainer(true)
            {
                Settings = new ZenjectSettings(ValidationErrorResponses.Throw)
            };
            container.BindState<CountedState>();

            Assert.Throws<ZenjectException>(() => StartContainer(container));
        }

        // Every scene and project context has this manager as a root. It asks for all that is bound as IDisposable.
        private static void StartContainer(DiContainer container)
        {
            container.Bind<DisposableManager>().AsSingle().NonLazy();
            container.ResolveRoots();
        }

        private sealed class StateCounter
        {
            public int CreatedStates { get; set; }
        }

        private interface ICountedState : IState<EmptyPayload>
        {
        }

        private sealed class CountedState : StateBase, ICountedState
        {
            public CountedState(StateCounter counter)
            {
                counter.CreatedStates++;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoToExit());
        }
    }
}
