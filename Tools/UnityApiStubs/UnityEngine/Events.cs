using System;

namespace UnityEngine.Events
{
    // Mirrors the delegates that ship with UnityEngine.Events in the real Unity
    // runtime. Keeping them in this namespace (instead of UnityEngine.UI) makes
    // the headless compilation stubs agree with the editor's assembly layout.
    public delegate void UnityAction();

    public delegate void UnityAction<T>(T argument);

    public delegate void UnityAction<T1, T2>(T1 arg1, T2 arg2);

    public delegate void UnityAction<T1, T2, T3>(T1 arg1, T2 arg2, T3 arg3);

    public delegate void UnityAction<T1, T2, T3, T4>(T1 arg1, T2 arg2, T3 arg3, T4 arg4);
}
