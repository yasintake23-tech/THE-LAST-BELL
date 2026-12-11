using System.Collections.Generic;
using UnityEngine;

namespace TheLastBell.Gameplay
{
    public static class DeveloperTestSession
    {
        // The internal APK is built in release mode. Set this to false for a public build.
        public const bool MenuEnabled = true;
        private static readonly Dictionary<string, bool> Overrides = new();
        public static bool Active { get; private set; }
        public static bool LabMode { get; private set; }
        public static void BeginLab() { End(); LabMode = MenuEnabled; Begin(); }
        public static void EndLab() { End(); LabMode = false; }

        internal static Dictionary<string, bool> Snapshot() => Active ? new Dictionary<string, bool>(Overrides) : null;

        internal static void Restore(Dictionary<string, bool> snapshot)
        {
            End();
            if (snapshot == null) return;
            Begin();
            foreach (var item in snapshot) Overrides[item.Key] = item.Value;
        }

        public static void Begin() => Active = MenuEnabled;
        // Checkpoint restoration reuses scene reset routines but must never save their test overrides.
        internal static void BeginCheckpointRestore() => Active = true;
        public static void End()
        {
            Active = false;
            Overrides.Clear();
        }

        public static bool Read(string key) => Active && Overrides.TryGetValue(key, out bool value)
            ? value : !LabMode && PlayerPrefs.GetInt(key) == 1;

        public static void Write(string key, bool value)
        {
            if (Active || LabMode) { Overrides[key] = value; return; }
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
