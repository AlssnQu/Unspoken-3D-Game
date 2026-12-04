# Ejecutar audio y cinemáticas en el equipo

La entrega de criatura añade una efigie de piedra animada en `Example`, vinculada a la IA y culpa existentes. Incluye FBX y mapas horneados; los compañeros no necesitan Blender para usarla. Ver detalles en [Criatura de piedra](Creature/README.md).

Usar Unity **6000.3.23f1**. Abrir la carpeta del repositorio que contiene `Assets`, `Packages` y `ProjectSettings`. Unity instalará las dependencias declaradas por el equipo. Los modelos, texturas, WAV y archivos `.meta` de esta entrega están incluidos: no es necesario ejecutar el generador de voces ni instalar complementos de audio para probarla.

## Mientras el PR está en revisión

Con los cambios propios guardados, traer la rama asignada a Marco:

```bash
git fetch origin
git checkout feat-configurar-el-sistema-de-audio-espacial-3d-y-reverb-en-zonas
git pull --ff-only origin feat-configurar-el-sistema-de-audio-espacial-3d-y-reverb-en-zonas
```

Después de que AlssnQu fusione el PR, bastará sincronizar `main` siguiendo el flujo del equipo.

## Probar en el juego principal

Abrir `Assets/Scenes/MainMenu.unity` y ejecutar Play, o abrir directamente `Assets/Scenes/Example.unity`.

- La primera activación de la linterna con **F** reproduce su presentación. Al terminar, conserva el estado encendido y devuelve los controles. Los siguientes encendidos no repiten la cinemática.
- Interactuar con el **teléfono que colocó Daya**, usando E o clic y el raycast existente, inicia la inspección del celular. Después invoca el evento original del equipo y reproduce el recuerdo con su fundido, subtítulos y señales de texto. Al terminar, el teléfono se retira y regresa el movimiento.
- La finalización del recuerdo conserva el enlace del equipo con `NivelCulpa`: incrementa la culpa, la agresividad de la criatura y el volumen/tono del tormento. La inspección previa del objeto no incrementa la culpa.
- Las cuatro presentaciones también se pueden probar en Play desde **Marco > Cinemáticas > Probar en Play**. Esta opción es del editor; no añade teclas de laboratorio ni instrucciones de depuración al juego publicado.

La cinemática conserva los estados anteriores de cámara, HUD, movimiento, mezcla y luces. Los objetos siguen una referencia de cámara independiente de la escala del jugador para evitar deformar las manos.

El pulido de continuidad añade movimiento respiratorio suave con dos ritmos, colas de foley superpuestas y envolventes de entrada/salida sin cambiar los agarres. El fundido usa una curva suave. Al pausar el juego también se detienen el Timeline, el motivo de transición y la evolución de la mezcla; el subtítulo permanece visible y reanudar no repite su señal sonora. Las voces sintéticas siguen silenciadas por defecto.

Integrado con el colegio de `main fc936a9`: se conservan las correcciones de paredes/puerta, la nueva altura del jugador, salida y fluorescente. Su sonido utiliza la categoría Ambiente, alcance 3D de 12 m y filtrado por paredes; cede volumen durante las inspecciones. La navegación se ha vuelto a hornear con los colliders actuales. `CinematicSchoolAudioSetup.RebaseSchool` permite repetir esta adaptación, con las mismas precauciones sobre rutas propias indicadas en `Creature/README.md`.

Los pasos y clics de linterna están conectados al jugador de Example mediante `PlayerAudioLink`. Caminar, agacharse y esprintar tienen distinta intensidad y cadencia; el límite temporal evita ráfagas y los clips conservan sus colas. Hay 42 superficies marcadas: el material explícito de baldosa tiene prioridad y los prefabs llamados `wood floor` se identifican como madera cuando no tienen ese material. Donde no hay marcador se usa baldosa. Los dos canales respetan Efectos, volumen general e impactos suaves, y el enlace se suspende durante inspecciones y recuerdos. `PlayerFoleySetup.Integrate` repite únicamente esta conexión, sin reconstruir cinemáticas o navegación.

