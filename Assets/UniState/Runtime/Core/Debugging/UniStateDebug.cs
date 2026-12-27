namespace UniState
{
    public static class UniStateDebug
    {
        public static string Dump() => StateMachineTracker.IsEnabled
            ? StateMachineTracker.Dump()
            : "State machines are tracked only in the Unity Editor and in development builds.";
    }
}
