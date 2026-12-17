using UnityEngine;

namespace Naghsh.Content
{
    // Hand-off between the menu scene and the gameplay scene. A scene load keeps static state, so
    // this is the smallest possible coupling: the menu states what to open, gameplay consumes it once.
    public static class ProductionLaunch
    {
        public static bool HasRequest { get; private set; }
        public static bool IsDevelopmentRequest { get; private set; }
        public static int LevelIndex { get; private set; }
        public static int DevelopmentIndex { get; private set; }

        public static void RequestLevel(int index)
        {
            HasRequest = true; IsDevelopmentRequest = false;
            LevelIndex = Mathf.Max(0, index); DevelopmentIndex = 0;
        }

        // Development fixtures are reachable only through an entry point compiled out of release builds.
        public static void RequestDevelopment(int index)
        {
            HasRequest = true; IsDevelopmentRequest = true;
            DevelopmentIndex = Mathf.Max(0, index); LevelIndex = 0;
        }

        // Gameplay probes both routes. Only the matching route owns the pending request.
        public static bool ConsumeLevel(out int index)
        {
            index = LevelIndex;
            if (!HasRequest || IsDevelopmentRequest) return false;
            Clear();
            return true;
        }

        public static bool ConsumeDevelopment(out int index)
        {
            index = DevelopmentIndex;
            if (!HasRequest || !IsDevelopmentRequest) return false;
            Clear();
            return true;
        }

        public static void Clear()
        { HasRequest = false; IsDevelopmentRequest = false; LevelIndex = 0; DevelopmentIndex = 0; }
    }
}
