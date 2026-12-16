namespace UnityEngine
{
    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(
            RectTransform rect,
            Vector2 screenPoint,
            Camera camera,
            out Vector2 localPoint)
        {
            Vector3 position = rect != null ? rect.position : Vector3.zero;
            localPoint = new Vector2(screenPoint.x - position.x, screenPoint.y - position.y);
            return rect != null;
        }
    }
}
