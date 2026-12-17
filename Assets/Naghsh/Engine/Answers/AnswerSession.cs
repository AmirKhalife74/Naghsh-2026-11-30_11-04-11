using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Naghsh.Engine
{
    public enum AnswerVerdict { Incomplete, Incorrect, Correct }

    // Presentation-free answer entry for one level. Slot count comes from the authored answer,
    // so the engine never assumes a particular alphabet, language or symbol set.
    public sealed class AnswerSession
    {
        public string LevelId { get; }
        private readonly AnswerDefinition answer;
        private readonly HashSet<string> available;
        private readonly List<string> selected = new List<string>();
        private readonly ReadOnlyCollection<string> selection;
        public AnswerSession(LevelDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            LevelId = definition.Id; answer = definition.Answer;
            available = new HashSet<string>(StringComparer.Ordinal);
            foreach (var symbol in definition.Symbols)
                if (symbol?.Id != null) available.Add(symbol.Id);
            selection = selected.AsReadOnly();
        }
        public ReadOnlyCollection<string> Selected => selection;
        public int SlotCount => answer?.SymbolIds.Count ?? 0;
        public bool Ordered => answer?.Ordered ?? true;
        public bool IsFull => selected.Count >= SlotCount;
        public bool IsEmpty => selected.Count == 0;
        public int RemainingSlots => Math.Max(0, SlotCount - selected.Count);
        public int Submissions { get; private set; }
        public int IncorrectSubmissions { get; private set; }
        public bool Solved { get; private set; }
        public bool IsAvailable(string symbolId) => symbolId != null && available.Contains(symbolId);
        public bool Place(string symbolId)
        {
            if (symbolId == null || Solved || IsFull || !IsAvailable(symbolId)) return false;
            selected.Add(symbolId); return true;
        }
        public bool RemoveAt(int index)
        {
            if (Solved || index < 0 || index >= selected.Count) return false;
            selected.RemoveAt(index); return true;
        }
        public bool RemoveLast()
        { if (Solved || selected.Count == 0) return false; selected.RemoveAt(selected.Count - 1); return true; }
        public bool Clear()
        { if (Solved || selected.Count == 0) return false; selected.Clear(); return true; }
        // A verdict never mutates selection; the player keeps the discovered clue and may retry.
        public AnswerVerdict Evaluate()
        {
            if (SlotCount <= 0 || selected.Count < SlotCount) return AnswerVerdict.Incomplete;
            return Matches() ? AnswerVerdict.Correct : AnswerVerdict.Incorrect;
        }
        private bool Matches()
        {
            var expected = answer.SymbolIds;
            if (expected.Count != selected.Count) return false;
            if (Ordered)
            {
                for (var i = 0; i < expected.Count; i++)
                    if (!string.Equals(expected[i], selected[i], StringComparison.Ordinal)) return false;
                return true;
            }
            var remaining = new List<string>(selected);
            foreach (var id in expected) if (!remaining.Remove(id)) return false;
            return remaining.Count == 0;
        }
        // Idempotent: a solved answer never reports a second completion to its caller.
        public AnswerVerdict Submit()
        {
            if (Solved) return AnswerVerdict.Correct;
            var verdict = Evaluate();
            if (verdict == AnswerVerdict.Incomplete) return verdict;
            Submissions++;
            if (verdict == AnswerVerdict.Incorrect) { IncorrectSubmissions++; return verdict; }
            Solved = true; return AnswerVerdict.Correct;
        }
        // Level reset restores the authored answer state without losing the level definition.
        public void Reset()
        { selected.Clear(); Solved = false; Submissions = 0; IncorrectSubmissions = 0; }
    }
}
