using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UniState;
using VContainer;
using Zenject;
using ReflexBuilder = Reflex.Core.ContainerBuilder;
using ReflexLifetime = Reflex.Enums.Lifetime;

namespace UniStateTests.EditMode.Integrations
{
    [TestFixture]
    public class StateLifetimeTests
    {
        public enum DiFramework
        {
            VContainer,
            Zenject,
            Reflex
        }

        [Test]
        public void OnlyStateMachineCreatesAndDisposesState([Values] DiFramework framework, [Values] bool isSingle)
        {
            var log = new StateLog();
            var (stateMachine, disposeContainer) = StartContainer(framework, isSingle, log);

            Assert.AreEqual(0, log.Created, "States created before the flow");

            stateMachine.Execute<LoggedState>(CancellationToken.None).GetAwaiter().GetResult();
            disposeContainer();

            Assert.AreEqual(1, log.Created, "States created");
            Assert.AreEqual(1, log.Disposed, "Dispose calls");
        }

        private static (IStateMachine, Action) StartContainer(DiFramework framework, bool isSingle, StateLog log) =>
            framework switch
            {
                DiFramework.VContainer => StartVContainer(isSingle, log),
                DiFramework.Zenject => StartZenject(isSingle, log),
                DiFramework.Reflex => StartReflex(isSingle, log),
                _ => throw new ArgumentOutOfRangeException(nameof(framework))
            };

        private static (IStateMachine, Action) StartVContainer(bool isSingle, StateLog log)
        {
            var builder = new ContainerBuilder();
            builder.RegisterInstance(log);
            builder.RegisterStateMachine<IStateMachine, StateMachine>();
            builder.RegisterState<LoggedState>(isSingle ? Lifetime.Singleton : Lifetime.Transient);
            var container = builder.Build();

            return (container.Resolve<IStateMachine>(), container.Dispose);
        }

        private static (IStateMachine, Action) StartZenject(bool isSingle, StateLog log)
        {
            var container = new DiContainer();
            container.BindInstance(log);
            container.BindStateMachine<IStateMachine, StateMachine>();

            if (isSingle)
            {
                container.BindStateAsSingle<LoggedState>();
            }
            else
            {
                container.BindState<LoggedState>();
            }

            // Every scene and project context has this manager as a root. It asks for all that is bound as IDisposable.
            container.Bind<DisposableManager>().AsSingle().NonLazy();
            container.ResolveRoots();

            return (container.Resolve<IStateMachine>(), container.Resolve<DisposableManager>().Dispose);
        }

        private static (IStateMachine, Action) StartReflex(bool isSingle, StateLog log)
        {
            var builder = new ReflexBuilder();
            builder.RegisterValue(log);
            builder.RegisterStateMachine(typeof(StateMachine), typeof(IStateMachine));
            builder.RegisterState(typeof(LoggedState), isSingle ? ReflexLifetime.Singleton : ReflexLifetime.Transient);
            var container = builder.Build();

            return (container.Resolve<IStateMachine>(), container.Dispose);
        }

        private sealed class StateLog
        {
            public int Created { get; set; }
            public int Disposed { get; set; }
        }

        private sealed class LoggedState : StateBase
        {
            private readonly StateLog _log;

            public LoggedState(StateLog log)
            {
                _log = log;
                _log.Created++;
            }

            public override UniTask<StateTransitionInfo> Execute(CancellationToken token) =>
                UniTask.FromResult(Transition.GoToExit());

            public override void Dispose()
            {
                _log.Disposed++;
                base.Dispose();
            }
        }
    }
}
