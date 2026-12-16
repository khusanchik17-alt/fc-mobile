using System.Collections.Generic;

namespace UnityEngine
{
    /// <summary>Minimal UnityEngine.Object stub used for semantic compilation only.</summary>
    public class Object
    {
        public string name { get; set; } = string.Empty;

        public static void Destroy(Object obj)
        {
            GameObject gameObject = obj as GameObject;
            if (gameObject != null)
            {
                gameObject.SetActive(false);
                gameObject.transform.SetParent(null, false);
            }
        }

        public static void Destroy(Object obj, float t)
        {
            Destroy(obj);
        }

        public static void DestroyImmediate(Object obj)
        {
            Destroy(obj);
        }

        public static void DestroyImmediate(Object obj, bool allowDestroyingAssets)
        {
            Destroy(obj);
        }

        public static T Instantiate<T>(T original) where T : Object
        {
            return original;
        }

        public static Object Instantiate(Object original)
        {
            return original;
        }
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject
        {
            return (T)System.Activator.CreateInstance(typeof(T));
        }
    }

    public class GameObject : Object
    {
        private readonly List<Component> components = new List<Component>();
        private readonly Transform transformInstance;

        public GameObject()
        {
            name = "New Game Object";
            transformInstance = new RectTransform();
            transformInstance.gameObjectInternal = this;
            transformInstance.transformInternal = transformInstance;
            components.Add(transformInstance);
        }

        public GameObject(string name) : this()
        {
            this.name = name;
        }

        public GameObject(string name, params System.Type[] components) : this(name)
        {
            if (components == null)
            {
                return;
            }

            for (int i = 0; i < components.Length; i++)
            {
                AddComponent(components[i]);
            }
        }

        public Transform transform => transformInstance;

        public int layer { get; set; }

        public string tag { get; set; } = "Untagged";

        public bool activeSelf { get; private set; } = true;

        public bool activeInHierarchy => activeSelf;

        public void SetActive(bool value)
        {
            activeSelf = value;
        }

        public T AddComponent<T>() where T : Component
        {
            T component = System.Activator.CreateInstance<T>();
            Attach(component);
            return component;
        }

        public Component AddComponent(System.Type componentType)
        {
            Component component = (Component)System.Activator.CreateInstance(componentType);
            Attach(component);
            return component;
        }

        private void Attach(Component component)
        {
            component.gameObjectInternal = this;
            component.transformInternal = transformInstance;
            components.Add(component);
        }

        public T GetComponent<T>() where T : Component
        {
            for (int i = 0; i < components.Count; i++)
            {
                if (components[i] is T typed)
                {
                    return typed;
                }
            }

            return null;
        }

        public Component GetComponent(System.Type componentType)
        {
            for (int i = 0; i < components.Count; i++)
            {
                if (componentType.IsInstanceOfType(components[i]))
                {
                    return components[i];
                }
            }

            return null;
        }

        public T GetComponentInChildren<T>() where T : Component
        {
            T own = GetComponent<T>();
            if (own != null)
            {
                return own;
            }

            for (int i = 0; i < transformInstance.childCount; i++)
            {
                T child = transformInstance.GetChild(i).gameObject.GetComponentInChildren<T>();
                if (child != null)
                {
                    return child;
                }
            }

            return null;
        }

        public T[] GetComponentsInChildren<T>() where T : Component
        {
            List<T> results = new List<T>();
            CollectComponents(results);
            return results.ToArray();
        }

        private void CollectComponents<T>(List<T> results) where T : Component
        {
            for (int i = 0; i < components.Count; i++)
            {
                if (components[i] is T typed)
                {
                    results.Add(typed);
                }
            }

            for (int i = 0; i < transformInstance.childCount; i++)
            {
                transformInstance.GetChild(i).gameObject.CollectComponents(results);
            }
        }
    }

    public class Component : Object
    {
        internal GameObject gameObjectInternal;
        internal Transform transformInternal;

        public GameObject gameObject => gameObjectInternal;

        public Transform transform => transformInternal;

        public T GetComponent<T>() where T : Component
        {
            return gameObjectInternal != null ? gameObjectInternal.GetComponent<T>() : null;
        }

        public Component GetComponent(System.Type componentType)
        {
            return gameObjectInternal != null ? gameObjectInternal.GetComponent(componentType) : null;
        }

        public T GetComponentInChildren<T>() where T : Component
        {
            return gameObjectInternal != null ? gameObjectInternal.GetComponentInChildren<T>() : null;
        }

