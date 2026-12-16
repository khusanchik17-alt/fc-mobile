using System;
using System.Collections;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class SetUpAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TearDownAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class TestFixtureAttribute : Attribute
    {
    }

    public class AssertionException : Exception
    {
        public AssertionException(string message) : base(message)
        {
        }
    }

    /// <summary>
    /// Compile-time model of the NUnit assertions used by the project's EditMode and PlayMode
    /// tests. It is intentionally small: the real test runner executes the tests in Unity, while
    /// this stub lets the same sources be compiled in the headless .NET check.
    /// </summary>
    public static class Assert
    {
        public static void AreEqual(object expected, object actual)
        {
            if (!object.Equals(expected, actual))
            {
                throw new AssertionException("Expected: " + expected + " but was: " + actual);
            }
        }

        public static void AreEqual(object expected, object actual, string message)
        {
            if (!object.Equals(expected, actual))
            {
                throw new AssertionException(message);
            }
        }

        public static void AreEqual(float expected, float actual, float delta)
        {
            AreEqual(expected, actual, delta, null);
        }

        public static void AreEqual(float expected, float actual, float delta, string message)
        {
            if (Math.Abs(expected - actual) > delta)
            {
                throw new AssertionException(message ?? ("Expected: " + expected + " +/- " + delta + " but was: " + actual));
            }
        }

        public static void AreEqual(double expected, double actual, double delta)
        {
            AreEqual(expected, actual, delta, null);
        }

        public static void AreEqual(double expected, double actual, double delta, string message)
        {
            if (Math.Abs(expected - actual) > delta)
            {
                throw new AssertionException(message ?? ("Expected: " + expected + " +/- " + delta + " but was: " + actual));
            }
        }

        public static void AreSame(object expected, object actual)
        {
            if (!ReferenceEquals(expected, actual))
            {
                throw new AssertionException("Expected: same instance");
            }
        }

        public static void AreNotEqual(object expected, object actual)
        {
            if (object.Equals(expected, actual))
            {
                throw new AssertionException("Expected: not " + expected);
            }
        }

        public static void AreNotEqual(object expected, object actual, string message)
        {
            if (object.Equals(expected, actual))
            {
                throw new AssertionException(message);
            }
        }

        public static void IsTrue(bool condition)
        {
            if (!condition)
            {
                throw new AssertionException("Expected: true");
            }
        }

        public static void IsTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new AssertionException(message);
            }
        }

        public static void IsFalse(bool condition)
        {
            if (condition)
            {
                throw new AssertionException("Expected: false");
            }
        }

        public static void IsFalse(bool condition, string message)
        {
            if (condition)
            {
                throw new AssertionException(message);
            }
        }

        public static void IsNotNull(object value)
        {
            if (value == null)
            {
                throw new AssertionException("Expected: not null");
            }
        }

        public static void IsNotNull(object value, string message)
        {
            if (value == null)
            {
                throw new AssertionException(message);
            }
        }

        public static void Greater(float actual, float minimum)
        {
            if (actual <= minimum)
            {
                throw new AssertionException("Expected: greater than " + minimum + " but was: " + actual);
            }
        }

        public static void Greater(float actual, float minimum, string message)
        {
            if (actual <= minimum)
            {
                throw new AssertionException(message);
            }
        }

        public static void Greater(int actual, int minimum)
        {
            if (actual <= minimum)
            {
                throw new AssertionException("Expected: greater than " + minimum + " but was: " + actual);
            }
        }

        public static void GreaterOrEqual(float actual, float minimum)
        {
            if (actual < minimum)
            {
                throw new AssertionException("Expected: greater than or equal to " + minimum + " but was: " + actual);
            }
        }

        public static void GreaterOrEqual(float actual, float minimum, string message)
        {
            if (actual < minimum)
            {
                throw new AssertionException(message);
            }
        }

        public static void GreaterOrEqual(int actual, int minimum)
        {
            if (actual < minimum)
            {
                throw new AssertionException("Expected: greater than or equal to " + minimum + " but was: " + actual);
            }
        }

        public static void Less(float actual, float maximum)
        {
            if (actual >= maximum)
            {
                throw new AssertionException("Expected: less than " + maximum + " but was: " + actual);
            }
        }

        public static void Less(float actual, float maximum, string message)
        {
            if (actual >= maximum)
            {
                throw new AssertionException(message);
            }
        }

        public static void Less(int actual, int maximum)
        {
            if (actual >= maximum)
            {
                throw new AssertionException("Expected: less than " + maximum + " but was: " + actual);
            }
        }

        public static void Less(int actual, int maximum, string message)
        {
            if (actual >= maximum)
            {
                throw new AssertionException(message);
            }
        }

        public static void LessOrEqual(float actual, float maximum)
        {
            if (actual > maximum)
            {
                throw new AssertionException("Expected: less than or equal to " + maximum + " but was: " + actual);
            }
        }

        public static void LessOrEqual(float actual, float maximum, string message)
        {
            if (actual > maximum)
            {
                throw new AssertionException(message);
            }
        }

        public static void LessOrEqual(int actual, int maximum)
        {
            if (actual > maximum)
            {
                throw new AssertionException("Expected: less than or equal to " + maximum + " but was: " + actual);
            }
        }

        public static void Fail(string message)
        {
            throw new AssertionException(message);
        }
    }

    public static class CollectionAssert
    {
        public static void Contains(IEnumerable collection, object expected)
        {
            if (collection == null)
            {
                throw new AssertionException("Expected: collection not null");
            }

            foreach (object item in collection)
            {
                if (object.Equals(item, expected))
                {
                    return;
                }
            }

            throw new AssertionException("Expected collection to contain: " + expected);
        }
    }
}
