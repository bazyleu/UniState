using System;
using System.Collections.Concurrent;

namespace UniState
{
    public class StateTransitionFactory : IStateTransitionFactory
    {
        private static readonly ConcurrentDictionary<Type, StateBehaviourData> BehaviourDataCache = new();

        private readonly IStateTransitionFacade _transitionFacade;

        // A state machine replaces the resolver in SetResolver(). A state is resolved through the resolver that
        // is set at the moment the state is created, so this is a field that a state factory reads directly.
        internal ITypeResolver Resolver;

        public StateTransitionFactory(ITypeResolver resolver)
        {
            Resolver = resolver;
            _transitionFacade = new StateTransitionFacade(this);
        }

        public StateTransitionInfo CreateStateTransition<TState, TPayload>(TPayload payload)
            where TState : class, IState<TPayload>
        {
            var factory = new StateFactory<TState, TPayload>(this);

            factory.Setup(payload, _transitionFacade);

            return new StateTransitionInfo()
            {
                Creator = factory,
                Transition = TransitionType.State,
                StateBehaviourData = GetBehaviourData(typeof(TState))
            };
        }

        public StateTransitionInfo CreateStateTransition<TState>()
            where TState : class, IState<EmptyPayload>
        {
            var factory = new StateFactory<TState, EmptyPayload>(this);

            factory.Setup(EmptyPayload.Instance, _transitionFacade);

            return new StateTransitionInfo()
            {
                Creator = factory,
                Transition = TransitionType.State,
                StateBehaviourData = GetBehaviourData(typeof(TState))
            };
        }

        public StateTransitionInfo CreateBackTransition() => new() { Transition = TransitionType.Back };

        public StateTransitionInfo CreateBackToTransition<TState>()
            where TState : class, IExecutableState
            => new()
            {
                Transition = TransitionType.Back,
                GoBackToType = typeof(TState),
            };

        public StateTransitionInfo CreateExitTransition() => new() { Transition = TransitionType.Exit };

        internal static StateBehaviourData GetBehaviourData(Type stateType)
        {
            if (BehaviourDataCache.TryGetValue(stateType, out var cachedData))
            {
                return cachedData;
            }

            var data = new StateBehaviourData
            {
                IsDefinedByImplementation = stateType.IsInterface || stateType.IsAbstract
            };

            var attribute =
                (StateBehaviourAttribute)Attribute.GetCustomAttribute(stateType, typeof(StateBehaviourAttribute));

            if (attribute != null)
            {
                data.ProhibitReturnToState = attribute.ProhibitReturnToState;
                data.InitializeOnStateTransition = attribute.InitializeOnStateTransition;
            }

            BehaviourDataCache[stateType] = data;

            return data;
        }
    }
}