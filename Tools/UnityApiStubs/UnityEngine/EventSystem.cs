namespace UnityEngine.EventSystems
{
    public class EventSystem : MonoBehaviour
    {
        public static EventSystem current { get; set; }
    }

    public class BaseInputModule : MonoBehaviour
    {
    }

    public class StandaloneInputModule : BaseInputModule
    {
    }
}
