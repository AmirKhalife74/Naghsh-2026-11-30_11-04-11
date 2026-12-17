using System;
using UnityEngine;

namespace Naghsh.Content
{
    // Minimal offline key/value port so progression is testable without PlayerPrefs.
    public interface IProgressStore
    {
        int Read(string key, int fallback);
        void Write(string key, int value);
        void Delete(string key);
    }

    public sealed class PlayerPrefsProgressStore : IProgressStore
    {
        public int Read(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);
        public void Write(string key, int value) { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); }
        public void Delete(string key) { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
    }

    // One chapter of ordered production levels. Completion is a 31-bit mask, which is enough for
    // a chapter and keeps the save file a single integer with no migration step.
    public sealed class ProductionProgress
    {
        public const int MaximumLevels = 31;
        public const string LegacyKey = "naghsh.chapter01.progress";
        public const string DefaultKey = "naghsh.press.progress";
        private readonly IProgressStore store;
        private readonly string key;
        public ProductionProgress(IProgressStore store = null, string key = DefaultKey)
        { this.store = store ?? new PlayerPrefsProgressStore(); this.key = key ?? DefaultKey; }
        // The approved press level used bit zero. Higher legacy bits refer to archived
        // content, so they cannot grant completion to new catalog entries.
        public int Mask => key == DefaultKey
            ? store.Read(key, store.Read(LegacyKey, 0) & 1)
            : store.Read(key, 0);
        public bool IsCompleted(int index) => index >= 0 && index < MaximumLevels && (Mask & (1 << index)) != 0;
        public bool IsUnlocked(int index) => index >= 0 && index < MaximumLevels &&
            (index == 0 || IsCompleted(index) || IsCompleted(index - 1));
        public bool MarkCompleted(int index)
        {
            if (index < 0 || index >= MaximumLevels) return false;
            var current = Mask; var next = current | (1 << index);
            if (next == current) return false;
            store.Write(key, next); return true;
        }
        public int CompletedCount(int count)
        {
            var total = 0;
            for (var i = 0; i < Math.Min(count, MaximumLevels); i++) if (IsCompleted(i)) total++;
            return total;
        }
        // Returns the first level the player has not finished, else the last level for replay.
        public int FirstUnfinished(int count)
        {
            if (count <= 0) return 0;
            for (var i = 0; i < Math.Min(count, MaximumLevels); i++) if (!IsCompleted(i)) return i;
            return count - 1;
        }
        public void Clear()
        {
            // An explicit reset must take precedence over a previously imported save.
            if (key == DefaultKey) store.Write(key, 0);
            else store.Delete(key);
        }
    }
}
