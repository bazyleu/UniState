using System;

namespace UniState
{
    public class StateWithMetadata : IDisposable
    {
        public StateTransitionInfo TransitionInfo { get; private set; }
        public IExecutableState State { get; private set; }
        public StateBehaviourData BehaviourData { get; private set; }

        private bool _disposed;

        public bool IsEmpty => State == null;

        public void BuildState(StateTransitionInfo transitionInfo, StateBehaviourData behaviourData)
        {
            TransitionInfo = transitionInfo;
            State = transitionInfo.Creator.Create();

            // The transition asked for an interface or an abstract class, or it has no behaviour at all.
            // StateBehaviourAttribute is then on the class of the state, which is known only now.
            if (State != null && (behaviourData == null || behaviourData.IsDefinedByImplementation))
            {
                behaviourData = StateTransitionFactory.GetBehaviourData(State.GetType());
            }

            BehaviourData = behaviourData;

            _disposed = false;
        }

        public void CopyData(StateWithMetadata data)
        {
            if (data != null)
            {
                TransitionInfo = data.TransitionInfo;
                State = data.State;
                BehaviourData = data.BehaviourData;
            }
            else
            {
                Clear();
            }

            _disposed = false;
        }

        public void Clear()
        {
            TransitionInfo = null;
            State = null;
            BehaviourData = null;
            _disposed = false;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                State?.Dispose();
            }
        }
    }
}