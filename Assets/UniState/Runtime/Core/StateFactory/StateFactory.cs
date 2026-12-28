using System;
using System.Collections.Generic;

namespace UniState
{
    public class StateFactory<TState, TPayload> : IStateCreator where TState : class, IState<TPayload>
    {
        private readonly ITypeResolver _resolver;
        private readonly StateTransitionFactory _transitionFactory;

        private TPayload _payload;
        private IStateTransitionFacade _transitionFacade;

        public Type StateType => typeof(TState);

        public StateFactory(ITypeResolver resolver)
        {
            _resolver = resolver;
        }

        // The resolver of a state machine can be replaced before the state is created, for example while
        // the transition waits in the history, so Create() takes it from the transition factory.
        internal StateFactory(StateTransitionFactory transitionFactory)
        {
            _transitionFactory = transitionFactory;
        }

        public void Setup(TPayload payload, IStateTransitionFacade transitionFacade)
        {
            _payload = payload;
            _transitionFacade = transitionFacade;
        }

        public IExecutableState Create()
        {
            var resolver = _transitionFactory == null ? _resolver : _transitionFactory.Resolver;
            var state = resolver.Resolve<TState>();

            if (state is ICompositeState<TPayload> compositeState)
            {
                var subStatesLinked = resolver.Resolve<IEnumerable<ISubState<TState, TPayload>>>();
                compositeState.SetSubStates(subStatesLinked);
            }

            state.SetPayload(_payload);
            state.SetTransitionFacade(_transitionFacade);

            return state;
        }
    }

    public sealed class EmptyPayload
    {
        public static readonly EmptyPayload Instance = new();
    }
}