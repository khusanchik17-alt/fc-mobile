using UnityEngine;

namespace UF.Audio
{
    public enum StadiumAudioKind
    {
        None = 0,
        GoalPost = 1,
        Net = 2,
        AdBoard = 3,
        Ground = 4
    }

    /// <summary>
    /// Marks procedural stadium colliders so the audio director can tell a goal-post ping from a
    /// net swish when the ball reports a deflection.
    /// </summary>
    public sealed class StadiumAudioTag : MonoBehaviour
    {
        public StadiumAudioKind Kind = StadiumAudioKind.None;
    }
}
