using System;

namespace Bingo.App
{
    /// <summary>
    /// How an optional billing assembly offers its store to the game without anything referencing it. The assembly
    /// registers a factory when the app starts; the Boot scene asks for a store here and falls back to a pretend or
    /// "unavailable" one when nothing registered. Remove the billing package and the game still compiles and runs.
    /// </summary>
    public static class PurchaseServiceRegistry
    {
        static Func<IPurchaseService> s_factory;

        public static bool HasRealStore => s_factory != null;

        public static void Register(Func<IPurchaseService> factory) => s_factory = factory;

        /// <summary>A new store service, or null when no billing assembly registered one.</summary>
        public static IPurchaseService Create() => s_factory?.Invoke();

        public static void Clear() => s_factory = null;
    }
}
