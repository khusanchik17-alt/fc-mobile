using UF.Match;
using UnityEngine;

namespace UF.Presentation
{
    /// <summary>
    /// Broadcast touchline camera. It tracks the ball along the length of the pitch, eases into
    /// position and keeps a wide enough framing to read the whole move.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MatchCamera : MonoBehaviour
    {
        private MatchEngine engine;
        private Camera view;
        private Vector3 positionVelocity;
        private Vector3 focus;
        private Vector3 focusVelocity;

        public void Bind(MatchEngine match)
        {
            engine = match;
            view = GetComponent<Camera>();
            view.fieldOfView = 40f;
            view.nearClipPlane = 0.3f;
            view.farClipPlane = 2000f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.012f, 0.02f, 0.04f);

            focus = new Vector3(0f, 0.8f, 0f);
            enabled = true;
        }

        private void LateUpdate()
        {
            if (engine == null || engine.Ball == null)
            {
                return;
            }

            Vector3 ballPosition = engine.Ball.Position;

            float followX = Mathf.Clamp(ballPosition.x * 0.62f, -30f, 30f);
            float followZ = Mathf.Clamp(ballPosition.z * 0.14f, -4f, 4f);
            float heightScale = Mathf.Clamp(engine.Config != null ? engine.Config.Settings.cameraHeight : 1f, 0.75f, 1.5f);
            Vector3 targetPosition = new Vector3(followX, (23.5f + Mathf.Abs(ballPosition.x) * 0.05f) * heightScale, -45f + followZ);

            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref positionVelocity, 0.65f);

            Vector3 targetFocus = new Vector3(ballPosition.x * 0.78f, 0.7f, ballPosition.z * 0.28f);
            focus = Vector3.SmoothDamp(focus, targetFocus, ref focusVelocity, 0.4f);

            Quaternion targetRotation = Quaternion.LookRotation(focus - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-7f * Time.deltaTime));
        }
    }
}
