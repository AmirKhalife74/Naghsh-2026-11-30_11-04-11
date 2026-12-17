using System;
using UnityEngine;

namespace Naghsh.Content
{
    // Local, offline player preferences. No audio architecture is introduced here: the values are
    // persisted and exposed so the menu can honour them, and so a future audio mixer can read them.
    public interface ISettingsStore
    {
        int Read(string key, int fallback);
        void Write(string key, int value);
    }

    public sealed class PlayerPrefsSettingsStore : ISettingsStore
    {
        public int Read(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);
        public void Write(string key, int value) { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); }
    }

    public sealed class AppSettings
    {
        public const string MusicKey = "naghsh.settings.music";
        public const string SoundKey = "naghsh.settings.sfx";

        private readonly ISettingsStore store;

        public AppSettings(ISettingsStore store = null)
        { this.store = store ?? new PlayerPrefsSettingsStore(); }

        public bool MusicEnabled
        {
            get => store.Read(MusicKey, 1) != 0;
            set { store.Write(MusicKey, value ? 1 : 0); Changed?.Invoke(); }
        }

        public bool SoundEnabled
        {
            get => store.Read(SoundKey, 1) != 0;
            set { store.Write(SoundKey, value ? 1 : 0); Changed?.Invoke(); }
        }

        public event Action Changed;

        public void ToggleMusic() => MusicEnabled = !MusicEnabled;
        public void ToggleSound() => SoundEnabled = !SoundEnabled;
    }
}