Sincronización posterior con `main 44daa8c` (paredes exteriores y MonsterPSX): `Criatura` conserva el modelo hijo nuevo con su material/textura y `Unspoken_Effigy` desactivado. La respiración y el roce siguen ahora a la IA mediante `CreatureThreatAudio`, sin depender del rig inactivo. Para la navegación se usa raíz a escala unitaria, compensando la escala de los hijos para conservar su tamaño visible; se apoya el modelo en el suelo navegable. El tamaño visual de MonsterPSX sigue siendo el de main, aproximadamente 3,95 m de alto. Revisar sus medidas con el equipo de arte al completar las puertas/geometría definitiva del colegio.

`CinematicSchoolAudioSetup.RebaseSchoolAndPlayer` adapta navegación, MonsterPSX, fluorescente y enlace de pasos al colegio actual, reconstruyendo solamente rutas/HUD propios; conserva las precauciones sobre el gate final indicadas en Creature/README.md. No usar el integrador histórico de la figura de piedra para la entrega actual: es una herramienta de archivo que sustituye su hijo visual anterior.

La oclusión usa tres trayectorias cercanas y una transición perceptual suave: un borde de puerta puede amortiguar parcialmente el sonido. Ignora triggers y la parte cercana de la luminaria que contiene el emisor; no simula propagación acústica completa. Entre frases de inspección hay un breve desvanecimiento de subtítulo, manteniendo sus tiempos y señales de texto.

## Notas y mochila

Las presentaciones están listas y se pueden ejecutar desde el menú anterior o las escenas de revisión. Su colocación narrativa definitiva en el colegio corresponde a los objetos que prepare el equipo; esta entrega no inventa ubicaciones nuevas en el mapa.

Para conectar un objeto definitivo: poner collider y la etiqueta `Interactable` que usa el raycast del equipo, agregar `CinematicPropTrigger` en el mismo GameObject que recibe `Interactuar`, asignar la presentación de la escena y usar `shotIndex = 2` para notas o `3` para mochila. También están disponibles los métodos públicos `PlayNotes()` y `PlayBackpack()` para eventos.

## Escenas de revisión

Las inspecciones tienen entrada y salida de aceleración suave. La mochila se levanta más despacio y oscila menos que las notas; ambos objetos cierran su detalle al bajar, con un sonido discreto. Los sonidos cercanos de los objetos y los textos mantienen presencia durante el recuerdo y siguen respetando volumen general, efectos e impactos suaves.

Si un menú pausa el juego con `Time.timeScale = 0`, la inspección congela sus fuentes de audio y su pose; al reanudar continúa desde el mismo punto. Cancelar o desactivar la presentación detiene sus sonidos y restaura los controles anteriores.

`Assets/Marco/Scenes/ObjectCinematicsReview.unity` y `PhoneCinematicsReview.unity` conservan el decorado aislado para revisar encuadres y sonidos. Allí, **6/7/8/9** seleccionan objeto, Retroceso omite, P cambia de escena y V activa las voces sintéticas de referencia.

El guion y las voces sintéticas son provisionales; están silenciadas por defecto. Los sonidos de título y frase permanecen activos y respetan el volumen de efectos. Los créditos del rig están en `Cinematics/Hands/CREDITS.txt` y los de audio en `Audio/Curated/CREDITS.md`. La fotografía ficticia y su prompt están en `Cinematics/RecuerdoEscolar-v2*`.

## Compilar y comprobar

**Marco > Cinemáticas > Compilar juego del equipo** compila las escenas habilitadas en Build Settings a `Builds/Unspoken-Windows/Unspoken.exe`. No cambia la lista de escenas del equipo. La compilación de revisión separada sale en `Builds/RevisionCinematicas`.

Las salidas `Builds`, `Library`, `Temp` y `Logs` no se deben subir. El código, los recursos y sus `.meta` son la entrega compartida.

