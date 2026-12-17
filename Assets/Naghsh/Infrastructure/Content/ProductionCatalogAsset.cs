using System.Collections.Generic;
using UnityEngine;

namespace Naghsh.Content
{
    // The single source of production levels. The main menu, the level selection screen and the
    // gameplay scene all read this asset, so adding a puzzle never changes navigation code.
    [CreateAssetMenu(menuName = "Naghsh/Production Catalog", fileName = "ProductionCatalog")]
    public sealed class ProductionCatalogAsset : ScriptableObject
    {
        [SerializeField] private List<LevelAsset> levels = new List<LevelAsset>();

        public int Count
        {
            get
            {
                if (levels == null) return 0;
                var count = 0;
                for (var i = 0; i < levels.Count; i++) if (levels[i] != null) count++;
                return count;
            }
        }

        // Null entries are skipped, so a half-filled catalog can never produce an empty slot.
        public LevelAsset LevelAt(int index)
        {
            if (levels == null || index < 0) return null;
            var seen = 0;
            for (var i = 0; i < levels.Count; i++)
            {
                if (levels[i] == null) continue;
                if (seen == index) return levels[i];
                seen++;
            }
            return null;
        }

        public bool Contains(LevelAsset level)
        {
            if (levels == null || level == null) return false;
            for (var i = 0; i < levels.Count; i++) if (levels[i] == level) return true;
            return false;
        }

        public int IndexOf(LevelAsset level)
        {
            if (levels == null || level == null) return -1;
            var seen = 0;
            for (var i = 0; i < levels.Count; i++)
            {
                if (levels[i] == null) continue;
                if (levels[i] == level) return seen;
                seen++;
            }
            return -1;
        }

        // Editor and setup helpers only; runtime code reads through Count/LevelAt.
        public void SetLevels(IEnumerable<LevelAsset> value)
        {
            levels = value == null ? new List<LevelAsset>() : new List<LevelAsset>(value);
        }

        public IReadOnlyList<LevelAsset> Levels => levels ?? (IReadOnlyList<LevelAsset>)new List<LevelAsset>();
    }
}
