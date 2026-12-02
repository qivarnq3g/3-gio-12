using BaGio12.Gameplay;
using UnityEngine;

namespace BaGio12.Story
{
    [DefaultExecutionOrder(100)]
    public sealed class HeldPhoneView : MonoBehaviour
    {
        const string GlassMaterial = "M_NganPhoneScreen";
        const float LiftSeconds = .25f;
        static readonly Quaternion GlassReadingRotation = Quaternion.LookRotation(Vector3.down, Vector3.back);
        static HeldPhoneView activeView;

        public NightOneDirector director;
        public GameObject view;
        public Vector2 bob = new Vector2(.004f, .006f);

        Camera eyes;
        MeshRenderer glass;
        readonly Vector3[] glassCorners = new Vector3[4];
        Vector3 rest, last, glassCenter;
        Quaternion restRotation, glassRotation;
        float glassHeight, glassWidth, phase, weight, lift;
        bool hasArms;
        Rect projection;

        public static bool Available => activeView != null && activeView.HasScreen;
        public static bool Raised => Available && activeView.lift > 0;
        public static bool Ready => Available && activeView.lift > 0 && HudKit.OutCubic(activeView.lift) >= .8f
            && activeView.projection.width > 0;
        public static Rect ScreenRect => Available ? activeView.projection : default;
        public static Rect HudScreen => HudKit.FromScreenPixels(ScreenRect);

        bool HasScreen => view != null && eyes != null && eyes.isActiveAndEnabled && glass != null
            && glass.enabled && !eyes.orthographic && eyes.targetTexture == null && eyes.pixelHeight > 0 && eyes.pixelWidth > 0
            && (eyes.cullingMask & (1 << glass.gameObject.layer)) != 0;

        void Awake()
        {
            if (director == null || director.player == null || view == null) return;
            eyes = director.player.eyes;
            hasArms = director.player.GetComponentInChildren<FpsArmsAnimator>(true) != null;
            rest = view.transform.localPosition;
            restRotation = view.transform.localRotation;
            last = director.player.transform.position;
            FindGlass();
            int armsLayer = PlayerGeometry.ArmsLayer;
            if (eyes != null && armsLayer >= 0 && (eyes.cullingMask & PlayerGeometry.ArmsMask) != 0)
                foreach (var renderer in view.GetComponentsInChildren<Renderer>(true))
                    renderer.gameObject.layer = armsLayer;
        }

        void OnEnable()
        {
            if (glass != null) activeView = this;
        }

        void OnDisable()
        {
            if (activeView == this) activeView = null;
            lift = 0;
            projection = default;
            if (view != null && view.activeInHierarchy) view.SetActive(false);
        }

        void FindGlass()
        {
            foreach (var renderer in view.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                var mesh = filter.sharedMesh;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < mesh.subMeshCount && i < materials.Length; i++)
                {
                    if (materials[i] == null || materials[i].name != GlassMaterial) continue;
                    var bounds = mesh.GetSubMesh(i).bounds;
                    if (bounds.size.x <= 0 || bounds.size.z <= 0 || bounds.size.y >= bounds.size.x) continue;
                    glass = renderer;
                    var plane = glass.transform;
                    glassCenter = view.transform.InverseTransformPoint(plane.TransformPoint(bounds.center));
                    glassRotation = Quaternion.Inverse(view.transform.rotation) * plane.rotation;
                    glassHeight = plane.TransformVector(Vector3.forward * bounds.size.z).magnitude;
                    glassWidth = plane.TransformVector(Vector3.right * bounds.size.x).magnitude;
                    glassCorners[0] = new Vector3(bounds.min.x, bounds.center.y, bounds.min.z);
                    glassCorners[1] = new Vector3(bounds.min.x, bounds.center.y, bounds.max.z);
                    glassCorners[2] = new Vector3(bounds.max.x, bounds.center.y, bounds.min.z);
                    glassCorners[3] = new Vector3(bounds.max.x, bounds.center.y, bounds.max.z);
                    return;
                }
            }
        }

        void LateUpdate()
        {
            if (view == null || director == null || director.player == null) return;
            var player = director.player;
            bool carry = !hasArms && director.CarryingProloguePhone;
            bool hasScreen = HasScreen;
            bool read = hasScreen && (player.ActivePhone != 0 || director.ShowLockScreen ||
                (director.InNightTwo && director.Morning != null && director.Morning.ShowPhoneAlarm));
            lift = Mathf.MoveTowards(lift, read ? 1 : 0, Time.unscaledDeltaTime / LiftSeconds);
            float eased = HudKit.OutCubic(lift);
            bool show = carry || lift > 0;
            if (view.activeSelf != show) view.SetActive(show);

            var position = player.transform.position;
            float speed = Time.deltaTime > 0 ? Vector3.ProjectOnPlane(position - last, Vector3.up).magnitude / Time.deltaTime : 0;
            last = position;
            projection = default;
            if (!show) return;

            weight = Mathf.MoveTowards(weight, read ? 0 : Mathf.Clamp01(speed / 2.5f), Time.deltaTime * 4);
            phase += Time.deltaTime * (3 + speed * 2.2f);
            Vector3 sway = new Vector3(Mathf.Sin(phase) * bob.x, -Mathf.Abs(Mathf.Cos(phase)) * bob.y, 0) * weight;
            Vector3 low = (carry ? rest : rest + Vector3.down * .18f) + sway;
            if (lift == 0 || !hasScreen)
            {
                view.transform.SetLocalPositionAndRotation(low, restRotation);
                return;
            }

            var parent = view.transform.parent;
            float aspect = eyes.pixelWidth / (float)eyes.pixelHeight;
            float height = Mathf.Min(.76f, .49f * aspect * glassHeight / glassWidth);
            float depth = glassHeight * Mathf.Abs(eyes.projectionMatrix.m11) / (2 * height);
            var center = eyes.ViewportToWorldPoint(new Vector3(.43f, .54f, Mathf.Max(eyes.nearClipPlane + .05f, depth)));
            Quaternion rotation = Quaternion.Inverse(parent.rotation) * eyes.transform.rotation
                * GlassReadingRotation * Quaternion.Inverse(glassRotation);
            Vector3 upright = parent.InverseTransformPoint(center) - rotation * Vector3.Scale(glassCenter, view.transform.localScale);
            view.transform.SetLocalPositionAndRotation(Vector3.Lerp(low, upright, eased), Quaternion.Slerp(restRotation, rotation, eased));

            projection = ProjectGlass();
        }

        Rect ProjectGlass()
        {
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var corner in glassCorners)
            {
                var pixel = eyes.WorldToScreenPoint(glass.transform.TransformPoint(corner));
                if (pixel.z <= eyes.nearClipPlane) return default;
                min = Vector2.Min(min, pixel);
                max = Vector2.Max(max, pixel);
            }
            var viewport = eyes.pixelRect;
            if (min.x < viewport.xMin || max.x > viewport.xMax || min.y < viewport.yMin || max.y > viewport.yMax) return default;
            return Rect.MinMaxRect(min.x, Screen.height - max.y, max.x, Screen.height - min.y);
        }
    }
}
