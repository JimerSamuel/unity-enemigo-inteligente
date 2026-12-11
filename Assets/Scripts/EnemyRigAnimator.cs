using UnityEngine;

public class EnemyRigAnimator : MonoBehaviour
{
    [SerializeField] private EnemyAI enemyAI;

    private Transform chassis;
    private Transform radarDish;
    private Transform statusCrystal;
    private Renderer visorRenderer;
    private Renderer crystalRenderer;

    private readonly Color patrolGlow = new Color(0.1f, 0.9f, 1f);
    private readonly Color chaseGlow = new Color(1f, 0.15f, 0.2f);
    private readonly Color returnGlow = new Color(1f, 0.72f, 0.1f);

    public void Configure(EnemyAI ai)
    {
        enemyAI = ai;
    }

    private void Start()
    {
        if (enemyAI == null)
        {
            enemyAI = GetComponent<EnemyAI>();
        }

        chassis = transform.Find("Chassis");
        if (chassis != null)
        {
            Transform head = chassis.Find("Head");
            if (head != null)
            {
                Transform visor = head.Find("Visor");
                if (visor != null) visorRenderer = visor.GetComponent<Renderer>();
                radarDish = head.Find("RadarPivot");
            }
        }

        statusCrystal = transform.Find("StatusCrystal");
        if (statusCrystal != null)
        {
            crystalRenderer = statusCrystal.GetComponent<Renderer>();
        }
    }

    private void Update()
    {
        float bobSpeed = enemyAI != null && enemyAI.CurrentState == EnemyState.Chase ? 7f : 3.2f;
        float bobHeight = 0.08f;

        if (chassis != null)
        {
            Vector3 pos = chassis.localPosition;
            pos.y = 0.15f + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            chassis.localPosition = pos;
        }

        if (radarDish != null)
        {
            float spin = enemyAI != null && enemyAI.CurrentState == EnemyState.Chase ? 240f : 90f;
            radarDish.Rotate(Vector3.up, spin * Time.deltaTime, Space.Self);
        }

        if (statusCrystal != null)
        {
            float crystalSpin = enemyAI != null && enemyAI.CurrentState == EnemyState.Chase ? 260f : 80f;
            statusCrystal.Rotate(Vector3.up, crystalSpin * Time.deltaTime, Space.World);
            Vector3 cPos = statusCrystal.localPosition;
            cPos.y = 2.65f + Mathf.Sin(Time.time * 4f) * 0.12f;
            statusCrystal.localPosition = cPos;
        }

        if (enemyAI != null)
        {
            Color targetColor = patrolGlow;
            if (enemyAI.CurrentState == EnemyState.Chase) targetColor = chaseGlow;
            else if (enemyAI.CurrentState == EnemyState.Return) targetColor = returnGlow;

            ApplyGlow(visorRenderer, targetColor);
            ApplyGlow(crystalRenderer, targetColor);
        }
    }

    private void ApplyGlow(Renderer targetRenderer, Color glowColor)
    {
        if (targetRenderer == null) return;
        Material mat = targetRenderer.material;
        mat.color = Color.Lerp(mat.color, glowColor, Time.deltaTime * 10f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", mat.color * 1.6f);
        }
    }
}
