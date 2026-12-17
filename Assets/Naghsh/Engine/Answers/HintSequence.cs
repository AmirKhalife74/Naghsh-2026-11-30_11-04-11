using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Naghsh.Engine
{
    // Authored, ordered hints. Revealed one step per request; never reveals the answer itself.
    public sealed class HintSequence
    {
        private readonly ReadOnlyCollection<HintDefinition> hints;
        public HintSequence(LevelDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            hints = definition.Hints ?? new ReadOnlyCollection<HintDefinition>(Array.Empty<HintDefinition>());
        }
        public int Count => hints.Count;
        public int Revealed { get; private set; }
        public bool HasMore => Revealed < hints.Count;
        public HintDefinition Current => Revealed == 0 ? null : hints[Revealed - 1];
        public HintDefinition Next()
        {
            if (!HasMore) return null;
            return hints[Revealed++];
        }
        public void Reset() => Revealed = 0;
        public string Text => Current?.Text ?? string.Empty;
    }
}
