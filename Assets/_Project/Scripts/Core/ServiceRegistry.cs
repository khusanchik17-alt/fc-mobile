using System;
using System.Collections.Generic;

namespace UF.Core
{
    /// <summary>
    /// Minimal service locator. Keeps subsystem wiring explicit without pulling a DI framework
    /// into a mobile project, and keeps every service reachable from UI and AI code.
    /// </summary>
    public static class Services
    {
        private static readonly Dictionary<Type, object> Registry = new Dictionary<Type, object>();

        public static void Register<T>(T instance) where T : class
        {
            if (instance == null)
            {
                Registry.Remove(typeof(T));
                return;
            }

            Registry[typeof(T)] = instance;
        }

        public static T Get<T>() where T : class
        {
            return Registry.TryGetValue(typeof(T), out object value) ? value as T : null;
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Registry.TryGetValue(typeof(T), out object value) && value is T typed)
            {
                service = typed;
                return true;
            }

            service = null;
            return false;
        }

        public static void Reset()
        {
            Registry.Clear();
        }
    }
}
