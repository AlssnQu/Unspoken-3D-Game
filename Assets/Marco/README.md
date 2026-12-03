# Audio y cinemáticas — Marco

## Cinemáticas: revisión local actual

Abrir `Assets/Marco/Scenes/ObjectCinematicsReview.unity` o `PhoneCinematicsReview.unity` en Unity 6000.3.23f1. En Play, 6–9 reproducen linterna, celular, notas y mochila; Retroceso omite, P cambia de escena y V activa las voces sintéticas opcionales. La presentación principal usa efectos y subtítulos. La demo está en `../output/integracion-marco/Cinemáticas/Windows/Unspoken-Cinematicas.exe`.

Los modelos actuales sustituyen la carcasa rectangular y las cápsulas de la revisión anterior por mallas guardadas en Assets: teléfono biselado de 7,8 × 15,9 × 0,9 cm, mochila redondeada de 30,5 × 38,5 × 15 cm y linterna torneada de unos 20 cm. La mochila añade bolsillo frontal, bolsillos laterales, ribetes, costuras, dientes y tirador de cremallera, correas, refuerzo inferior y una solapa que descubre el cuaderno.

`ReferenceHandsBuilder.AuthorGrip` resuelve y guarda poses de contacto para linterna y mochila. Las dos manos del celular usan `AuthorPhoneHold`: conserva la oposición original de los pulgares y flexiona los dedos sobre el eje local del rig, sin búsqueda de puntos ni giros laterales forzados. Las muñecas se orientan hacia los bordes para recoger los dedos detrás del aparato. `CinematicHandPose` interpola quince articulaciones en estas poses; las notas conservan su animación anterior. Las mangas se prolongan fuera de cámara y cubren el corte de la malla de muñeca. El rig original y su textura proceden del recurso CC0 documentado en `Cinematics/Hands/CREDITS.txt`.

`HeroFirstPerson.shader` aplica una iluminación suave y estable a piel, tela y superficies mates de los objetos en primera persona. Es un acabado dirigido para revisión, independiente de la intensidad de los focos del corredor; no es simulación de iluminación cutánea ni un material final aprobado. La vista utiliza la capa numérica 31 y plano cercano de 5 cm únicamente en las copias de revisión. La fotografía ficticia de la pantalla está en `Cinematics/RecuerdoEscolar-v2.png`, generada con la herramienta integrada imagegen; su prompt y procedencia están en `RecuerdoEscolar-v2-PROMPT.txt`.

El decorado sigue siendo un corredor de revisión separado del mapa definitivo. Se conserva el flujo del teléfono de Daya y el origen `Assets/Scenes/Example.unity` no se guarda. El acabado visual y el contacto de las manos requieren aprobación artística del equipo. Esta revisión permanece local hasta que Marco autorice publicarla.

Los apartados siguientes documentan las entregas de audio y las revisiones anteriores.

Base: Unity 6000.3.23f1, URP 17.3 e Input System 1.20 del equipo. La escena original `Assets/Scenes/SampleScene.unity` y la configuración del proyecto se conservan.

## Integración sobre el colegio actualizado

Base verificada en main 26e6c06, con el movimiento, linterna y raycast del equipo. Abrir `Assets/Marco/Scenes/SchoolAudioPreview.unity` y pulsar Play. WASD mueve, el ratón mira, Ctrl agacha, Espacio salta, F acciona la linterna y R reproduce o interrumpe el recuerdo de revisión.

La escena parte de `Assets/Scenes/Example.unity` e incluye su jugador. Los ecos cubren seis secciones del pasillo y el baño. Casilleros, puertas y murmullos tienen emisores localizados con pausas variables y filtrado por pared. Los pasos distinguen madera y baldosa, y los clics siguen el estado de la linterna. La batería del equipo alimenta el HUD mediante `TeamBatteryReadout`.

`MemoryAudioLink` conecta PlayableDirector con la mezcla, el fundido y la visibilidad del HUD. Conserva el estado de cada control y lo restaura al terminar, cancelar o desactivar el enlace. Si Timeline se reinicia durante el fundido de salida, mantiene el bloqueo y la captura original de estados hasta salir de la nueva reproducción.

La secuencia de cinco segundos permite revisar transición y sonido. Quedan pendientes las voces autorizadas, el teléfono, el disparador narrativo y la aprobación de la mezcla mediante escucha. La reverberación usa zonas esféricas y el filtrado aproxima la línea de visión.

### Reproducir la validación

