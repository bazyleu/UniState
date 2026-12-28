using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UniState;

namespace UniStateTests.Common
{
    public static class DumpHelper
    {
        private const string RecentEventsHeader = "recent:";

        public static string[] GetStateMachines() =>
            GetLines()
                .TakeWhile(line => line != RecentEventsHeader)
                .Select(line => Regex.Replace(line, @" +\d+\.\ds", string.Empty))
                .Select(line => Regex.Replace(line, @"(?<=\S) {2,}", "  "))
                .ToArray();

        public static string[] GetRecentEvents() =>
            GetLines()
                .SkipWhile(line => line != RecentEventsHeader)
                .Skip(1)
                .Select(line => Regex.Replace(line, @"^ +\d+\.\ds ago  ", string.Empty))
                .ToArray();

        // Forgets the state machines and the events of other tests.
        public static void Reset() => StateMachineTracker.Reset();

        private static IEnumerable<string> GetLines() => UniStateDebug.Dump().Split('\n');
    }
}
