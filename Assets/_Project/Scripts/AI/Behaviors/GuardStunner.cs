using UnityEngine;
using UnityEngine.Rendering;

namespace MyTestDip.AI.Behaviors
{
    [DisallowMultipleComponent]
    public sealed class GuardStunner : MonoBehaviour
    {
        [SerializeField] private GameObject modelPrefab;

        private static readonly Vector3 GripOffset = new Vector3(-0.025f, -0.027f, 0.028f);
        private static readonly Vector3 BeltOffset = new Vector3(0.247f, 0.002f, -0.035f);
        private static readonly Vector3 LeftTip = new Vector3(-0.012f, 0.087f, 0.213f);
        private static readonly Vector3 RightTip = new Vector3(0.012f, 0.087f, 0.213f);
        private static readonly Vector3 SparkOffset = new Vector3(0f, 0.087f, 0.224f);

        private Material casing;
        private Material glow;
        private LineRenderer mainArc;
        private LineRenderer sideArc;
        private Light flash;
        private Transform rightHand;
        private Quaternion gripRotation = Quaternion.identity;

        public Transform Device { get; private set; }
        public Transform BeltMount { get; private set; }
        public bool InHand => Device != null && rightHand != null && Device.parent == rightHand;
        public Vector3 DischargePosition => Device != null ? Device.TransformPoint(SparkOffset) : transform.position;

        private void Awake()
        {
            if (modelPrefab == null)
                return;

            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Shader bodyShader = lit != null && lit.isSupported ? lit : unlit;
            Shader arcShader = unlit != null && unlit.isSupported ? unlit : bodyShader;
            if (cube == null || bodyShader == null || arcShader == null)
                return;

            casing = new Material(bodyShader) { color = new Color(0.09f, 0.12f, 0.16f) };
            glow = new Material(arcShader) { color = new Color(0.30f, 0.97f, 1f) };

            Animator animator = FindHumanoidAnimator();
            Transform hips = animator != null ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (animator != null)
                FindHandGrip(animator);
            BeltMount = new GameObject("Крепление шокера").transform;
            BeltMount.gameObject.layer = hips != null ? hips.gameObject.layer : gameObject.layer;
            BeltMount.SetParent(transform, false);
            Vector3 hipsPosition = hips != null ? transform.InverseTransformPoint(hips.position) : Vector3.up * 0.95f;
            // Ориентируем крепление по корпусу: оси кости таза зависят от модели.
            BeltMount.SetLocalPositionAndRotation(hipsPosition + BeltOffset, Quaternion.Euler(94f, 0f, 0f));
            if (hips != null)
                BeltMount.SetParent(hips, true);

            BuildClip(cube);
            Device = Instantiate(modelPrefab, BeltMount, false).transform;
            Device.name = "Шокер";
            BuildSpark();
        }

        public void SetReady(bool ready)
        {
            if (Device == null || rightHand == null || ready == InHand)
                return;

            if (!ready)
            {
                Holster();
                return;
            }

            Device.SetParent(rightHand, false);
            Device.SetLocalPositionAndRotation(gripRotation * GripOffset, gripRotation);
            Device.localScale = Vector3.one;
        }

        private void Holster()
        {
            PresentSpark(false);
            if (Device == null || BeltMount == null)
                return;

            Device.SetParent(BeltMount, false);
            Device.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Device.localScale = Vector3.one;
        }

        public void PresentSpark(bool active)
        {
            if (mainArc == null)
                return;

            if (active)
                RefreshArcs();
            mainArc.enabled = active;
            sideArc.enabled = active;
            flash.enabled = active;
        }

        private Animator FindHumanoidAnimator()
        {
            foreach (Animator animator in GetComponentsInChildren<Animator>(true))
            {
                Avatar avatar = animator.avatar;
                if (avatar == null || !avatar.isValid || !avatar.isHuman)
                    continue;

                return animator;
            }

            return null;
        }

