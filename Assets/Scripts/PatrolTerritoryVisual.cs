using System.Collections.Generic;
using UnityEngine;

public class PatrolTerritoryVisual : MonoBehaviour
{
    [SerializeField] private EnemyAI enemyAI;
    [SerializeField] private float yOffset = 0.08f;

    private LineRenderer patrolRouteLine;
    private LineRenderer territoryBoundaryLine;
    private LineRenderer tetherLine;
    private float cachedLeashRadius = -1f;

    public void Configure(EnemyAI ai)
    {
        enemyAI = ai;
    }

    private void Awake()
    {
        Shader shader = Shader.Find("Sprites/Default");

        patrolRouteLine = CreateLine("PatrolRouteLine", shader, 0.14f, false);
        patrolRouteLine.startColor = new Color(0.15f, 0.85f, 1f, 0.9f);
        patrolRouteLine.endColor = new Color(0.15f, 0.85f, 1f, 0.9f);

        territoryBoundaryLine = CreateLine("TerritoryBoundaryLine", shader, 0.09f, true);
        territoryBoundaryLine.startColor = new Color(1f, 0.65f, 0.15f, 0.45f);
        territoryBoundaryLine.endColor = new Color(1f, 0.65f, 0.15f, 0.45f);

        tetherLine = CreateLine("SegmentTetherLine", shader, 0.08f, false);
        tetherLine.startColor = new Color(1f, 0.85f, 0.2f, 0.85f);
        tetherLine.endColor = new Color(1f, 0.35f, 0.2f, 0.85f);
    }

    private LineRenderer CreateLine(string objName, Shader shader, float width, bool loop)
    {
        GameObject child = new GameObject(objName);
        child.transform.SetParent(transform, false);
        LineRenderer lr = child.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = loop;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.material = new Material(shader);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return lr;
    }

    private void LateUpdate()
    {
        if (enemyAI == null || enemyAI.PosA == null || enemyAI.PosB == null) return;

        Vector3 a = new Vector3(enemyAI.PosA.position.x, yOffset, enemyAI.PosA.position.z);
        Vector3 b = new Vector3(enemyAI.PosB.position.x, yOffset, enemyAI.PosB.position.z);

        patrolRouteLine.positionCount = 2;
        patrolRouteLine.SetPosition(0, a);
        patrolRouteLine.SetPosition(1, b);

        territoryBoundaryLine.enabled = enemyAI.UseSegmentLeash;
        if (enemyAI.UseSegmentLeash && !Mathf.Approximately(cachedLeashRadius, enemyAI.MaxChaseDistanceToSegment))
        {
            cachedLeashRadius = enemyAI.MaxChaseDistanceToSegment;
            BuildStadiumBoundary(a, b, cachedLeashRadius);
        }

        bool showTether = enemyAI.CurrentState != EnemyState.Patrol;
        tetherLine.enabled = showTether;
        if (showTether)
        {
            Vector3 enemyPos = new Vector3(enemyAI.transform.position.x, yOffset + 0.04f, enemyAI.transform.position.z);
            Vector3 closest = new Vector3(enemyAI.ClosestPatrolPoint.x, yOffset + 0.04f, enemyAI.ClosestPatrolPoint.z);
            tetherLine.positionCount = 2;
            tetherLine.SetPosition(0, closest);
            tetherLine.SetPosition(1, enemyPos);
        }
    }

    private void BuildStadiumBoundary(Vector3 a, Vector3 b, float radius)
    {
        Vector3 dir = b - a;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
        {
            dir = Vector3.right;
        }
        else
        {
            dir.Normalize();
        }

        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
        int arcSteps = 20;
        List<Vector3> points = new List<Vector3>(arcSteps * 2 + 2);

        for (int i = 0; i <= arcSteps; i++)
        {
            float angle = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, i / (float)arcSteps);
            Vector3 offset = (dir * Mathf.Cos(angle) + perp * Mathf.Sin(angle)) * radius;
            points.Add(b + offset);
        }

        for (int i = 0; i <= arcSteps; i++)
        {
            float angle = Mathf.Lerp(Mathf.PI * 0.5f, Mathf.PI * 1.5f, i / (float)arcSteps);
            Vector3 offset = (dir * Mathf.Cos(angle) + perp * Mathf.Sin(angle)) * radius;
            points.Add(a + offset);
        }

        territoryBoundaryLine.positionCount = points.Count;
        territoryBoundaryLine.SetPositions(points.ToArray());
    }
}
