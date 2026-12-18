using UnityEngine;

namespace AdventurersGuild.World
{
    /// A named spot to watch the test tower from. The generator places these
    /// at about 0.5, 2, 5 and 10 km from the tower site. Its transform sits
    /// at eye height and faces the target.
    public class ObservationPoint : MonoBehaviour
    {
        [Tooltip("What this point is watching, normally the tower site.")]
        public Transform target;

        [Tooltip("Planned distance to the target, in metres.")]
        public float plannedDistance;

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 10f);
            if (target != null)
            {
                Gizmos.color = new Color(0f, 1f, 1f, 0.4f);
                Gizmos.DrawLine(transform.position, target.position);
            }
        }
    }
}
