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

        public static void Begin() => Active = MenuEnabled;
        public static void End()
        {
            Active = false;
            Overrides.Clear();
        }

        public static bool Read(string key) => Active && Overrides.TryGetValue(key, out bool value)
            ? value : PlayerPrefs.GetInt(key) == 1;

        public static void Write(string key, bool value)
        {
            if (Active) { Overrides[key] = value; return; }
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
