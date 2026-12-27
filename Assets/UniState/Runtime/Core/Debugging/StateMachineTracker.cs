using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UniStateTests.Common")]

namespace UniState
{
    internal sealed class StateMachineTracker
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public const bool IsEnabled = true;
#else
        public const bool IsEnabled = false;
#endif

        // Every method that a state machine calls is conditional on these symbols. Without them the compiler
        // removes the calls together with their arguments, so a release build runs no tracking code.
        private const string Editor = "UNITY_EDITOR";
        private const string DevelopmentBuild = "DEVELOPMENT_BUILD";

        private const int RecentEventsCount = 12;

        private static readonly object SyncRoot = new();
        private static readonly LinkedList<StateMachineTracker> Running = new();
        private static readonly RecentEvent[] RecentEvents = new RecentEvent[RecentEventsCount];

        private static long _recentEventsTotal;
        private static long _lastStateId;

        // The state that is being created on this thread. A state machine created at this time belongs to it.
        [ThreadStatic]
        private static long _stateInCreation;

        private readonly LinkedListNode<StateMachineTracker> _node;
        private readonly long _parentStateId;

        // A state is kept as an id and a type. A reference to the state or to its transition would keep
        // the payload and the resolver alive for as long as the run is listed.
        private long _stateId;
        private long _nextStateId;
        private Type _stateType;
        private Type _nextStateType;
        private Type _backStateType;
        private long _outerStateInCreation;
        private string _phase;
        private long _phaseStart;
        private bool _isEnding;

        private StateMachineTracker()
        {
            _node = new LinkedListNode<StateMachineTracker>(this);
            _parentStateId = _stateInCreation;
        }

        public static StateMachineTracker Create() => IsEnabled ? new StateMachineTracker() : null;

        public static string Dump()
        {
            var lines = new List<string>();

            lock (SyncRoot)
            {
                var now = Stopwatch.GetTimestamp();

                AddStateMachines(lines, now);
                AddRecentEvents(lines, now);
            }

            return string.Join("\n", lines);
        }

        public static void Reset()
        {
            lock (SyncRoot)
            {
                Running.Clear();
                Array.Clear(RecentEvents, 0, RecentEventsCount);
                _recentEventsTotal = 0;
            }
        }

        [Conditional(Editor), Conditional(DevelopmentBuild)]
        public void BeginStateCreation(StateTransitionInfo state)
        {
            var stateType = GetStateType(state);

            lock (SyncRoot)
            {
                var stateId = ++_lastStateId;

                Record(new RecentEvent(_stateType, stateType));

                if (_stateId == 0)
                {
                    _stateId = stateId;
                    _stateType = stateType;
                    SetPhase(nameof(IExecutableState.Initialize));
                }
                else
                {
                    _nextStateId = stateId;
                    _nextStateType = stateType;
                }

                if (_node.List == null)
                {
                    Running.AddLast(_node);
                }

                _outerStateInCreation = _stateInCreation;
                _stateInCreation = stateId;
            }
        }

        [Conditional(Editor), Conditional(DevelopmentBuild)]
        public void EndStateCreation() => _stateInCreation = _outerStateInCreation;

        [Conditional(Editor), Conditional(DevelopmentBuild)]
        public void EnterPhase(string phase)
        {
            lock (SyncRoot)
            {
                SetPhase(phase);
            }
        }

        [Conditional(Editor), Conditional(DevelopmentBuild)]
        public void EnterExecute(StateTransitionInfo backState)
        {
            var backStateType = GetStateType(backState);

            lock (SyncRoot)
            {
                if (_nextStateId != 0)
                {
                    _stateId = _nextStateId;
                    _stateType = _nextStateType;
                    _nextStateId = 0;
                    _nextStateType = null;
                }

                SetPhase(nameof(IExecutableState.Execute));
                _backStateType = backStateType;
            }
        }

        [Conditional(Editor), Conditional(DevelopmentBuild)]
        public void RecordExit() => RecordEnd("exit");

        [Conditional(Editor), Conditional(DevelopmentBuild)]
        public void RecordCancellation() => RecordEnd("canceled");

        [Conditional(Editor), Conditional(DevelopmentBuild)]
        public void RecordError(StateMachineErrorData errorData)
        {
            var exception = Describe(errorData.Exception);

            lock (SyncRoot)
            {
                var state = errorData.State == null
                    ? GetName(_stateType, _nextStateType)
                    : GetName(errorData.State.GetType());

                Record(new RecentEvent($"{errorData.ErrorType} in {state}: {exception}"));
            }
        }

        [Conditional(Editor), Conditional(DevelopmentBuild)]
        public void HandleFinished()
        {
            lock (SyncRoot)
            {
                // The creation of a state is not ended if it throws an exception. Such an exception ends the run.
                if (_stateInCreation == (_nextStateId == 0 ? _stateId : _nextStateId))
                {
                    _stateInCreation = _outerStateInCreation;
                }

                // A run that neither exited nor was canceled was stopped by an exception.
                if (!_isEnding)
                {
                    Record(new RecentEvent(_stateType, _nextStateType, "failed"));
                }

                // The node is not in the list if the list was reset during the run.
                if (_node.List != null)
                {
                    Running.Remove(_node);
                }

                _stateId = 0;
                _nextStateId = 0;
                _stateType = null;
                _nextStateType = null;
                _isEnding = false;
            }
        }

        private void RecordEnd(string end)
        {
            lock (SyncRoot)
            {
                Record(new RecentEvent(_stateType, _nextStateType, end));
                _isEnding = true;
            }
        }

