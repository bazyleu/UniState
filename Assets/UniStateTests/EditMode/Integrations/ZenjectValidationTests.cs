using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UniState;
using Zenject;

namespace UniStateTests.EditMode.Integrations
{
    [TestFixture]
    public class ZenjectValidationTests
    {
        private DiContainer _container;

        [SetUp]
        public void Setup()
        {
            _container = new DiContainer(true)
            {
                Settings = new ZenjectSettings(ValidationErrorResponses.Throw)
            };
        }

        [Test]
        public void Validate_WhenDependencyOfStateIsMissing_Throws([Values] bool isSingle)
        {
            BindState(isSingle);

            Assert.Throws<ZenjectException>(() => _container.ResolveRoots());
        }

        [Test]
        public void Validate_WhenStateGetsItsDependencyAsArgument_Passes([Values] bool isSingle)
        {
            BindState(isSingle).WithArguments(new Dependency());

            Assert.DoesNotThrow(() => _container.ResolveRoots());
        }

        private ConcreteIdArgConditionCopyNonLazyBinder BindState(bool isSingle) =>
            isSingle
                ? _container.BindStateAsSingle<StateWithDependency>()
                : _container.BindState<StateWithDependency>();

        private sealed class Dependency
        {
        }

        private sealed class StateWithDependency : StateBase
        {
            public StateWithDependency(Dependency dependency)
            {
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoToExit());
        }
    }
}
