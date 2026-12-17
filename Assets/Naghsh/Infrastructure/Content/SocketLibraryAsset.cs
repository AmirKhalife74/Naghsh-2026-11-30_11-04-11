using System;
using System.Collections.Generic;
using UnityEngine;

namespace Naghsh.Content
{
    // Optional artwork for authored snap targets. Levels whose targets have no entry keep the
    // neutral development placeholders, so fixtures and production content share one scene.
    [CreateAssetMenu(menuName = "Naghsh/Socket Library", fileName = "SocketLibrary")]
    public sealed class SocketLibraryAsset : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string targetId;
            public Sprite sprite;
            public Vector2 size = new Vector2(150, 150);
        }
        [SerializeField] private List<Entry> entries = new List<Entry>();
        public IReadOnlyList<Entry> Entries => entries;
        public bool TryFind(string targetId, out Sprite sprite, out Vector2 size)
        {
            sprite = null; size = Vector2.zero;
            if (string.IsNullOrEmpty(targetId)) return false;
            foreach (var entry in entries)
                if (entry != null && entry.targetId == targetId)
                { sprite = entry.sprite; size = entry.size; return sprite != null; }
            return false;
        }
    }
}