Con Unity cerrado, ejecutar `-batchmode -nographics -projectPath RUTA -executeMethod LoQueCallaste.Editor.SchoolPreviewCheck.Run`, sin `-quit`. Genera la escena desde Example, entra en Play y termina con código 0 si pasan las comprobaciones. El registro de esta revisión contiene 71 comprobaciones, incluidas 20 repeticiones con una paleta incompleta. El conjunto anterior de 69 comprobaciones de audio también pasó.

`Marco > Audio > Compilar prueba del colegio para Windows` genera `../output/integracion-marco/Colegio-Windows/Unspoken-Audio.exe`. La compilación y el arranque se verificaron en Windows con Unity 6000.3.23f1. Durante las ejecuciones del editor aparece una excepción de `UnityEditor.Search.SearchDatabase` al indexar el proyecto. Las comprobaciones de Play terminan correctamente.

## Laboratorio de componentes

`AudioCinematicsLab.unity` conserva la geometría provisional para comprobar los componentes de forma aislada.

## Tarea #17: audio espacial y reverberación

Escena de comprobación: `Assets/Marco/Scenes/AudioCinematicsLab.unity`.

- `PositionalAudio`: configura AudioSource 3D, atenuación, distancia, Doppler desactivado y envío a reverb.
- `SpatialAudioProfile`: perfiles editables para efectos y pasos; admite un AudioMixerGroup del proyecto.
- `ReverbPasillo.prefab` y `ReverbBano.prefab`: presets y radios editables. Las zonas son esféricas; ajustar su alcance al mapa real.
- `AudioPlayer`: identificador en la raíz del jugador; no agrega un segundo AudioListener.
- `DemoPlayerController`: recorrido de prueba compatible con el Input System del equipo. No reemplaza el controlador definitivo.

Para generar el laboratorio: menú Marco → Crear escena de audio y cinemáticas. Este comando pide guardar la escena abierta y genera únicamente recursos en Assets/Marco; no cambia las escenas de compilación ni el sistema de controles del equipo.

Controles: WASD, ratón, F linterna, Esc liberar cursor y clic para volver; M abre ajustes de sonido. Los ambientes propios se combinan con pasos de baldosa y madera, metal, crujidos, bisagras, agua, clics y texturas de susurro de una paleta documentada de 24 archivos en Audio/Curated/CREDITS.md. La mezcla requiere revisión auditiva en el mapa final.

La geometría de AudioCinematicsLab es provisional. SchoolAudioPreview utiliza los recursos del colegio incluidos por el equipo.

## Flujo de entrega

El trabajo se prepara localmente sin publicar ramas ni modificar main. El líder crea la rama de cada tarea; después se sincroniza main, se traen las ramas asignadas, se aplican los commits correspondientes, se verifica en Unity y se abre el PR dirigido a AlssnQu. Solo entonces se mueve a In review.

## Verificación reproducible

En Unity cerrado, ejecutar el editor en batch con `-executeMethod LoQueCallaste.Editor.SpatialAudioSetup.VerifySpatialScene -quit` para revisar la configuración. Para comprobar reproducción y reverberación en Play: `-batchmode -nographics -executeMethod LoQueCallaste.Editor.AudioReviewBatch.Run` (sin `-quit`: el comprobador sale al terminar). Ambos requieren `-projectPath` a este proyecto.

Las pruebas escriben sus resultados fuera de Assets, en `../output/integracion-marco/verification`. La prueba automática comprueba reproducción y parámetros; la calidad perceptiva requiere escucha humana. `DemoSceneBuilder.Deliver` genera capturas, paquete y demostración Windows con gráficos disponibles.

## Revisión de diseño sonoro

Consultar DISENO_SONORO.md para la intención narrativa, paleta por espacio, pruebas de escucha y sincronización propuesta con el responsable de cinemáticas. `SpatialSoundEmitter` evita repetición inmediata, limita el radio y deja pausas entre texturas; `SetSuppressed(bool)` permite retirarlas durante un recuerdo. `SimpleAudioOcclusion` añade filtrado suave de agudos detrás de colliders mediante una máscara configurable; es una aproximación de línea de visión, no propagación acústica física.

`SoundDesignDelivery.Deliver` regenera el laboratorio, valida las muestras mono a 48 kHz, produce una maqueta estéreo de 36 segundos, exporta el paquete y compila Windows. La maqueta es ilustrativa: no graba el resultado 3D del motor. Los efectos incidentales no reemplazan los triggers narrativos ni el controlador de la criatura de otras tareas.

