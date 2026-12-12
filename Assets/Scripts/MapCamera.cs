using UnityEngine;

namespace CityFoundry
{
    [RequireComponent(typeof(Camera))]
    public sealed class MapCamera : MonoBehaviour
    {
        Vector3 focus = new(-61f, 0, 1f);
        float zoom = 48f,yaw=14,pitch=57;
        internal float Yaw=>yaw;
        internal float Pitch=>pitch;
        Camera view;
        Vector3 dragAnchor;
        bool dragging;

        void Awake()
        {
            view = GetComponent<Camera>();
            view.orthographic = true;
            view.nearClipPlane = .3f;
            view.farClipPlane = 600f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = MapMesh.Tint(0x79acae);
            ApplyPose();
        }

        internal Vector3 Focus=>focus;
        internal float Zoom=>zoom;
        internal void Restore(Vector3 point,float size,float heading=14,float tilt=57) { focus=point; zoom=Mathf.Clamp(size,13,78); yaw=Mathf.Repeat(heading,360); pitch=Mathf.Clamp(tilt,35,82); ApplyPose(); }

        public Vector3 ScreenPoint(Vector3 world) => view.WorldToScreenPoint(world);

        public Vector3 GroundAt(Vector3 screen, float height = 0)
        {
            Ray ray = view.ScreenPointToRay(screen);
            return ray.origin + ray.direction * ((height-ray.origin.y) / ray.direction.y);
        }

        internal void FaceNorth() { yaw=0; pitch=57; ApplyPose(); }

        public void FocusAt(Vector3 point)
        {
            focus = point;
            ApplyPose();
        }

        internal void Tour(Vector3 eye,Quaternion heading)
        {
            view.orthographic=false;
            view.fieldOfView=63;
            view.nearClipPlane=.065f;
            transform.SetPositionAndRotation(eye,heading);
        }
        internal void ReturnToMap()
        {
            view.orthographic=true;
            view.nearClipPlane=.3f;
            ApplyPose();
        }
        void ApplyPose()
        {
            focus.x = Mathf.Clamp(focus.x, RoadNetwork.MinX * RoadNetwork.Spacing, RoadNetwork.MaxX * RoadNetwork.Spacing);
            focus.z = Mathf.Clamp(focus.z, RoadNetwork.MinZ * RoadNetwork.Spacing, RoadNetwork.MaxZ * RoadNetwork.Spacing);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            transform.position = focus - transform.forward * 180;
            view.orthographicSize = zoom;
        }

        // The road tool samples the cursor after the camera finishes moving this frame.
        internal void Navigate()
        {
            Vector3 mouse = Input.mousePosition;
            float turn=(Input.GetKey(KeyCode.Period)?1:0)-(Input.GetKey(KeyCode.Comma)?1:0);
            float tilt=(Input.GetKey(KeyCode.PageUp)?1:0)-(Input.GetKey(KeyCode.PageDown)?1:0);
            yaw=Mathf.Repeat(yaw+turn*70*Time.unscaledDeltaTime,360);
            pitch=Mathf.Clamp(pitch+tilt*42*Time.unscaledDeltaTime,35,82);
            if (Input.GetKeyDown(KeyCode.Home)) FaceNorth();
            if (turn!=0 || tilt!=0) ApplyPose();
            float scroll = Input.mouseScrollDelta.y;
            if (scroll != 0) ZoomAt(mouse, scroll);
            if (Held(KeyCode.Equals, KeyCode.KeypadPlus) || Held(KeyCode.Minus, KeyCode.KeypadMinus))
            {
                float direction = Held(KeyCode.Equals, KeyCode.KeypadPlus) ? 1 : -1;
                ZoomAt(new Vector3(Screen.width * .5f, Screen.height * .5f), direction * 7 * Time.unscaledDeltaTime);
            }

            if (Input.GetMouseButtonDown(2))
            {
                dragAnchor = GroundAt(mouse);
                dragging = true;
            }
            dragging &= Input.GetMouseButton(2);
            if (dragging) focus += dragAnchor - GroundAt(mouse);
            else
            {
                Vector3 right = transform.right;
                Vector3 forward = new(-right.z, 0, right.x);
                int x = (Held(KeyCode.D, KeyCode.RightArrow) ? 1 : 0) - (Held(KeyCode.A, KeyCode.LeftArrow) ? 1 : 0);
                int z = (Held(KeyCode.W, KeyCode.UpArrow) ? 1 : 0) - (Held(KeyCode.S, KeyCode.DownArrow) ? 1 : 0);
                focus += (right * x + forward * z).normalized * (zoom * 1.3f * Time.unscaledDeltaTime);
            }
            ApplyPose();
        }

        void ZoomAt(Vector3 screen, float steps)
        {
            Vector3 target = GroundAt(screen);
            zoom = Mathf.Clamp(zoom * Mathf.Pow(.87f, steps), 13f, 78f);
            ApplyPose();
            focus += target - GroundAt(screen);
            ApplyPose();
        }

        static bool Held(KeyCode letter, KeyCode arrow) => Input.GetKey(letter) || Input.GetKey(arrow);
    }
}