        private void SetPhase(string phase)
        {
            _phase = phase;
            _phaseStart = Stopwatch.GetTimestamp();
            _backStateType = null;
        }

        private static void Record(RecentEvent recentEvent) =>
            RecentEvents[_recentEventsTotal++ % RecentEventsCount] = recentEvent;

        private static void AddStateMachines(List<string> lines, long now)
        {
            if (Running.Count == 0)
            {
                lines.Add("No state machines are running.");
                return;
            }

            var owners = new Dictionary<long, StateMachineTracker>();

            foreach (var stateMachine in Running)
            {
                owners[stateMachine._stateId] = stateMachine;

                if (stateMachine._nextStateId != 0)
                {
                    owners[stateMachine._nextStateId] = stateMachine;
                }
            }

            // A state machine whose state is not listed, or that was created outside of any state, is a root.
            var nested = Running.ToLookup(stateMachine =>
                owners.TryGetValue(stateMachine._parentStateId, out var owner) ? owner : null);
            var rows = new List<(string Name, StateMachineTracker StateMachine)>();

            foreach (var stateMachine in nested[null])
            {
                AddRows(rows, nested, stateMachine, 0);
            }

            var nameWidth = rows.Max(row => row.Name.Length);

            foreach (var (name, stateMachine) in rows)
            {
                var time = FormatSeconds(now - stateMachine._phaseStart);
                var back = stateMachine._backStateType == null ? "" : $"  back: {GetName(stateMachine._backStateType)}";

                lines.Add($"{name.PadRight(nameWidth)}  {stateMachine._phase,-10} {time,7}{back}");
            }
        }

        private static void AddRows(List<(string Name, StateMachineTracker StateMachine)> rows,
            ILookup<StateMachineTracker, StateMachineTracker> nested, StateMachineTracker stateMachine, int depth)
        {
            var name = GetName(stateMachine._stateType, stateMachine._nextStateType);

            rows.Add((new string(' ', depth * 2) + name, stateMachine));

            foreach (var nestedStateMachine in nested[stateMachine])
            {
                AddRows(rows, nested, nestedStateMachine, depth + 1);
            }
        }

        private static void AddRecentEvents(List<string> lines, long now)
        {
            if (_recentEventsTotal == 0)
            {
                return;
            }

            lines.Add("recent:");

            for (var i = Math.Max(0, _recentEventsTotal - RecentEventsCount); i < _recentEventsTotal; i++)
            {
                var recentEvent = RecentEvents[i % RecentEventsCount];

                lines.Add($"{FormatSeconds(now - recentEvent.Time),8} ago  {recentEvent}");
            }
        }

        private static string FormatSeconds(long ticks) =>
            (ticks / (double)Stopwatch.Frequency).ToString("0.0", CultureInfo.InvariantCulture) + "s";

        // IStateCreator and Exception can be user code. If it threw here, the state machine would behave
        // differently where it is tracked and where it is not.
        private static Type GetStateType(StateTransitionInfo state)
        {
            if (state == null)
            {
                return null;
            }

            try
            {
                return state.Creator?.StateType ?? typeof(IExecutableState);
            }
            catch (Exception)
            {
                return typeof(IExecutableState);
            }
        }

        private static string Describe(Exception exception)
        {
            var name = GetName(exception.GetType());

            try
            {
                var message = exception.Message?.Split('\n')[0].Trim();

                return string.IsNullOrEmpty(message) ? name : $"{name}: {message}";
            }
            catch (Exception)
            {
                return name;
            }
        }

        private static string GetName(Type stateType, Type nextStateType) =>
            nextStateType == null ? GetName(stateType) : $"{GetName(stateType)} -> {GetName(nextStateType)}";

        private static string GetName(Type type)
        {
            if (!type.IsGenericType)
            {
                return type.Name;
            }

            var name = type.Name.Split('`')[0];
            var arguments = type.GetGenericArguments().Select(GetName);

            return $"{name}<{string.Join(", ", arguments)}>";
        }

#if UNITY_EDITOR
        // UniTask drops its pending continuations when Play Mode starts and when it ends, so the state machines
        // that wait for them never finish. Statics also survive a start of Play Mode without a domain reload.
        [UnityEditor.InitializeOnLoadMethod]
        private static void ResetOnPlayModeChange() =>
            UnityEditor.EditorApplication.playModeStateChanged += change =>
            {
                if (change == UnityEditor.PlayModeStateChange.ExitingEditMode ||
                    change == UnityEditor.PlayModeStateChange.EnteredEditMode)
                {
                    Reset();
                }
            };
#endif

        private readonly struct RecentEvent
        {
            private readonly Type _stateType;
            private readonly Type _nextStateType;
            private readonly string _text;

            public long Time { get; }

            // A transition to the next state, or the start of a run when there is no state yet.
            public RecentEvent(Type stateType, Type nextStateType) : this(stateType, nextStateType, null)
            {
            }

            // The end of a run. It has a next state when the run ended in the middle of a transition.
            public RecentEvent(Type stateType, Type nextStateType, string end)
            {
                _stateType = stateType;
                _nextStateType = nextStateType;
                _text = end;
                Time = Stopwatch.GetTimestamp();
            }

            public RecentEvent(string description) : this(null, null, description)
            {
            }

            public override string ToString()
            {
                if (_stateType == null && _nextStateType == null)
                {
                    return _text;
                }

                if (_text != null)
                {
                    return $"{GetName(_stateType, _nextStateType)} -> {_text}";
                }

                return $"{(_stateType == null ? "start" : GetName(_stateType))} -> {GetName(_nextStateType)}";
            }
        }
    }
}
