using System.Collections.Generic;
using Desk.Core.Stats;

namespace Desk.Core.Conflict
{
    public sealed class DayChoiceRecord
    {
        public DayChoiceRecord(string title, string choice, IReadOnlyList<StatDelta> applied)
        {
            Title = title;
            Choice = choice;
            Applied = applied;
        }

        public string Title { get; }
        public string Choice { get; }
        public IReadOnlyList<StatDelta> Applied { get; }
    }

    public class DayJournal
    {
        private readonly List<DayChoiceRecord> _entries = new();

        public IReadOnlyList<DayChoiceRecord> Entries => _entries;

        public void Clear() => _entries.Clear();

        public void Record(string title, string choice, IReadOnlyList<StatDelta> applied) =>
            _entries.Add(new DayChoiceRecord(title, choice, applied));
    }
}
