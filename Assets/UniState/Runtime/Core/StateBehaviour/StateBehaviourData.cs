namespace UniState
{
    public class StateBehaviourData
    {
        public bool InitializeOnStateTransition { get; set; }
        public bool ProhibitReturnToState { get; set; }

        // True for an interface and an abstract class. StateBehaviourAttribute cannot describe the state then:
        // it is on the class that implements the type, and that class is known only when the state is created.
        internal bool IsDefinedByImplementation { get; set; }
    }
}