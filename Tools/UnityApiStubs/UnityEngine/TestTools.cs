using System.Collections;

namespace UnityEngine
{
    public enum LogType
    {
        Error = 0,
        Assert = 1,
        Warning = 2,
        Log = 3,
        Exception = 4
    }
}

namespace UnityEngine.TestTools
{
    public class UnityTestAttribute : System.Attribute
    {
    }

    public class UnitySetUpAttribute : System.Attribute
    {
    }

    public class UnityTearDownAttribute : System.Attribute
    {
    }

    public static class LogAssert
    {
        public static void NoUnexpectedReceived()
        {
        }

        public static void Expect(LogType type, string message)
        {
        }
    }
}