        private void FindHandGrip(Animator animator)
        {
            rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform middle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            Transform index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            Transform little = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (rightHand == null || middle == null || index == null || little == null)
                return;

            // Оси кости кисти зависят от модели. Направление прибора задаём по пальцам Ch15.
            Vector3 fingers = middle.position - rightHand.position;
            Vector3 thumbSide = index.position - little.position;
            if (Vector3.Cross(fingers, thumbSide).sqrMagnitude > 0.00000001f)
                gripRotation = Quaternion.Inverse(rightHand.rotation) * Quaternion.LookRotation(fingers, thumbSide);
        }

        private void BuildClip(Mesh cube)
        {
            AddBlock(BeltMount, "Основание", cube, casing, new Vector3(-0.027f, 0.063f, 0.062f),
                new Vector3(0.015f, 0.054f, 0.145f));
            AddBlock(BeltMount, "Верхняя скоба", cube, casing, new Vector3(-0.016f, 0.082f, 0.011f),
                new Vector3(0.041f, 0.020f, 0.025f));
            AddBlock(BeltMount, "Нижняя скоба", cube, casing, new Vector3(-0.016f, 0.052f, 0.117f),
                new Vector3(0.041f, 0.018f, 0.025f));
        }

        private void BuildSpark()
        {
            mainArc = AddArc("Разряд", 7, 0.010f);
            sideArc = AddArc("Ответвление разряда", 5, 0.005f);

            var source = new GameObject("Свет разряда", typeof(Light));
            source.layer = Device.gameObject.layer;
            source.transform.SetParent(Device, false);
            source.transform.localPosition = SparkOffset;
            flash = source.GetComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(0.35f, 0.82f, 1f);
            flash.range = 1.6f;
            flash.intensity = 2.4f;
            flash.shadows = LightShadows.None;
            flash.enabled = false;
        }

        private static Transform AddBlock(Transform parent, string objectName, Mesh mesh, Material material,
            Vector3 position, Vector3 size)
        {
            var block = new GameObject(objectName, typeof(MeshFilter), typeof(MeshRenderer));
            block.layer = parent.gameObject.layer;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.GetComponent<MeshFilter>().sharedMesh = mesh;
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            return block.transform;
        }

        private LineRenderer AddArc(string objectName, int pointCount, float width)
        {
            var arc = new GameObject(objectName, typeof(LineRenderer));
            arc.layer = Device.gameObject.layer;
            arc.transform.SetParent(Device, false);
            var line = arc.GetComponent<LineRenderer>();
            line.sharedMaterial = glow;
            line.useWorldSpace = false;
            line.positionCount = pointCount;
            line.startWidth = width;
            line.endWidth = width * 0.65f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.generateLightingData = true;
            line.enabled = false;
            return line;
        }

        private void LateUpdate()
        {
            if (mainArc != null && mainArc.enabled)
                RefreshArcs();
        }

        private void RefreshArcs()
        {
            float phase = Time.unscaledTime * 43f;
            DrawArc(mainArc, phase, 0.105f, 0.032f);
            DrawArc(sideArc, phase + 1.8f, 0.055f, -0.028f);
        }

        private static void DrawArc(LineRenderer line, float phase, float forward, float lift)
        {
            int last = line.positionCount - 1;
            line.SetPosition(0, LeftTip);
            for (int i = 1; i < last; i++)
            {
                float t = (float)i / last;
                float envelope = Mathf.Sin(t * Mathf.PI);
                Vector3 point = Vector3.Lerp(LeftTip, RightTip, t);
                point.y += envelope * (lift + 0.031f * Mathf.Sin(phase + i * 4.9f));
                point.z += envelope * (forward + 0.024f * Mathf.Cos(phase + i * 3.2f));
                line.SetPosition(i, point);
            }
            line.SetPosition(last, RightTip);
        }

        private void OnDisable() => PresentSpark(false);

        private void OnDestroy()
        {
            if (InHand)
                Destroy(Device.gameObject);
            if (BeltMount != null)
                Destroy(BeltMount.gameObject);
            if (casing != null)
                Destroy(casing);
            if (glow != null)
                Destroy(glow);
        }
    }
}
