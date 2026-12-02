# Ajustes de detección y presentación

Se conservó el diseño del laberinto y la conexión que configuraste entre **Portal13E (ciudad)** y **Portal13S (Backrooms)**.

- El monstruo deambula buscando destinos a **18–32 m de camino** alrededor del jugador. Antes eran 8–19 m.
- La caminata se oye a **12 m**, en lugar de 24 m. Un primer paso provoca una búsqueda y un segundo paso dentro de 1.8 s confirma la persecución. La carrera mantiene **40 m y alerta inmediata**.
- Levantarse sin desplazarse ya no genera pasos: el detector exige intención de movimiento y desplazamiento real, y descarta reajustes pequeños de la cápsula. La visión conserva peligro real a corta distancia, pero requiere exposición antes de confirmar una detección.
- Se corrigió la recuperación de la cámara cuando la referencia del portal apunta al objeto jugador en lugar de a un componente Camera. Los portales 13E/13S tienen cámaras vinculadas correctamente, vistas independientes de 512 × 1024 y material sin desenfoque, distorsión ni partículas.
- Una lámpara estable después de 13S revela la entrada sin iluminar todo el laberinto. Las dos lámparas parpadeantes originales se conservaron.
- Las tres cerraduras reproducen **Door_Open.wav**, ya incluido en Free Wood Door Pack, con sonido 3D desde cada puerta.
- El monstruo es **20 % más grande**: escala visual de 1.15 a 1.38. Su silueta se adapta a los marcos; se conservaron la cápsula y el perfil de navegación compatibles con el laberinto.
- La mordida mortal dura ahora **2 segundos**, por la última ampliación solicitada. Conserva la cercanía, el mismo segmento de animación, las sacudidas y el golpe brusco de cámara. Después aparece **HAS MUERTO**. Se mantienen los **50 puntos de daño** por golpe.

La configuración se encuentra en `Ajustes_Configuracion.txt`. Las comprobaciones de esta revisión se registran en `Ajustes_Validacion_PlayMode.txt` y las capturas 11–12 muestran las vistas de ambos portales. Las capturas 08–10 muestran el combate y la mordida con los ajustes actuales.

La revisión incluye 82 comprobaciones en Play Mode: levantarse sin emitir pasos, pequeñas correcciones físicas sin falso ruido, caminar y correr desde la misma distancia, navegación de las 143 celdas, cruces reales del jugador por 13E/13S, cruces reales del monstruo por las tres puertas, sonidos de apertura, mordida breve y recuperación de cámara y progreso. Los desplazamientos de preparación se aceleran recolocando al jugador; los cruces se hacen con CharacterController o NavMeshAgent y las muestras de pasos utilizan el mismo detector del juego.

La ampliación posterior de la mordida a 2 segundos pasó **13 comprobaciones específicas en Play Mode**, sin errores, con una duración observada de **2.001 segundos**. El registro está en `Mordida_Duracion_Validacion.txt`, con capturas `13_Mordida_2s_Inicio.png` y `14_Mordida_2s_Cerca.png`. Se verificaron la animación y las sacudidas durante el segundo adicional, el encuadre cercano, la pantalla de muerte y la reaparición conservando el inventario. El resto de ajustes conserva la validación anterior.

Los cambios están en el proyecto Unity; el ejecutable anterior corresponde a la compilación previa a Backrooms.