        public T[] GetComponentsInChildren<T>() where T : Component
        {
            return gameObjectInternal != null ? gameObjectInternal.GetComponentsInChildren<T>() : new T[0];
        }

        public T GetComponentInParent<T>() where T : Component
        {
            Transform current = transformInternal;
            while (current != null)
            {
                T component = current.GetComponent<T>();
                if (component != null)
                {
                    return component;
                }

                current = current.parent;
            }

            return null;
        }
    }

    public class Behaviour : Component
    {
        public bool enabled { get; set; } = true;
    }

    public class MonoBehaviour : Behaviour
    {
        public static void DontDestroyOnLoad(Object target)
        {
        }

        public Coroutine StartCoroutine(System.Collections.IEnumerator routine)
        {
            return new Coroutine();
        }

        public void StopCoroutine(Coroutine routine)
        {
        }

        public void StopCoroutine(System.Collections.IEnumerator routine)
        {
        }

        public void StopAllCoroutines()
        {
        }
    }

    public class Transform : Component
    {
        private readonly List<Transform> children = new List<Transform>();
        private Transform parentInternal;

        public new string name
        {
            get => gameObjectInternal != null ? gameObjectInternal.name : base.name;
            set
            {
                if (gameObjectInternal != null)
                {
                    gameObjectInternal.name = value;
                }
                else
                {
                    base.name = value;
                }
            }
        }

        public Vector3 position { get; set; }

        public Vector3 localPosition { get; set; }

        public Quaternion rotation { get; set; } = Quaternion.identity;

        public Quaternion localRotation { get; set; } = Quaternion.identity;

        public Vector3 localScale { get; set; } = Vector3.one;

        public Transform parent => parentInternal;

        public int childCount => children.Count;

        public void SetParent(Transform parent, bool worldPositionStays = false)
        {
            if (parentInternal != null)
            {
                parentInternal.children.Remove(this);
            }

            parentInternal = parent;

            if (parent != null)
            {
                parent.children.Add(this);
            }
        }

        public Transform GetChild(int index)
        {
            return children[index];
        }

        public void SetAsFirstSibling()
        {
            if (parentInternal == null)
            {
                return;
            }

            parentInternal.children.Remove(this);
            parentInternal.children.Insert(0, this);
        }

        public void LookAt(Vector3 target)
        {
        }

        public Vector3 InverseTransformDirection(Vector3 direction)
        {
            return direction;
        }

        public Matrix4x4 localToWorldMatrix => Matrix4x4.identity;

        public Matrix4x4 worldToLocalMatrix => Matrix4x4.identity;

        public Vector3 forward => Vector3.forward;

        public Vector3 up => Vector3.up;

        public Vector3 right => Vector3.right;
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }

        public Vector2 anchorMax { get; set; }

        public Vector2 pivot { get; set; }

        public Vector2 anchoredPosition { get; set; }

        public Vector2 sizeDelta { get; set; }

        public Vector2 offsetMin { get; set; }

