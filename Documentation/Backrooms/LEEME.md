# Backrooms

El nivel jugable se encuentra en `Assets/Scenes/Level_Main.unity`, bajo el objeto raíz `BackroomsLevel`. El acceso actual que conectaste es `CityLevel/Portals/Portal13E` ↔ `BackroomsLevel/05_Entrada_y_Portal/Portal13S`. Ambos muestran una vista limpia del destino, sin partículas, y una lámpara tenue después de 13S permite reconocer la entrada a Backrooms. Sus conexiones se conservaron.

## Recorrido

Laberinto fijo de 13 × 11 módulos de 4 metros: 52 × 44 metros, más un pasillo de cámara sellada de 16 metros. Tiene tres salas algo más amplias, 14 callejones y varios circuitos que evitan un único recorrido obligatorio. Mesas, taquillas, sillas y pequeños restos sirven como referencias. El suelo, el techo y el perímetro están cerrados y tienen colisión.

Se utilizan las mallas y texturas de `Assets/Imports/Asset/BackroomsLikeAsset`. Sus materiales originales dependían de un shader que no está disponible en el renderizador del proyecto; las conversiones están en `Assets/Generated/Backrooms`. Los imports originales no se modificaron.

## Luz e interacción

- **F:** encender/apagar la linterna existente. Dentro del nivel se limita su intensidad a 0.8 y alcance a 18 m para conservar las texturas y la oscuridad alrededor. Al salir recupera sus valores anteriores; no se enciende automáticamente.
- Hay **dos fluorescentes parpadeantes**, de alcance 5.2 m e intensidad máxima 0.55, y una lámpara estable junto a la entrada para reconocer el nivel desde el portal. El resto mantiene su oscuridad y las luminarias averiadas no emiten luz.
- Los materiales interiores no reciben luz ambiental ni reflejos del cielo. Las luces exteriores excluyen la capa `Backrooms`. La niebla interior es negra y se restaura la atmósfera de los otros niveles después de cada cámara, también en los portales.
- **E:** recoger las llaves. Se reutiliza el prefab de la llave del hospital, con tres identidades y colores independientes: carmesí, cobalto y ámbar. Están repartidas en distintas zonas del laberinto, sobre mesas.
- **E frente a cada puerta:** usar su llave correspondiente. Se consume una vez y la puerta permanece abierta. La llave del hospital no sirve para estas cerraduras.
- Hay **tres puertas seguidas** antes de la orbe. La orbe conserva la recogida normal con E y solo se libera al abrir las tres. No hay contador de llaves ni ruta luminosa en pantalla.
- La nave ahora exige **seis orbes**, una por zona. Se actualizaron el objetivo, la introducción y la pista del campamento.

La siguiente etapa ya integra un `MonsterMutant7` sensible a los pasos, con patrullaje cercano, ambiente de horror y mordida mortal en primera persona. Los detalles y ajustes se documentan en [Monstruo.md](Monstruo.md). Los resultados de ambientación descritos aquí corresponden a la fase previa y se complementan con `Monstruo_Validacion_PlayMode.txt`.

## Edición y evidencias

`Plano_Laberinto.svg` es un plano para revisar el diseño fuera del juego; muestra las posiciones de las llaves y las puertas. `Configuracion.txt` contiene coordenadas y ajustes. `Capturas` contiene vistas reales renderizadas en Play Mode y `Validacion_PlayMode.txt` registra las comprobaciones realizadas.

Se completaron **50 comprobaciones del nivel y puzzle** y **12 del acceso físico**, sin errores de ejecución en esas pruebas. Se verificaron las 143 celdas y sus 149 conexiones con una cápsula del tamaño del jugador, las tres cerraduras, la recogida final, el requisito de seis orbes y la restauración de la linterna. F y E en la primera llave, primera puerta y orbe final se pulsaron realmente. Los cruces finales se realizaron con `CharacterController.Move`, sus colisiones y triggers, en ambos sentidos; ese resultado está en `Validacion_Acceso_Fisico.txt`. El resto del recorrido del puzzle se verificó recolocando al jugador, sin simular una partida manual completa.

Las herramientas de creación están en `Assets/Editor/BackroomsLevelBuilder*.cs`. La creación es de una sola ejecución: se niega a reconstruir si el nivel ya existe para preservar las ediciones manuales. El prefab base de la ambientación está en `Assets/Generated/Backrooms/BackroomsLevel.prefab`; las conexiones y ediciones actuales se guardan en la escena principal, por lo que no debe instanciarse otra copia encima del nivel existente. Los últimos ajustes están en [Ajustes.md](Ajustes.md).

El ejecutable y ZIP anteriores corresponden a la versión previa a Backrooms. Estos cambios quedan guardados en el proyecto y requieren una nueva compilación para aparecer en el ejecutable.
