using System;
using System.Collections.Generic;
using UnityEngine;

namespace Naghsh.Content
{
    // Chapter-wide symbol bank artwork. Levels choose which authored symbols they offer; the
    // library only supplies the visual for an identifier, so no alphabet is assumed anywhere.
    [CreateAssetMenu(menuName = "Naghsh/Symbol Library", fileName = "SymbolLibrary")]
    public sealed class SymbolLibraryAsset : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string symbolId;
            public Sprite sprite;
        }
        [SerializeField] private List<Entry> entries = new List<Entry>();
        public int Count => entries.Count;
        public IReadOnlyList<Entry> Entries => entries;
        public Sprite Find(string symbolId)
        {
            if (string.IsNullOrEmpty(symbolId)) return null;
            foreach (var entry in entries)
                if (entry != null && entry.symbolId == symbolId) return entry.sprite;
            return null;
        }
    }
}
