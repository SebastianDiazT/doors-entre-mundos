# Presentaciones de primera llegada

El objeto `Presentaciones_Primera_Llegada` de `Assets/Scenes/Level_Main.unity` presenta cada zona una vez por partida. Los comentarios aparecen como pensamientos en primera persona mediante subtítulos. La presentación usa una cámara independiente, fundidos breves y un acercamiento continuo al objetivo; al terminar devuelve la vista original del personaje.

| Zona | Duración aproximada | Presentación |
| --- | --- | --- |
| Campamento | 8.4 s | Acercamiento al orbe inicial. Explica las seis fuentes de energía, recoger con E y explorar mediante los portales. |
| Hospital | 8.3 s | Presenta la orbe entre sus salas y sugiere explorar las puertas cerradas. |
| Rocks | 8.6 s | Muestra la estatua con su orbe y explica el parkour mediante portales y el peligro del guardián. |
| Desierto | 8.4 s | Señala el orbe de la villa y menciona rapidez, lanzas y anticipar una posible huida. |
| Ciudad | 8 s | Acercamiento al orbe del parque. Su energía inestable y su estela comunican posibles huidas repetidas, sin indicar un contador de capturas. |
| Backrooms | 7.2 s | Vistazo al pasillo contiguo al punto real de llegada, desde una posición cercana dentro de la celda (menos de 1.8 m del jugador). Recuerda F, agacharse y escuchar; no enfoca llaves, cerraduras ni orbe. |

Las tomas de las cinco orbes se configuraron comprobando el espacio del recorrido y la línea de visión. Las de Backrooms se orientan únicamente hacia una salida abierta de la celda actual, sin calcular una ruta hacia los objetivos. Esto funciona desde las entradas 13S y 14E.

**Espacio**, **Enter** o **Escape** permiten omitir la escena. El campamento aparece al iniciar el nivel jugable; las otras zonas reaccionan al evento de teletransporte y cuentan además con una comprobación de región. Entrar nuevamente a una zona, morir o reaparecer conserva el registro. Una nueva carga jugable de Level_Main inicia otra partida y vuelve a habilitar las presentaciones.

Durante la presentación, el tiempo de simulación se detiene y el jugador actual no recibe daño. Se bloquean la interacción, movimiento y mirada, se oculta su modelo y se pausan sus pasos; la ambientación continúa. Cámara, AudioListener, interfaz, renderizadores, controles y tiempo recuperan su estado previo al terminar, omitir o interrumpir el director. La protección termina con la escena.

El paisaje que el aterrizaje carga de forma aditiva no reproduce estas secuencias: el director exige que su escena sea la escena jugable activa. El antiguo aviso del orbe del campamento se deshabilitó porque su explicación ahora está dentro de esta presentación.

La introducción del escape del orbe del desierto y las huidas de la ciudad se conservan. Mirar sus objetivos desde la cámara de presentación no recoge las orbes ni adelanta sus desafíos.

`Configuracion.txt` registra las tomas y comentarios guardados. `Validacion_PlayMode.txt` contiene la verificación y `Capturas` incluye dos imágenes de cada presentación con los subtítulos reales. La prueba de omitir llama a la misma función usada por las teclas; no simula pulsaciones de teclado.

La revisión final completó **119 comprobaciones en Play Mode, sin errores**: inicio automático en el campamento, primeras llegadas mediante cruces físicos de los portales 1E, 2E, 11E, 12E y 13E, encuadres y línea de visión, protección de la vida, pausa del mundo, devolución de controles y cámara, un único AudioListener activo, inventario intacto, omisión, regreso por 14E, muerte y reaparición, nueva partida e interrupción del director. Se comprobó además la primera llegada a Backrooms desde el portal oculto; sus capturas finales corresponden a ese acceso. Las puertas de colores permanecen cerradas y las orbes del desierto y ciudad conservan intacto su desafío después de la presentación.

Los cambios están guardados en el proyecto Unity. El ejecutable anterior no se recompila con esta tarea.
