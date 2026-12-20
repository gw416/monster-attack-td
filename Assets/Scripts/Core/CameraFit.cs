using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// The map is framed for a 16:9 screen. On narrower screens (iPads, 4:3 windows, a phone held
    /// upright) this zooms the camera out so the whole map stays in view instead of being cut off
    /// at the sides. Wider screens, like phones in landscape, keep the normal zoom.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFit : MonoBehaviour
    {
        const float DesignAspect = 16f / 9f;

        Camera cam;
        float baseSize;

        void Awake()
        {
            cam = GetComponent<Camera>();
            baseSize = cam.orthographicSize;
        }

        void LateUpdate()
        {
            float aspect = cam.aspect;
            if (aspect <= 0f) return;
            cam.orthographicSize = aspect < DesignAspect ? baseSize * DesignAspect / aspect : baseSize;
        }
    }
}
