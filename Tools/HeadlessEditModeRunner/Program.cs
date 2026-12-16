using System;
using System.Linq;
using System.Reflection;

namespace UF.Tools
{
    /// <summary>
    /// Executes EditMode test methods against the compile-time Unity/NUnit stubs when a Unity
    /// Editor is unavailable. This proves the test logic runs, but it does not replace the real
    /// Unity Test Runner for rendering, physics, audio device or PlayMode verification.
    /// </summary>
    internal static class Program
    {
        private static int Main()
        {
            Assembly assembly = typeof(UF.Match.MatchEngine).Assembly;
            Type[] fixtures = assembly.GetTypes()
                .Where(type => !type.IsAbstract && type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Any(method => HasAttribute(method, "TestAttribute")))
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
                .ToArray();

            int passed = 0;
            int failed = 0;

            foreach (Type fixture in fixtures)
            {
                Console.WriteLine("=== " + fixture.FullName + " ===");
                object instance;
                try
                {
                    instance = Activator.CreateInstance(fixture);
                }
                catch (Exception exception)
                {
                    Console.WriteLine("FAIL fixture setup: " + exception.Message);
                    failed++;
                    continue;
                }

                MethodInfo setUp = FindMethod(fixture, "SetUpAttribute");
                MethodInfo tearDown = FindMethod(fixture, "TearDownAttribute");

                foreach (MethodInfo test in fixture.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                             .Where(method => HasAttribute(method, "TestAttribute"))
                             .OrderBy(method => method.Name, StringComparer.Ordinal))
                {
                    try
                    {
                        setUp?.Invoke(instance, null);
                        test.Invoke(instance, null);
                        tearDown?.Invoke(instance, null);
                        Console.WriteLine("PASS " + test.Name);
                        passed++;
                    }
                    catch (Exception exception)
                    {
                        Console.WriteLine("FAIL " + test.Name + ": " + (exception.InnerException ?? exception).Message);
                        failed++;
                        try { tearDown?.Invoke(instance, null); } catch { }
                    }
                }
            }

            Console.WriteLine("HEADLESS EDITMODE SUMMARY: " + passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }

        private static MethodInfo FindMethod(Type type, string attributeName)
        {
            return type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(method => HasAttribute(method, attributeName));
        }

        private static bool HasAttribute(MethodInfo method, string attributeName)
        {
            return method.GetCustomAttributes(false).Any(attribute => attribute.GetType().Name == attributeName);
        }
    }
}
