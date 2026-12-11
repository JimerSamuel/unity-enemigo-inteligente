# Comportamiento de Enemigos en Unity

Proyecto en **Unity 6 (`6000.0.33f1`)** que implementa un enemigo inteligente con máquina de estados (**Patrulla → Detección → Persecución → Retorno → Patrulla**), detección visual mediante producto punto (`Vector3.Dot`), condiciones de abandono configurables y visualización 3D estilizada en tiempo real.

## Características principales

- **`PingPong()`**: patrullaje continuo entre `posA` y `posB` usando `Vector3.MoveTowards` y comparación de distancia al cuadrado (`sqrMagnitude < 0.001f`).
- **`Follower()`**: seguimiento del personaje respetando `minDistance` con comparación al cuadrado (`minDistance * minDistance`).
- **`Looking()`**: detección visual con `Vector3.Dot(transform.forward, directionToTarget)`, umbral `Mathf.Cos(viewAngle * 0.5f * Mathf.Deg2Rad)`, alcance máximo `detectionRange` y manejo de distancia cero.
- **Condición de abandono (Opción B + Opción A)**:
  - Distancia máxima al segmento de patrulla `A-B` mediante proyección vectorial (`ClosestPointOnSegment`).
  - Distancia máxima al jugador (`maxChaseDistanceToPlayer`).
  - Ambas activables y ajustables desde el Inspector.
- **Retorno seguro sin oscilaciones**: durante el estado `Return` no se evalúa `Looking()`, permitiendo que el enemigo regrese físicamente al segmento `A-B` antes de reanudar `PingPong()`.
- **Visualización 3D y HUD**:
  - Cono de visión 3D dinámico y anillo de distancia mínima (`VisionConeVisual.cs`).
  - Ruta luminosa `A-B`, perímetro territorial en cápsula y línea de proyección en vivo (`PatrolTerritoryVisual.cs`).
  - Robot centinela articulado con cambio de color según estado (`EnemyRigAnimator.cs`) y personaje jugador (`PlayerController.cs`).
  - Panel de telemetría en vivo (`SimulationHUD.cs`).

## Estructura del proyecto

- `Assets/Scenes/EnemyDemoScene.unity` — Escena principal lista para ejecutar.
- `Assets/Scripts/EnemyAI.cs` — Lógica principal de IA y máquina de estados.
- `Assets/Scripts/PlayerController.cs` — Movimiento del personaje y teclas rápidas de prueba.
- `Assets/Scripts/VisionConeVisual.cs` — Cono de visión dinámico y anillo de `minDistance`.
- `Assets/Scripts/PatrolTerritoryVisual.cs` — Visualizador de ruta, territorio y proyección al segmento.
- `Assets/Scripts/EnemyRigAnimator.cs` — Animación y brillo por estado del enemigo.
- `Assets/Scripts/CameraFollow.cs` — Cámara con alternancia entre vista general y seguimiento.
- `Assets/Scripts/SimulationHUD.cs` — Telemetría en vivo en pantalla.
- `Assets/Editor/SceneBuilder.cs` — Generador de la escena (`Tools → Construir Escena Enemigo Inteligente`).
- [`Respuesta_Diseno.md`](Respuesta_Diseno.md) — Comparación de las alternativas de diseño (Parte B), justificación y guía de sustentación.

## Controles en la escena

| Tecla | Acción |
| --- | --- |
| `WASD` / Flechas | Mover personaje |
| `Shift` | Correr |
| `1` | Teletransportar detrás del enemigo (prueba sin detección) |
| `2` | Teletransportar frente al enemigo (prueba de detección y persecución) |
| `3` | Alejar al personaje (prueba de abandono y retorno) |
| `C` | Alternar cámara (vista general / seguir jugador) |
| Rueda del mouse | Zoom de cámara |
| `R` | Reiniciar posiciones y estado |
