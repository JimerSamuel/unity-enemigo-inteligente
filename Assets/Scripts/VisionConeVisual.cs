using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class VisionConeVisual : MonoBehaviour
{
    [SerializeField] private EnemyAI enemyAI;
    [SerializeField] private int segments = 48;
    [SerializeField] private float heightOffset = 0.06f;

    private Mesh coneMesh;
    private Material coneMaterial;
    private LineRenderer minDistanceRing;
    private float cachedAngle = -1f;
    private float cachedRange = -1f;
    private float cachedMinDist = -1f;

    private readonly Color patrolColor = new Color(0.10f, 0.85f, 0.95f, 0.28f);
    private readonly Color chaseColor = new Color(1.00f, 0.22f, 0.25f, 0.36f);
    private readonly Color returnColor = new Color(1.00f, 0.72f, 0.12f, 0.28f);

    public void Configure(EnemyAI ai)
    {
        enemyAI = ai;
    }

    private void Awake()
    {
        coneMesh = new Mesh { name = "VisionConeMesh" };
        GetComponent<MeshFilter>().mesh = coneMesh;

        Shader shader = Shader.Find("Sprites/Default");
        coneMaterial = new Material(shader);
        MeshRenderer mr = GetComponent<MeshRenderer>();
        mr.material = coneMaterial;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        GameObject ringObj = new GameObject("MinDistanceRing");
        ringObj.transform.SetParent(transform, false);
        minDistanceRing = ringObj.AddComponent<LineRenderer>();
        minDistanceRing.useWorldSpace = false;
        minDistanceRing.loop = true;
        minDistanceRing.startWidth = 0.06f;
        minDistanceRing.endWidth = 0.06f;
        minDistanceRing.material = new Material(shader);
        minDistanceRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void LateUpdate()
    {
        if (enemyAI == null) return;

        if (!Mathf.Approximately(cachedAngle, enemyAI.ViewAngle) ||
            !Mathf.Approximately(cachedRange, enemyAI.DetectionRange))
        {
            cachedAngle = enemyAI.ViewAngle;
            cachedRange = enemyAI.DetectionRange;
            RebuildConeMesh(cachedAngle, cachedRange);
        }

        if (!Mathf.Approximately(cachedMinDist, enemyAI.MinDistance))
        {
            cachedMinDist = enemyAI.MinDistance;
            RebuildMinDistanceRing(cachedMinDist);
        }

        Color targetColor = patrolColor;
        if (enemyAI.CurrentState == EnemyState.Chase)
        {
            float pulse = 0.30f + Mathf.Sin(Time.time * 8f) * 0.10f;
            targetColor = new Color(chaseColor.r, chaseColor.g, chaseColor.b, pulse);
        }
        else if (enemyAI.CurrentState == EnemyState.Return)
        {
            targetColor = returnColor;
        }

        coneMaterial.color = Color.Lerp(coneMaterial.color, targetColor, Time.deltaTime * 10f);

        Color ringCol = new Color(targetColor.r, targetColor.g, targetColor.b, 0.85f);
        minDistanceRing.startColor = ringCol;
        minDistanceRing.endColor = ringCol;
    }

    private void RebuildConeMesh(float angle, float range)
    {
        int vertexCount = segments + 2;
        Vector3[] vertices = new Vector3[vertexCount];
        int[] triangles = new int[segments * 3];

        vertices[0] = new Vector3(0f, heightOffset, 0f);
        float halfAngle = angle * 0.5f;
        float step = angle / segments;

        for (int i = 0; i <= segments; i++)
        {
            float currentAngle = -halfAngle + step * i;
            float rad = currentAngle * Mathf.Deg2Rad;
            vertices[i + 1] = new Vector3(Mathf.Sin(rad) * range, heightOffset, Mathf.Cos(rad) * range);
        }

        for (int i = 0; i < segments; i++)
        {
            int triIdx = i * 3;
            triangles[triIdx] = 0;
            triangles[triIdx + 1] = i + 1;
            triangles[triIdx + 2] = i + 2;
        }

        coneMesh.Clear();
        coneMesh.vertices = vertices;
        coneMesh.triangles = triangles;
        coneMesh.RecalculateNormals();
    }

    private void RebuildMinDistanceRing(float radius)
    {
        int ringPoints = 48;
        minDistanceRing.positionCount = ringPoints;
        for (int i = 0; i < ringPoints; i++)
        {
            float rad = (i / (float)ringPoints) * Mathf.PI * 2f;
            minDistanceRing.SetPosition(i, new Vector3(Mathf.Cos(rad) * radius, heightOffset + 0.02f, Mathf.Sin(rad) * radius));
        }
    }
}
