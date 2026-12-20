using UnityEngine;

namespace GoldenDungeons
{
    /// <summary>Изометрическая камера: следует за игроком, трясётся от ударов, кружит на титульном экране.</summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I;
        public float pitch = 52f, distance = 21f, yaw = 45f;

        Transform target;
        Vector3 focus, orbitCenter;
        float shake;
        bool orbit;

        void Awake() { I = this; }

        public void Follow(Transform t, bool snap)
        {
            target = t;
            orbit = false;
            yaw = 45f;
            if (snap && t != null) focus = t.position;
        }

        public void SetOrbit(Vector3 center)
        {
            orbit = true;
            orbitCenter = center;
            focus = center;
            target = null;
        }

        public static void Shake(float amount)
        {
            if (I != null) I.shake = Mathf.Max(I.shake, amount);
        }

        void LateUpdate()
        {
            float udt = Time.unscaledDeltaTime;
            if (orbit)
            {
                yaw += 5f * udt;
                focus = orbitCenter;
            }
            else if (target != null)
            {
                focus = Vector3.Lerp(focus, target.position, 1f - Mathf.Exp(-7f * Time.deltaTime));
            }
            Quaternion rot = Quaternion.Euler(orbit ? 40f : pitch, yaw, 0f);
            Vector3 pos = focus + Vector3.up * 0.8f - rot * Vector3.forward * (orbit ? 28f : distance);
            if (shake > 0.001f && Time.timeScale > 0f)
            {
                pos += Random.insideUnitSphere * shake;
                shake *= Mathf.Exp(-10f * udt);
            }
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