Con el editor cerrado, se pueden ejecutar por línea de comandos:

- `LoQueCallaste.Editor.ObjectCinematicsReview.RunIntegrated`: las cuatro presentaciones sobre `Example` real.
- `LoQueCallaste.Editor.ObjectCinematicsReview.RunExistingIntegrated`: verifica las cuatro presentaciones de la escena ya integrada, sin reconstruir su jerarquía; usar después de resolver una fusión de Example.
- `LoQueCallaste.Editor.ObjectCinematicsReview.RunPhoneIntegrated`: solo el teléfono en Example, incluyendo contacto de pulgares y dedos detrás de la carcasa.
- `LoQueCallaste.Editor.PhoneIntegrationReview.RunIntegrated`: interacción, recuerdo y devolución de control del teléfono.
- `LoQueCallaste.Editor.MainGameplayCinematicsReview.Run`: dependencias y primera activación de linterna; contratos de notas y mochila.
- `LoQueCallaste.Editor.CinematicPolishReview.Run`: pausa/reanudación del audio, cancelación y niveles de efectos cercanos en Example.
- `LoQueCallaste.Editor.CinematicPolishReview.RunExistingIntegrated`: comprueba el pulido sobre la escena existente sin reconstruirla; usar para la entrega compartida.
- `LoQueCallaste.Editor.CinematicContinuityReview.Run`: envolventes de audio, pausa del Timeline/fundido/subtítulos, señal de texto única y conservación de culpa al reanudar. No guarda cambios de escena.
- `LoQueCallaste.Editor.SpatialPresentationPolishReview.Run`: perfiles de pasos, límite de cadencia, oclusión completa/parcial, restauración de filtro y transición de subtítulos, usando objetos temporales en Play.

Usar `-batchmode -projectPath RUTA -executeMethod MÉTODO -logFile RUTA_LOG`, sin `-quit`: estas comprobaciones terminan el proceso al finalizar. Las capturas y el manifiesto de dependencias se guardan dentro de `Builds/Verification`.

La integración utiliza una copia del Timeline del equipo, conservando sus pistas y enlaces, para añadir el diálogo opcional. El Timeline original y los scripts `TelefonoTrigger`, `FlashbackTelefono` y `Linterna` permanecen sin modificar. La entrega de comportamiento de criatura amplía `JugadorMovimiento` con Shift limitado y agachado con pies fijos y comprobación de techo. No cambia el punto inicial, escala ni FOV del jugador. La criatura se sitúa ahora sobre el corredor navegable; sus antiguos puntos de patrulla se conservan, con nuevas anclas vinculadas dentro del colegio.

## Encuentro con la criatura

Ver `Creature/README.md` para reglas y enlace pendiente de azotea #38. Abrir Example: con culpa cero hay acecho; terminar el teléfono de Daya incrementa culpa una sola vez y permite persecución. Romper visión, apagar la linterna y usar E junto a los casilleros ayuda a ocultarse. Shift consume resistencia y Ctrl alterna postura. Un escondite observado no evita la detección.

Los sonidos de pasos y aviso de ataque utilizan los recursos acreditados ya incluidos y las categorías de volumen existentes. La navegación está guardada en `Creature/Navigation/SchoolCreatureNav.asset`; no hace falta instalar complementos para ejecutarla. Tras cambios del colegio debe volver a hornearse con sus colliders definitivos. En este equipo hay modelos `.blend` del colegio sin malla importada; es una limitación previa del mapa, independiente del FBX de la criatura.

La comparación histórica del mapa utiliza una escena temporal obtenida con `git show 44c5de9:Assets/Scenes/Example.unity > Assets/Marco/Scenes/TeamBaselineValidation.unity` en Git Bash. Después se ejecuta `MainScenePreservationReview.Run` en modo batch y se retiran esa escena temporal y su `.meta`; no forman parte del juego ni de la entrega.
