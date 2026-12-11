# Comportamiento de Enemigos en Unity — Respuesta de Diseño (Parte B)

## 1. Comparación de las tres alternativas de abandono de persecución

### Opción A: Distancia al personaje (`‖targetCharacter - enemigo‖ > X`)
- **Cómo funciona:** El enemigo abandona la persecución cuando el jugador logra alejarse más de `X` unidades respecto a la posición actual del enemigo.
- **Ventaja:** Resulta intuitiva y premia al jugador cuando escapa corriendo más rápido o usa movilidad para romper la distancia.
- **Limitación crítica (kiting / arrastre infinito):** Si el jugador mantiene una distancia menor que `X` y retrocede progresivamente, puede arrastrar al enemigo por todo el mapa lejos de su zona asignada sin que la condición de abandono se cumpla jamás. Esto rompe el diseño de niveles y deja desprotegida el área que el enemigo debía vigilar.

### Opción B: Distancia al área de patrulla (segmento entre `A` y `B`)
- **Cómo funciona:** Se delimita un territorio en forma de cápsula (estadio) de radio `X` alrededor del segmento `AB`. En cada fotograma de persecución se calcula el punto más cercano del segmento `AB` al enemigo mediante proyección vectorial acotada:
  1. Se calcula el vector del segmento: $\vec{ab} = B - A$.
  2. Se proyecta la posición del enemigo $P$ sobre $\vec{ab}$ y se normaliza el parámetro $t$:
     $$t = \text{Clamp01}\!\left(\frac{(P - A) \cdot \vec{ab}}{\|\vec{ab}\|^2}\right)$$
  3. El punto más cercano del segmento es:
     $$Q = A + t\,\vec{ab}$$
  4. Si $\|P - Q\|^2 > X^2$, el enemigo ha salido de su territorio y abandona la persecución.
- **Ventajas:**
  - Impide el arrastre infinito (*kiting*): el enemigo nunca abandona su zona de vigilancia más allá del límite configurado.
  - Es simétrica y consistente a lo largo de toda la ruta entre `A` y `B`, sin importar en qué punto del trayecto detectó al jugador.
  - Además, el mismo punto proyectado `Q` sirve como destino óptimo de retorno físico al segmento antes de reanudar `PingPong()`.
- **Limitación:** Si el jugador permanece dentro del territorio pero escapa muy rápido hasta el extremo opuesto, el enemigo podría seguir persiguiéndolo mientras ambos estén dentro del radio del segmento.

### Opción C: Distancia a la última posición de patrulla
- **Cómo funciona:** Justo en el instante en que el enemigo pasa de `Patrol` a `Chase`, guarda su posición actual (`lastPatrolPos`). Abandona la persecución si se aleja más de `X` unidades de `lastPatrolPos`.
- **Ventaja:** Es muy simple de implementar (solo una resta vectorial y una comparación con `sqrMagnitude`) y garantiza un punto exacto de retorno sobre la ruta.
- **Limitaciones:**
  - Crea un territorio circular asimétrico que depende del azar de dónde estaba el enemigo al detectar al jugador.
  - Si detecta al jugador cerca de `A` y el jugador corre hacia `B` (a lo largo de la propia ruta de patrulla), el enemigo podría abandonar la persecución incluso estando encima de su propio camino de patrulla.

---

## 2. Solución elegida y justificación

**Solución implementada:** **Combinación de Opción B (territorio del segmento `A-B`) + Opción A (distancia máxima al jugador)**, ambas activables y configurables desde el Inspector en `EnemyAI.cs` (`maxChaseDistanceToSegment` y `maxChaseDistanceToPlayer`).

### Por qué es la mejor opción
1. **Control territorial real (Opción B):** Al proyectar la posición del enemigo sobre el segmento `AB`, garantizamos que el guardia nunca pueda ser sacado de su zona de patrulla más allá de `maxChaseDistanceToSegment`, eliminando por completo el problema de arrastre infinito.
2. **Escape justo para el jugador (Opción A):** Si el jugador usa sprint y logra sacar más de `maxChaseDistanceToPlayer` unidades de ventaja, el enemigo también desiste de inmediato sin obligar al jugador a salir del perímetro.
3. **Retorno limpio y sin oscilaciones:** Al dispararse cualquiera de las dos condiciones, la máquina de estados (`EnemyState`) cambia a `Return`, calcula `returnPoint = ClosestPointOnSegment(transform.position, posA.position, posB.position)` y desplaza físicamente al enemigo de vuelta al segmento. Durante `Return` **no se evalúa `Looking()`**, evitando que vuelva a entrar en `Chase` a mitad del regreso o genere movimientos contradictorios. Al llegar al segmento (`remaining.sqrMagnitude < 0.001f`), retoma `PingPong()` hacia el extremo (`A` o `B`) más lejano para continuar fluidamente su patrulla.

---

## 3. Guía rápida para la sustentación

- **Vectores y desplazamiento:** `MoveTowards(actual, destino, speed * Time.deltaTime)` avanza sin sobrepasar la meta y de forma independiente de los FPS.
- **Distancias al cuadrado (`sqrMagnitude`):** Comparar `vector.sqrMagnitude > r * r` evita calcular `Mathf.Sqrt()` en cada fotograma (`Update`), siendo matemáticamente equivalente para valores no negativos.
- **Producto punto (`Vector3.Dot`):** Con vectores unitarios (`transform.forward` y `directionToTarget`), el producto punto equivale a $\cos(\alpha)$. Para un campo visual total de `90°`, la mitad es `45°`, cuyo coseno es $\cos(45^\circ) \approx 0.707$. Si `dot >= threshold` y la distancia está dentro de `detectionRange`, `Looking()` devuelve `true`.
- **Demostración en vivo en la escena (`EnemyDemoScene.unity`):**
  - **Sin personaje detectable:** el enemigo patrulla en azul/cian entre `posA` y `posB`.
  - **Tecla `1`:** coloca al jugador detrás del enemigo (el producto punto es negativo, no inicia persecución).
  - **Tecla `2`:** coloca al jugador frente al enemigo dentro del cono (cambia a rojo `PERSECUCION` y se detiene al entrar en `minDistance`).
  - **Mover con `WASD` + `Shift` o Tecla `3`:** saca al enemigo del perímetro naranja o rompe la distancia al jugador → cambia a ámbar `RETORNO A PATRULLA`, ignora detección mientras vuelve al segmento y reanuda `PingPong()`.
  - **Tecla `C`:** alterna entre vista general de la arena y seguimiento al jugador.
  - **Tecla `R`:** reinicia posiciones y estado.