SchoolAudioDirector ofrece volumen general/ambiente/efectos/voces, impactos suaves y mezcla de recuerdo mediante BeginCinematic/EndCinematic. SurfaceFootsteps expone pasos por superficie y FlashlightSwitchAudio confirma cambios de linterna sin sustituir su lógica. Los puntos de enlace y los límites de la mezcla están en DISENO_SONORO.md.

La selección de texturas compara la grabación anterior por referencia: evita repetirla aunque aparezca duplicada en la paleta y omite entradas sin asignar. Si solo queda una grabación válida, permite reutilizarla como alternativa controlada.

## Paleta original y modo de escucha

`Audio/Original` contiene dos respiraciones, un roce de tela y una señal de llamada sin respuesta, sintetizados para Unspoken. Los WAV son mono PCM de 16 bits a 48 kHz. SOURCES.json conserva duración, picos, RMS y hashes. Se reproducen con `python Tools/Audio/generate_original_palette.py`, usando la biblioteca estándar de Python. Los importadores conservan sus picos originales entre -12 y -16 dBFS.

En SchoolAudioPreview, M muestra el panel de escucha. Con el panel visible, 1 alterna ambiente, 2 efectos, 3 recuerdos, 4 impactos suaves, 5 restaura la mezcla inicial y - / = ajustan el volumen general. B prueba respiración, V tela y N la señal telefónica. Las pruebas de criatura colocan la fuente a tres metros a la derecha y un metro por delante del oyente. El jugador sigue recorriendo el colegio mientras compara la mezcla. Durante un recuerdo se oculta el panel y se suspenden las audiciones.

`Prefabs/CreatureAudio.prefab` contiene dos emisores locales centrados y configurados como fuentes mono 3D. Para integrarlo, colocar el prefab como hijo del modelo de la criatura y llamar a `SpatialSoundEmitter.TryPlay()` sobre Respiración o Roce de tela desde el script de IA. `automatic` está desactivado. Se conserva el enfriamiento compartido de dos segundos, el radio audible y la supresión durante recuerdos. Al registrar estos emisores en otro escenario, añadirlos a `SchoolAudioDirector.textures` y sus fuentes a `channels`, con categoría Effects. La escena de revisión ya tiene esa conexión.

La revisión actual aprobó 71 comprobaciones, incluidas las muestras después de importarlas en Unity y el prefab sin referencias a objetos de la escena. El tono telefónico queda disponible para la llamada narrativa. El guion, las voces autorizadas y los eventos de IA requieren la integración de sus responsables. El balance perceptivo se aprueba escuchando el juego en auriculares y altavoces.

## Muestra de la mezcla del motor

`Review/Marco/SchoolAudioPreview.wav` permite escuchar la salida estéreo de Unity con posiciones de oyente guiadas. Se capturan pasos, ambiente, murmullo, sonidos de criatura, señal telefónica y la transición de revisión. El informe SchoolAudioPreview.json registra la versión del motor, duración, frecuencia de muestreo, pico y RMS.

