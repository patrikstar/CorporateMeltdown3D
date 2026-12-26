using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Конус зрения на полу. Лучи обрезаются стенами, поэтому конус не просвечивает сквозь них.
    /// Меш строится в мировых координатах, сам объект стоит в начале координат.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class VisionConeMesh : MonoBehaviour
    {
        [SerializeField] private int rays = 20;
        [SerializeField] private float minRebuildInterval = 0.05f;
        [SerializeField] private float floorY = 0.05f;
        [SerializeField] private float rayHeight = 1f;
        [SerializeField] private LayerMask blockers = ~0;

        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private Material material;
        private Vector3[] vertices;
        private int[] triangles;
        private float lastBuildTime = -10f;
        private Vector3 lastOrigin;
        private Vector3 lastForward;
        private float lastDistance;
        private float lastAngle;

        public void Initialize(LayerMask sightBlockers)
        {
            blockers = sightBlockers;
        }

        private void Awake()
        {
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;

            mesh = new Mesh { name = "VisionCone" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = GetComponent<MeshRenderer>();

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            material = new Material(shader);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            vertices = new Vector3[rays + 2];
            triangles = new int[rays * 3];
            SetAlert(false);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (mesh != null) Destroy(mesh);
        }

        public void SetVisible(bool visible)
        {
            if (meshRenderer != null) meshRenderer.enabled = visible;
        }

        public void SetAlert(bool alert)
        {
            if (material == null) return;
            Color c = alert ? new Color(1f, 0.15f, 0.1f, 0.4f) : new Color(1f, 0.9f, 0.2f, 0.28f);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", c);
            if (material.HasProperty("_Color")) material.SetColor("_Color", c);
        }

        /// <summary>Перестраивает конус: origin, направление (на плоскости XZ), дальность, полный угол.</summary>
        public void Rebuild(Vector3 origin, Vector3 forward, float distance, float fullAngle)
        {
            if (mesh == null) return;

            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();

            // Не пересобираем меш, если NPC почти не двигался, и не чаще раз в minRebuildInterval.
            bool unchanged = (origin - lastOrigin).sqrMagnitude < 0.0004f
                && Vector3.Dot(forward, lastForward) > 0.9998f
                && Mathf.Approximately(distance, lastDistance)
                && Mathf.Approximately(fullAngle, lastAngle);
            if (unchanged && Time.time - lastBuildTime < 0.5f) return;
            if (Time.time - lastBuildTime < minRebuildInterval) return;
            lastBuildTime = Time.time;
            lastOrigin = origin;
            lastForward = forward;
            lastDistance = distance;
            lastAngle = fullAngle;

            Vector3 eye = new Vector3(origin.x, rayHeight, origin.z);
            vertices[0] = new Vector3(origin.x, floorY, origin.z);

            float start = -fullAngle * 0.5f;
            float step = fullAngle / rays;

            for (int i = 0; i <= rays; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, start + step * i, 0f) * forward;
                float length = distance;
                if (Physics.Raycast(eye, dir, out RaycastHit hit, distance, blockers, QueryTriggerInteraction.Ignore))
                    length = hit.distance;

                Vector3 p = origin + dir * length;
                vertices[i + 1] = new Vector3(p.x, floorY, p.z);
            }

            // По часовой стрелке, если смотреть сверху: иначе лицевая сторона смотрит в пол и камера конус не видит.
            for (int i = 0; i < rays; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }
    }
}