        public Vector2 offsetMax { get; set; }
    }

    public class Coroutine : YieldInstruction
    {
    }

    public class YieldInstruction
    {
    }

    public class WaitForSeconds : YieldInstruction
    {
        public WaitForSeconds(float seconds)
        {
        }
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object
        {
            return null;
        }

        public static T GetBuiltinResource<T>(string path) where T : Object
        {
            try
            {
                return (T)System.Activator.CreateInstance(typeof(T));
            }
            catch
            {
                return null;
            }
        }
    }

    public static class Application
    {
        public delegate void LogCallback(string condition, string stackTrace, LogType type);

        public static event LogCallback logMessageReceived;

        public static string persistentDataPath => string.Empty;

        public static string dataPath => string.Empty;

        public static int targetFrameRate { get; set; }

        public static void Quit()
        {
        }
    }

    public static class Debug
    {
        public static void Log(object message)
        {
        }

        public static void LogWarning(object message)
        {
        }

        public static void LogError(object message)
        {
        }
    }

    public static class JsonUtility
    {
        public static string ToJson(object obj, bool prettyPrint = false)
        {
            return "{}";
        }

        public static T FromJson<T>(string json)
        {
            return default;
        }
    }

    public static class LayerMask
    {
        public static int NameToLayer(string layerName)
        {
            return 0;
        }
    }

    public static class Time
    {
        public static float deltaTime => 0.016f;

        public static float fixedDeltaTime => 0.02f;

        public static float unscaledDeltaTime => 0.016f;

        public static float timeScale { get; set; } = 1f;
    }

    public static class Input
    {
        private static readonly HashSet<KeyCode> downKeys = new HashSet<KeyCode>();
        private static readonly HashSet<KeyCode> upKeys = new HashSet<KeyCode>();
        private static readonly HashSet<KeyCode> heldKeys = new HashSet<KeyCode>();
        private static readonly HashSet<int> mouseButtons = new HashSet<int>();
        private static readonly List<Touch> touches = new List<Touch>();

        public static Vector3 mousePosition { get; set; } = Vector3.zero;
        public static int touchCount => touches.Count;

        public static bool GetKeyDown(KeyCode key)
        {
            return downKeys.Contains(key);
        }

        public static bool GetKeyUp(KeyCode key)
        {
            return upKeys.Contains(key);
        }

        public static bool GetKey(KeyCode key)
        {
            return heldKeys.Contains(key);
        }

        public static float GetAxisRaw(string axisName)
        {
            return 0f;
        }

        public static bool GetMouseButton(int button)
        {
            return mouseButtons.Contains(button);
        }

        public static Touch GetTouch(int index)
        {
            return touches[index];
        }

        public static void SimulateKeyDown(KeyCode key)
        {
            downKeys.Add(key);
            heldKeys.Add(key);
            upKeys.Remove(key);
        }

        public static void SimulateKeyUp(KeyCode key)
        {
            downKeys.Remove(key);
            heldKeys.Remove(key);
            upKeys.Add(key);
        }

        public static void SimulateMouseButton(int button, bool pressed)
        {
            if (pressed)
            {
                mouseButtons.Add(button);
            }
            else
            {
                mouseButtons.Remove(button);
            }
        }

        /// <summary>Simulates a touch frame. Ended/canceled touches stay readable until ResetInput.</summary>
        public static void SimulateTouch(int fingerId, Vector2 position, TouchPhase phase)
        {
            for (int i = touches.Count - 1; i >= 0; i--)
            {
                if (touches[i].fingerId == fingerId)
                {
                    touches.RemoveAt(i);
                }
            }

            touches.Add(new Touch
            {
                fingerId = fingerId,
                position = position,
                phase = phase
            });
        }

        public static void ResetInput()
        {
            downKeys.Clear();
            upKeys.Clear();
            heldKeys.Clear();
            mouseButtons.Clear();
            touches.Clear();
            mousePosition = Vector3.zero;
        }
    }

    public enum TouchPhase
    {
        Began = 0,
        Moved = 1,
        Stationary = 2,
        Ended = 3,
        Canceled = 4
    }

    public struct Touch
    {
        public int fingerId;
        public Vector2 position;
        public TouchPhase phase;
    }

    public enum KeyCode
    {
        None = 0,
        A = 97,
        B = 98,
        C = 99,
        D = 100,
        E = 101,
        F = 102,
        G = 103,
        H = 104,
        I = 105,
        J = 106,
        K = 107,
        L = 108,
        M = 109,
        N = 110,
        O = 111,
        P = 112,
        Q = 113,
        R = 114,
        S = 115,
        T = 116,
        U = 117,
        V = 118,
        W = 119,
        X = 120,
        Y = 121,
        Z = 122,
        Space = 32,
        Return = 13,
        KeypadEnter = 271,
        Escape = 27,
        LeftArrow = 276,
        RightArrow = 275,
        UpArrow = 273,
        DownArrow = 274,
        LeftShift = 304,
        RightShift = 303,
        LeftControl = 296,
        JoystickButton0 = 330,
        JoystickButton1 = 331,
        JoystickButton2 = 332,
        JoystickButton3 = 333,
        JoystickButton4 = 334,
        JoystickButton5 = 335,
        JoystickButton6 = 336,
        JoystickButton7 = 337,
        JoystickButton8 = 338
    }

    public static class Random
    {
        public struct State
        {
        }

        public static State state { get; set; }

        public static float value => 0.5f;

        public static int Range(int minInclusive, int maxInclusive)
        {
            return minInclusive;
        }

        public static float Range(float minInclusive, float maxInclusive)
        {
            return minInclusive;
        }

        public static void InitState(int seed)
        {
        }
    }
}

namespace UnityEngine
{
    [System.AttributeUsage(System.AttributeTargets.Class, AllowMultiple = true)]
    public class RequireComponentAttribute : System.Attribute
    {
        public RequireComponentAttribute(System.Type componentType)
        {
        }

        public RequireComponentAttribute(System.Type componentType, System.Type componentType2)
        {
        }
    }
}