La grabación usa [AudioRenderer.Render](https://docs.unity.cn/6000.3/Documentation/ScriptReference/AudioRenderer.Render.html). Para regenerarla con Unity cerrado, ejecutar `-batchmode -nographics -projectPath RUTA -executeMethod LoQueCallaste.Editor.SchoolAudioCaptureBatch.Run`. El proceso termina al completar la muestra. La captura recorre posiciones de escucha preparadas para revisar la acústica del escenario. Los disparadores y los desplazamientos finales de IA y teléfono requieren sus componentes del equipo.

La medición motivó un ajuste de cobertura ambiental. El pasillo mantiene su volumen estable hasta cuatro metros del emisor y el baño hasta 1,5 metros, con atenuación posterior. Los pasos se ajustaron a 0,55 de volumen de fuente. La prueba automática comprueba los nuevos radios y el render rechaza muestras vacías, valores no finitos, saturación y señales de revisión omitidas.

## Cuatro presentaciones de recuerdos en revisión local

Base sincronizada el 02/12/2026 con main 1d9a579. Abrir Assets/Marco/Scenes/ObjectCinematicsReview.unity en Unity 6000.3.23f1 y pulsar Play. Las teclas 6, 7, 8 y 9 prueban linterna, teléfono, notas y mochila. Retroceso termina la presentación. Las duraciones se ajustan para dejar terminar las dos líneas de voz y la animación de salida, con acercamiento suave, luz de inspección, bandas cinematográficas, texto y efectos de la paleta del proyecto. La mochila incluye apertura de solapa. Los modelos de revisión y las frases narrativas son provisionales, sujetos a aprobación del equipo. La presentación usa animación procedural y se puede disparar mediante PlayFlashlight, PlayPhone, PlayNotes y PlayBackpack.

PhoneCinematicsReview.unity y ObjectCinematicsReview.unity se generan desde Example.unity, donde el PR #44 del equipo ya integró FlashbackTelefono y la conexión del teléfono. PhoneCinematicBridge conserva el UnityEvent original de marcado de Daya y antepone una inspección visual cuya duración se ajusta a las voces. Al finalizar invoca el evento original, que reproduce el Timeline y el fundido del equipo. La inspección termina antes del fundido para mantener visible el teléfono. ObjectMemoryPresentation bloquea otras inspecciones durante el recuerdo y su regreso. La inspección se antepone al evento original sin cambiar los scripts TelefonoTrigger ni FlashbackTelefono del equipo. PhoneIntegrationReview.Run activa el método Interactuar del teléfono publicado por Daya, incluyendo el evento persistente del Inspector. Comprueba la inspección visible antes del fundido, el bloqueo de movimiento, el inicio posterior de Timeline, el fundido, la retirada del teléfono y la devolución de controles. La versión con diálogo sintético aprobó 17 comprobaciones en verification/phone-voiced-final.log.

Los cuatro objetos restauran el campo de visión y los controles anteriores al terminar, omitir o desactivar la presentación. La prueba ObjectCinematicsReview.Run aprobó 56 comprobaciones en Play en la revisión de manos y voces. Las capturas de cámara y registros quedan en ../output/integracion-marco/Cinemáticas y verification/four-cinematics-delivery.log. Unity sigue registrando la excepción interna de UnityEditor.Search al indexar. Los archivos de esta revisión se prepararon localmente y esperan la indicación de Marco para su publicación.

### Revisión de presentación y prueba local

La revisión visual añade coreografías por objeto, encuadres cercanos, luz de inspección y un giro de hoja que descubre el texto. La mochila tiene solapa animada y roce de cremallera. Los dos efectos paper_unfold y bag_zipper son síntesis procedural original reproducible mediante ObjectCinematicsSetup.CreateFoley. Los recursos y frases siguen siendo propuestas sujetas a aprobación del equipo. Incluye manos estilizadas articuladas y voces sintéticas de revisión en español. La interpretación vocal final y el guion quedan sujetos a aprobación del equipo.

ObjectCinematicsReview.Run comprueba las cuatro secuencias hasta su salida natural, las capturas con títulos y subtítulos, la recuperación de cámara y controles y la limpieza al desactivar. Las 56 comprobaciones de este conjunto y las 17 del flujo real del teléfono terminaron correctamente sobre main 1d9a579. Permanece la excepción interna del índice UnityEditor.Search durante el arranque del editor.

El menú Marco > Cinemáticas > Compilar demo local genera ../output/integracion-marco/Cinemáticas/Windows/Unspoken-Cinematicas.exe. En esa demo, 6/7/8/9 prueban los objetos y Retroceso omite una presentación. P alterna entre la revisión en el colegio y la escena de teléfono de Daya. En la escena de Daya, la interacción E o clic utiliza su raycast y su teléfono. Las teclas son controles de revisión. Los métodos públicos PlayFlashlight, PlayPhone, PlayNotes y PlayBackpack se pueden conectar a los eventos de interacción definitivos de los otros objetos.


### Pulido de materiales y ritmo narrativo

Esta versión incorpora mapas procedurales de detalle para papel, tela, metal y carcasa, con bordes envejecidos, trama de tejido y marcas discretas. La linterna tiene anillos de agarre, el teléfono incorpora ranuras de auricular y la mochila añade puntadas visibles. Los subtítulos presentan dos momentos por objeto y aparecen gradualmente. Las frases siguen siendo propuestas de guion para aprobación del equipo.

Los registros de la revisión actual están en verification/cinematics-materials-review.log y verification/daya-phone-main-polish.log. Las capturas están en ../output/integracion-marco/Cinemáticas/objeto-0.png hasta objeto-3.png. La demo conserva los controles 6–9, Retroceso y P. Al estar conectadas ambas copias a la escena principal actual, también se puede recorrer y probar la interacción normal del teléfono.

### Manos, voces y diálogo sintético

CinematicHandPose anima ocho articulaciones de los dedos por mano. La revisión actual utiliza manos con piel y mangas oscuras a partir del rig CC0 de para (OpenGameArt); consultar Cinematics/Hands/CREDITS.txt. La mano derecha sigue la hoja o la solapa según el objeto. El agarre es una animación de revisión y todavía requiere dirección artística.

Tools/Audio/GenerateCinematicVoices.ps1 genera diez líneas en español mediante las voces de Windows Microsoft Pablo y Microsoft Laura. Ocho corresponden a los dos momentos narrativos de cada objeto y dos al diálogo ficticio del recuerdo telefónico. Cinematics/Voices/SCRIPT.json identifica cada texto y voz. MEASUREMENTS.json contiene duración, pico, RMS y hash de cada WAV. La revisión de las diez muestras no encontró saturación. Todos los clips se importan como PCM mono de 16 bits a 48 kHz. Las voces son sintéticas y el guion es provisional para aprobación del equipo.

ObjectMemoryPresentation separa narración y efectos y adapta las salidas para que las líneas terminen sin superponerse. El recuerdo del teléfono usa una copia local de Timeline, VoicedPhoneMemory.playable, con la intervención del estudiante, una pausa y la respuesta del profesor. PhoneDialogueSubtitles muestra la transcripción y el hablante por encima del fundido. TelefonoTrigger y FlashbackTelefono mantienen el evento y la terminación del flujo original del equipo.

Registros actuales en verification/hands-voices-final.log y verification/phone-voiced-final.log. La demo Windows se actualizó con ambos escenarios y los recursos de esta versión. Su compilación quedó registrada en verification/hands-voices-build.log.

### Referencias visuales: revisión local del 3 de diciembre de 2026

Las dos escenas de revisión parten de Example.unity de main 1d9a579, conservando las referencias del teléfono del equipo. ReferenceCorridorSet construye un corredor independiente a 200 metros de altura para evaluar el encuadre: paredes verdes gastadas, baldosas, puertas y casilleros, luz fría y un acento rojo. Este decorado provisional no sustituye las zonas definitivas del colegio ni representa su integración final. Example.unity y los scripts originales de Daya no se guardan ni modifican mediante este generador.

ReferenceHandsBuilder adapta el rig de manos CC0; ReferencePhoneScreen añade una ilustración procedural de recuerdo en escala de grises y líneas de cristal roto al smartphone. No se copian fotografías de las referencias. ReferenceCinematicLook configura luz, niebla, viñeta y grano en las copias de revisión. Los objetos y el corredor siguen siendo modelos de revisión; no equivalen al acabado fotorrealista de los ejemplos aportados.

La escala no uniforme del jugador original se normaliza únicamente en este decorado para evitar deformación de objetos. Las voces sintéticas y frases mantienen su condición provisional. La calidad del agarre y de la mezcla requiere revisión visual y escucha del equipo antes de su integración definitiva. Ningún cambio de esta revisión se ha publicado en GitHub.

Verificación de esta revisión: 56 comprobaciones en reference-framing-review.log y 17 en reference-phone-integration.log (Play, salida 0). Se conserva el aviso de indexación UnityEditor.Search y advertencias de colliders con escala negativa del mapa fuente. Las pruebas no certifican calidad artística ni sustituyen la escucha humana. La compilación local se registra en reference-cinematics-build.log.


### Corrección del agarre y presentación sonora sin narración de Windows

La revisión actual calcula un eje de flexión por articulación de dedo, orienta las palmas hacia los bordes del objeto y conserva la pose del rig. Las mangas son mallas cónicas con normales exteriores y se prolongan fuera del encuadre. La mano no hereda ya el giro completo de la hoja ni de la solapa, lo que evita la torsión del brazo. Se redujo la longitud y el diámetro de la linterna y se alejaron teléfono, notas y mochila para conservar contexto visual. Los materiales de las paredes tienen variación suave en lugar de manchas de alto contraste. La escala del teléfono provisional del equipo se ajusta solo en el decorado de revisión.

El modo principal conserva efectos y subtítulos, con las voces sintéticas de Windows silenciadas por defecto. La tecla V permite escucharlas para revisión de guion. Esto no convierte esas voces en una interpretación humana: la voz final permanece pendiente de grabación o sustitución. El mismo ajuste controla narración y diálogo telefónico sin alterar la duración de Timeline, las transcripciones ni los eventos originales de Daya. La pista de teléfono opcional usa filtros de banda; no se presenta ese filtrado como una mejora de la interpretación.

paper_unfold_soft.wav y bag_zipper_soft.wav son nuevas síntesis procedurales originales, de 1.25 y 0.85 segundos, con ruido filtrado, envolventes suaves y pulsos irregulares. Sustituyen los efectos de hoja y cremallera de la revisión; se retiraron los crujidos de suelo que acompañaban a estos dos objetos. Se conserva la señal de llamada sin respuesta y los interruptores documentados en la paleta. La mezcla necesita escucha humana para su aprobación.

Registros de esta revisión: verification/cinematics-polish-final.log, cinematics-polish-phone.log y cinematics-polish-build.log. El primer conjunto comprueba además los ejes de flexión y el cambio de modo de voz. Las capturas objeto-0.png a objeto-3.png se obtienen del motor, no de una imagen de concepto. Los archivos siguen locales, sin commit ni publicación de esta revisión.

Resultado: 62 comprobaciones de cinemáticas y 19 del flujo telefónico aprobadas en Play, ambas ejecuciones con salida 0. Los dos efectos suaves no contienen muestras saturadas; mediciones y hashes en verification/cinematics-soft-foley-measurements.json. El editor conserva la excepción de UnityEditor.Search y advertencias de colliders del mapa fuente. Estos resultados verifican comportamiento y datos, no certifican la percepción sonora ni el acabado artístico.


Revisión específica del celular: ObjectCinematicsReview.RunPhone regenera ambas escenas y comprueba la secuencia del teléfono, modos de voz y recuperación de estados. La pose de entrega pasó 20 comprobaciones en verification/phone-hold-final.log (salida 0). Registro de compilación: verification/phone-hold-final-build.log. Captura fija: Cinemáticas/celular-agarre-suave-2026-12-03.png. La aprobación de anatomía, contacto y acabado visual corresponde a la revisión artística; las comprobaciones automáticas verifican datos y comportamiento.


### Señales de texto, apoyo de manos y encendido de linterna

TextRevealAudio reproduce una señal por título o frase nueva, al hacerse visible. No reproduce un sonido por cada carácter ni corta el foley: usa una fuente independiente en el bus de efectos. El mismo componente acompaña las dos intervenciones del recuerdo de Daya. Las señales se detienen al salir de la presentación y las voces sintéticas siguen siendo opcionales con V.

CinematicCueAssets.TextCue genera dos pulsos originales con una envolvente breve y suave: text_heading_soft (0,30 s) y text_phrase_soft (0,21 s), PCM mono a 48 kHz. No son grabaciones de actores ni efectos extraídos de otros videojuegos. TextCues-MEASUREMENTS.json conserva medidas y hashes. Su aprobación de mezcla requiere escucha del equipo.

El celular conserva la pose anatómica simple aprobada y añade 0,14 s de diferencia en el cierre de la mano derecha. La mochila usa AuthorSupportHold, sin el solver de contactos, con apoyo más bajo y lateral y un cierre derecho retrasado 0,20 s. Los pulgares conservan la oposición original del rig.

La linterna de inspección usa un foco de 28 m, ángulos interior/exterior de 22/38 grados y una entrada de 0,28 s sincronizada con el clic de encendido. Se orienta hacia el suelo de paso y usa luz blanca cálida para distinguirse del ambiente frío. Se conservan y restauran los estados de la luz de recorrido y de la linterna del jugador. La fuente de inspección prioriza claridad de iluminación sin sombras propias; el alcance y las sombras requieren ajuste al mapa definitivo. La linterna F del jugador se refuerza solo en las escenas de revisión, conservando el script y la batería originales del equipo. El suelo del corredor se separa en tramos de dos metros.

ObjectCinematicsReview.Run compara capturas del mismo encuadre con el foco encendido y apagado y verifica las señales de título y frases sin repetición. La captura apagada es una comprobación de iluminación. La calidad visual y sonora continúa sujeta a aprobación del equipo. Estas modificaciones permanecen locales.

Verificación de textos y foco: 85 comprobaciones en cinematic-polish-text-light.log y 21 del teléfono en cinematic-polish-phone-cues.log, ambas con salida 0. Compilación Windows correcta en cinematic-polish-text-light-build.log. Las capturas estables de esta revisión son linterna-alumbrado-textos-2026-12-03.png, celular-cierre-suave-2026-12-03.png y mochila-apoyo-2026-12-03.png, fuera de Assets en output/integracion-marco/Cinemáticas. Se mantiene la excepción conocida de indexación UnityEditor.Search durante el arranque; las comprobaciones de reproducción y la compilación terminaron correctamente.

