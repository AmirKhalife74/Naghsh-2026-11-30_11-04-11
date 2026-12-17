using System;
using System.Collections.Generic;
using System.Linq;

namespace Naghsh.Engine
{
    public static class LevelValidator
    {
        public static IReadOnlyList<string> Validate(LevelDefinition level)
        {
            var errors = new List<string>();
            if (level == null) { errors.Add("Level definition is missing."); return errors; }
            if (string.IsNullOrWhiteSpace(level.Id)) errors.Add("Level identifier is missing.");
            if (level.SchemaVersion != 1) errors.Add("Only schema version 1 is supported.");
            if (level.ContentRevision < 1) errors.Add("Content revision must be positive.");
            if (string.IsNullOrWhiteSpace(level.DisplayName)) errors.Add("Display name is missing.");
            var entities = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entity in level.Entities)
            {
                if (entity == null) { errors.Add("Entity definition is missing."); continue; }
                if (string.IsNullOrWhiteSpace(entity.Id)) errors.Add("Entity identifier is missing.");
                else if (!entities.Add(entity.Id)) errors.Add($"Duplicate entity identifier '{entity.Id}'.");
                if (string.IsNullOrWhiteSpace(entity.AssetId)) errors.Add($"Entity '{entity.Id}' asset identifier is missing.");
                if (float.IsNaN(entity.X) || float.IsInfinity(entity.X) || float.IsNaN(entity.Y) || float.IsInfinity(entity.Y))
                    errors.Add($"Entity '{entity.Id}' position must be finite.");
            }
            var symbols = new HashSet<string>(StringComparer.Ordinal);
            foreach (var symbol in level.Symbols)
            {
                if (symbol == null || string.IsNullOrWhiteSpace(symbol.Id)) { errors.Add("Symbol identifier is missing."); continue; }
                if (!symbols.Add(symbol.Id)) errors.Add($"Duplicate symbol identifier '{symbol.Id}'.");
                if (string.IsNullOrWhiteSpace(symbol.DisplayText)) errors.Add($"Symbol '{symbol.Id}' display text is missing.");
            }
            if (level.Answer == null || level.Answer.SymbolIds.Count == 0) errors.Add("Answer must contain at least one symbol.");
            else foreach (var id in level.Answer.SymbolIds)
                if (id == null || !symbols.Contains(id)) errors.Add($"Answer references unknown symbol '{id}'.");
            if (level.HintIds.Count > 0 || level.RuleIds.Count > 0) errors.Add("Hints and legacy external RuleIds are unsupported; author inline Rules instead.");
            var hints = new HashSet<string>(StringComparer.Ordinal);
            if (level.Hints.Count > 8) errors.Add("At most 8 inline hints are supported per level.");
            foreach (var hint in level.Hints)
            {
                if (hint == null || string.IsNullOrWhiteSpace(hint.Id)) { errors.Add("Hint identifier is missing."); continue; }
                if (!hints.Add(hint.Id)) errors.Add($"Duplicate hint identifier '{hint.Id}'.");
                if (string.IsNullOrWhiteSpace(hint.Text)) errors.Add($"Hint '{hint.Id}' text is missing.");
            }
            errors.AddRange(InteractionValidator.Validate(level));
            errors.AddRange(RuleValidator.Validate(level));
            errors.AddRange(PhysicsValidator.Validate(level));
            errors.AddRange(ForceFieldValidator.Validate(level));
            errors.AddRange(OpticalValidator.Validate(level));
            errors.AddRange(LiquidValidator.Validate(level));
            return errors;
        }
        public static void ThrowIfInvalid(LevelDefinition level)
        {
            var errors = Validate(level);
            if (errors.Count > 0) throw new ArgumentException(string.Join("\n", errors), nameof(level));
        }
    }
}
