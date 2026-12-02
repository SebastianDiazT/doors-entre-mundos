# DOORS Entre mundos Sin retorno

Juego individual en primera persona desarrollado en Unity y C#. La misión empieza con un aterrizaje de emergencia. El jugador explora seis regiones conectadas por portales, recupera un orbe de cada región y usa los seis para reactivar la nave.

Proyecto académico de Desarrollo de Software para Juegos, semestre 2026-B, elaborado por Diaz Ticona, Sebastian, y Zuñiga Villacorta, Peter Sebastian.

## Cómo abrir y jugar

1. Agrega la carpeta raíz del repositorio a Unity Hub como proyecto existente. Usa **Unity 6000.4.0f1**, la versión de [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).
2. Espera la importación de recursos y la resolución de los paquetes. Conserva los archivos `.meta` junto a sus recursos para que las referencias de las escenas se mantengan.
3. Abre [PrincipalMenu.unity](Assets/Scenes/PrincipalMenu.unity) desde la ventana Project. Pulsa **Play** en el editor y luego **Jugar** en el menú del juego.

**Controles principales**. WASD y ratón para moverse y mirar, Espacio para saltar, Shift izquierdo para correr, Ctrl izquierdo para agacharse, E para interactuar, Q para abrir la mochila y F para encender o apagar la linterna.

## Organización del proyecto

| Ruta | Contenido |
| --- | --- |
| [Assets/Scenes](Assets/Scenes) | Menú, tutorial, cinemática de aterrizaje y escena principal de seis regiones. |
| [Assets/Scripts](Assets/Scripts) | Interacción, portales, inventario, progresión, navegación e IA. |
| [Assets/Editor](Assets/Editor) | Herramientas de construcción y validaciones de Play Mode. |
| [Assets/Generated](Assets/Generated) | Materiales, mallas de navegación y otros recursos de Unity referenciados por el proyecto. |
| [Packages](Packages) y [ProjectSettings](ProjectSettings) | Dependencias y configuración de Unity. |
| [Documentación de la entrega](Documentation/Entrega_Final) | Metodología de desarrollo del juego. |

## Evidencia de validación

- [Recorrido guiado hasta reunir los seis orbes](Documentation/Flujo_Completo/Primer_Recorrido_Hasta_Seis_Orbes.txt).
- [Comprobaciones de encuadre y puntos de interacción](Documentation/Flujo_Completo/Preparacion_PlayMode.txt).
- [Revisión de portales](Documentation/Portales/Validacion_PlayMode.txt) y [diseño de Backrooms](Documentation/Backrooms/LEEME.md).

## Recursos de terceros

Los recursos de terceros conservan las condiciones de sus respectivas licencias. Consulta las licencias de cada paquete antes de reutilizar o distribuir sus recursos. Las copias de edición de Blender del paquete Backrooms se conservan de forma local.
