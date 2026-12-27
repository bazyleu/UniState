using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;

namespace UniState
{
    internal sealed class StateMachineTracker
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public const bool IsEnabled = true;
#else
        public const bool IsEnabled = false;
#endif

        private const int RecentEventsCount = 12;

        private static readonly object SyncRoot = new();
        private static readonly List<StateMachineTracker> Running = new();
        private static readonly LimitedStack<RecentEvent> RecentEvents = new(RecentEventsCount);

        [ThreadStatic]
        private static StateTransitionInfo _stateInCreation;

        // Weak, because a singleton state machine outlives the state it was created for.
        private readonly WeakReference _parentState = new(_stateInCreation);

        private StateTransitionInfo _outerStateInCreation;
        private StateTransitionInfo _state;
        private Type _backStateType;
        private string _phase;
        private long _phaseStart;

        public static StateMachineTracker Create() => IsEnabled ? new StateMachineTracker() : null;

        public static string Dump()
        {
            lock (SyncRoot)
            {
                var lines = new List<string>();
                var now = Stopwatch.GetTimestamp();

                AddStateMachines(lines, now);
                AddRecentEvents(lines, now);

                return string.Join("\n", lines);
            }
        }

        public void HandleStarted(StateTransitionInfo initialState)
        {
            lock (SyncRoot)
            {
                Running.Add(this);
                EnterPhase(initialState, nameof(IExecutableState.Initialize));
                RecordTransition(null, initialState);
            }
        }

        public void HandleFinished()
        {
            lock (SyncRoot)
            {
                Running.Remove(this);
                _state = null;
            }
        }

        public void BeginStateCreation(StateTransitionInfo state)
        {
            _outerStateInCreation = _stateInCreation;
            _stateInCreation = state;
        }

        public void EndStateCreation()
        {
            _stateInCreation = _outerStateInCreation;
            _outerStateInCreation = null;
        }

        public void EnterPhase(StateTransitionInfo state, string phase, StateTransitionInfo backState = null)
        {
            lock (SyncRoot)
            {
                _state = state;
                _backStateType = GetStateType(backState);
                _phase = phase;
                _phaseStart = Stopwatch.GetTimestamp();
            }
        }

        public void RecordTransition(StateTransitionInfo previousState, StateTransitionInfo nextState) =>
            Record(new RecentEvent(GetStateType(previousState), GetStateType(nextState)));

        public void RecordCancellation() =>
            Record(new RecentEvent(description: $"{GetStateType(_state)?.Name} -> canceled"));

        public void RecordError(StateMachineErrorData errorData)
        {
            var stateType = errorData.State?.GetType() ?? GetStateType(_state);
            var exception = errorData.Exception;
            var description =
                $"{errorData.ErrorType} in {stateType?.Name}: {exception.GetType().Name}: {exception.Message}";

            Record(new RecentEvent(description: description.Split('\n')[0].TrimEnd()));
        }

        private static void Record(RecentEvent recentEvent)
        {
            lock (SyncRoot)
            {
                RecentEvents.Push(recentEvent);
            }
        }

        private static void AddStateMachines(List<string> lines, long now)
        {
            var rows = new List<(string Name, StateMachineTracker StateMachine)>();

            foreach (var stateMachine in Running.Where(machine => !Running.Exists(machine.IsNestedIn)))
            {
                AddRows(rows, stateMachine, 0);
            }

            if (rows.Count == 0)
            {
                lines.Add("No state machines are running.");
                return;
            }

            var nameWidth = rows.Max(row => row.Name.Length);

            foreach (var (name, stateMachine) in rows)
            {
                var time = FormatSeconds(now - stateMachine._phaseStart);
                var back = stateMachine._backStateType == null ? "" : $"  back: {stateMachine._backStateType.Name}";

                lines.Add($"{name.PadRight(nameWidth)}  {stateMachine._phase,-10} {time,7}{back}");
            }
        }

        private static void AddRows(List<(string Name, StateMachineTracker StateMachine)> rows,
            StateMachineTracker stateMachine, int depth)
        {
            rows.Add((new string(' ', depth * 2) + GetStateType(stateMachine._state)?.Name, stateMachine));

            foreach (var nestedStateMachine in Running.Where(machine => machine.IsNestedIn(stateMachine)))
            {
                AddRows(rows, nestedStateMachine, depth + 1);
            }
        }

        private static void AddRecentEvents(List<string> lines, long now)
        {
            if (RecentEvents.Count() == 0)
            {
                return;
            }

            lines.Add("recent:");

            foreach (var recentEvent in RecentEvents.ToArray())
            {
                lines.Add($"{FormatSeconds(now - recentEvent.Time),8} ago  {recentEvent}");
            }
        }

        private static string FormatSeconds(long ticks) =>
            (ticks / (double)Stopwatch.Frequency).ToString("0.0", CultureInfo.InvariantCulture) + "s";

        private static Type GetStateType(StateTransitionInfo state) => state?.Creator?.StateType;

        private bool IsNestedIn(StateMachineTracker stateMachine) => _parentState.Target == stateMachine._state;

#if UNITY_EDITOR
        // Statics survive when Play Mode starts without a domain reload.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            lock (SyncRoot)
            {
                Running.Clear();
                RecentEvents.Clear();
            }
        }
#endif

        private readonly struct RecentEvent
        {
            private readonly Type _previousStateType;
            private readonly Type _nextStateType;
            private readonly string _description;

            public long Time { get; }

            public RecentEvent(Type previousStateType = null, Type nextStateType = null, string description = null)
            {
                _previousStateType = previousStateType;
                _nextStateType = nextStateType;
                _description = description;
                Time = Stopwatch.GetTimestamp();
            }

            public override string ToString() =>
                _description ?? $"{_previousStateType?.Name ?? "start"} -> {_nextStateType?.Name ?? "exit"}";
        }
    }
}
