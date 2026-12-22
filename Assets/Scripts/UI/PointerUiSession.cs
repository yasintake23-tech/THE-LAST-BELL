using UnityEngine;

namespace TheLastBell.UI
{
    /// <summary>
    /// Sürükleme veya tıklama bekleyen ekran panelleri açıkken PC imlecini serbest bırakır.
    /// Paneller açılırken <see cref="Begin"/>, kapanırken <see cref="End"/> çağırır.
    /// </summary>
    public static class PointerUiSession
    {
        private static int depth;

        public static bool Active => depth > 0;

        public static void Begin() => depth++;

        public static void End()
        {
            if (depth > 0) depth--;
        }

        public static void Reset() => depth = 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearOnDomainReload() => depth = 0;
    }
}
