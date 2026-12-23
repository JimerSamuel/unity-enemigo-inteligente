using UnityEngine;

public class SimulationHUD : MonoBehaviour
{
    [SerializeField] private EnemyAI enemyAI;
    [SerializeField] private PlayerMovement playerMovement;

    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle badgeStyle;
    private Texture2D panelBg;
    private Texture2D patrolBg;
    private Texture2D chaseBg;
    private Texture2D returnBg;

    public void Configure(EnemyAI ai, PlayerMovement player)
    {
        enemyAI = ai;
        playerMovement = player;
    }

    private void EnsureStyles()
    {
        if (panelStyle != null) return;

        panelBg = MakeTexture(new Color(0.06f, 0.09f, 0.14f, 0.86f));
        patrolBg = MakeTexture(new Color(0.08f, 0.58f, 0.72f, 0.95f));
        chaseBg = MakeTexture(new Color(0.82f, 0.16f, 0.20f, 0.95f));
        returnBg = MakeTexture(new Color(0.82f, 0.54f, 0.08f, 0.95f));

        panelStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = panelBg },
            padding = new RectOffset(14, 14, 12, 12)
        };

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            normal = { textColor = new Color(0.86f, 0.91f, 0.96f) }
        };

        badgeStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
    }

    private Texture2D MakeTexture(Color col)
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, col);
        tex.Apply();
        return tex;
    }

    private void OnGUI()
    {
        if (enemyAI == null) return;
        EnsureStyles();

        GUILayout.BeginArea(new Rect(18, 18, 355, 345), panelStyle);
        GUILayout.Label("TELEMETRIA - ENEMIGO & PLAYER", titleStyle);
        GUILayout.Space(5);

        string stateText = "PATRULLA (PingPong)";
        badgeStyle.normal.background = patrolBg;
        if (enemyAI.CurrentState == EnemyState.Chase)
        {
            stateText = "PERSECUCION (Follower)";
            badgeStyle.normal.background = chaseBg;
        }
        else if (enemyAI.CurrentState == EnemyState.Return)
        {
            stateText = "RETORNO A PATRULLA";
            badgeStyle.normal.background = returnBg;
        }

        GUILayout.Box(stateText, badgeStyle, GUILayout.Height(26));
        GUILayout.Space(6);

        GUILayout.Label($"Dot: {enemyAI.LastDotProduct:F3} | Umbral: {enemyAI.DotThreshold:F3} | Alcance: {enemyAI.DetectionRange:F1} u", labelStyle);
        GUILayout.Label($"Dist. Jugador: {enemyAI.DistanceToPlayer:F2} u (Min: {enemyAI.MinDistance:F1} u)", labelStyle);
        GUILayout.Label($"Dist. Segmento A-B: {enemyAI.DistanceToPatrolSegment:F2} / {enemyAI.MaxChaseDistanceToSegment:F1} u", labelStyle);

        if (playerMovement != null)
        {
            GUILayout.Space(6);
            string animState = !playerMovement.IsGrounded
                ? "Jump / Air"
                : (playerMovement.IsRunning ? "Running" : (playerMovement.IsWalking ? "Walking" : "Idle"));
            GUILayout.Label($"Player Animator: {animState} | Vel: {playerMovement.CurrentSpeed:F1}", labelStyle);
            GUILayout.Label($"isGrounded: {playerMovement.IsGrounded} | GroundCheck: {playerMovement.RequireGroundCheck}", labelStyle);
        }

        GUILayout.Space(8);
        GUILayout.Label("WASD: Mover | Shift: Sprint | Space: Jump | Mouse: Orbita", labelStyle);
        GUILayout.Label("Pruebas: [1] Detras | [2] Delante | [3] Lejos | [R] Reset", labelStyle);
        GUILayout.EndArea();
    }
}
