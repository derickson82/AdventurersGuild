using UnityEngine;
using UnityEngine.InputSystem;

namespace AdventurersGuild.World
{
    /// Test helper: press 1-9 to jump the player to the matching observation
    /// point (in hierarchy order), facing its target. Press 0 to jump to the
    /// tower site.
    public class ObservationPointHopper : MonoBehaviour
    {
        public ObservationPoint[] points;
        public Transform towerSite;

        [Tooltip("Height of the camera above the player's feet.")]
        public float eyeHeight = 1.7f;

        CharacterController _cc;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit0Key.wasPressedThisFrame && towerSite != null)
                MoveTo(towerSite.position + Vector3.up * 2f, null);

            for (int i = 0; i < points.Length && i < 9; i++)
            {
                if (kb[Key.Digit1 + i].wasPressedThisFrame && points[i] != null)
                    MoveTo(points[i].transform.position - Vector3.up * eyeHeight, points[i].target);
            }
        }

        void MoveTo(Vector3 feet, Transform lookAt)
        {
            // A CharacterController overrides transform changes while enabled.
            if (_cc != null) _cc.enabled = false;
            transform.position = feet;
            if (lookAt != null)
            {
                Vector3 flat = lookAt.position - feet;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(flat);
            }
            if (_cc != null) _cc.enabled = true;
        }
    }
}
