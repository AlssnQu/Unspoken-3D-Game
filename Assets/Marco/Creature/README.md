# Criatura actual · MonsterPSX

La escena principal sigue `main 44daa8c`: el padre `Criatura` usa el hijo `MonsterPSX`, con su textura/material del equipo, y mantiene `Unspoken_Effigy` desactivado. La IA, NavMesh, escondites, culpa y audio pertenecen al padre. Respiración y roce siguen su posición mediante `CreatureThreatAudio`; no dependen del rig desactivado.

La raíz de navegación usa escala unitaria; la escala se compensa en los hijos para conservar el tamaño visible del modelo del equipo, que se apoya sobre el suelo navegable. La persecución busca la base de la cápsula del jugador, evitando que su altura impida encontrar una ruta. `CinematicSchoolAudioSetup.RebaseSchoolAndPlayer` adapta la escena actual y rehornea; revisar las precauciones sobre el enlace de azotea antes de repetirlo.

El integrador y la fuente Blender de abajo son herramientas históricas de la figura anterior. No ejecutar `CreatureDelivery.Integrate` sobre la entrega actual: volvería a insertar el visual antiguo. La integración actual conserva los recursos históricos, pero no los reactiva.

## Archivo: la figura de piedra · Unspoken

Modelo original inspirado en la referencia visual de Marco: efigie sin rostro ni brazos, cabeza inclinada, hombros erosionados, cintura estrecha y piernas largas. Piedra gris marfil con manchas, grietas y cavidades minerales; no utiliza modelos extraídos de otros videojuegos.

![Vista real del modelo y material en Unity](../../../Tools/Creature/Preview-Unity.png)

## Probar con el equipo

Unity **6000.3.23f1** → abrir `Assets/Scenes/Example.unity` → Play. La `Criatura` del equipo conserva su `CriaturaIA`, cápsula, dos puntos de recorrido y enlace con `NivelCulpa`. El hijo `Unspoken_Effigy` reemplaza únicamente su apariencia. La cápsula sigue colisionando pero su renderer está oculto.

Con culpa cero patrulla y mantiene distancia. Desde el primer recuerdo, reconoce al jugador mediante distancia, cono visual y paredes; lo persigue, investiga pasos y busca su última posición cuando pierde la visión. La culpa conserva los incrementos del equipo y aumenta la presión. El esprint con Shift es limitado; Ctrl reduce la postura y la distancia de detección. La linterna encendida facilita que la criatura te vea.

El ataque se anuncia durante 0.75 s, vuelve a comprobar alcance y cobertura, y aplica 35 de daño con protección temporal entre golpes. Tres impactos causan derrota; la pantalla permite reintentar o volver al menú. Hay cuatro interacciones con E junto a casilleros: agachan al jugador y apagan la luz. Si la criatura vio la entrada, el escondite queda comprometido. Son puntos de ocultación junto al mobiliario; no incluyen una animación de apertura o entrada al interior del casillero.

La navegación incluida se horneó con los colliders del colegio y sustituye la antigua marcha directa a través de paredes. La aparición detrás exige una ruta completa, espacio libre y que tanto origen como destino estén fuera de la vista del jugador. Durante el recuerdo del teléfono y las presentaciones iniciales se suspende el encuentro; las inspecciones de notas y mochila mantienen la vulnerabilidad prevista en el GDD.

**Azotea pendiente del equipo (#38):** el marcador de persecución final permanece inactivo hasta asignar una salida accesible. Colocar un collider de salida con `isTrigger`, añadir `CreatureEscapeExit`, vincularlo en `CreatureFinalChaseGate` y situar el gate sobre la ruta. El progreso mínimo predeterminado es culpa 3; debe ajustarse al número de recuerdos que coloque el equipo. El sistema comprueba una ruta completa antes de activarse. Esto prepara el enlace; no construye la azotea ni los dos finales narrativos del GDD.

- Animaciones de reposo y marcha en el FBX, esqueleto genérico de 10 huesos deformantes, sin root motion.
- El ritmo de la marcha responde al desplazamiento medido; los saltos de posición no se interpretan como pasos. La pausa respeta `Time.timeScale`.
- La respiración y el roce ya presentes en la mezcla siguen al torso. Se conservan sus clips, volumen, distancia y supresión durante recuerdos.
- FBX, texturas de 2048 px, material URP y prefab incluidos. **No hace falta instalar Blender, Python ni paquetes adicionales** para usar esta criatura.

## Edición y regeneración

El original editable y el generador están en `Tools/Creature/`. Para regenerar, usar Blender 4.5 LTS en segundo plano:

```text
blender --background --python Tools/Creature/build_creature.py
```

Después, en Unity: **Marco → Criatura → Integrar figura de piedra** para actualizar solo el modelo. Si cambia la distribución o los colliders del colegio, usar **Marco → Criatura → Integrar comportamiento en el colegio** y revisar sus coordenadas de patrulla y escondites antes de guardar. Este último reconstruye su propia ruta, UI y navegación; no usarlo después de configurar la azotea sin conservar y volver a conectar el gate final.

Pruebas de comportamiento: `LoQueCallaste.Editor.CreatureBehaviourReview.Run`. Pruebas de esprint con teclado simulado, agachado y contratos de interacción: `LoQueCallaste.Editor.CreatureInputReview.Run`. Ejecutar con Unity batch, sin `-quit`; cada revisión sale automáticamente. Los recintos y obstáculos de prueba se crean en Play y no se guardan en el colegio.

La prueba `LoQueCallaste.Editor.CreaturePlayReview.Run` comprueba en Play la patrulla, esqueleto animado, culpa, audio vinculado, teletransporte y pausa. La captura de revisión se guarda fuera de Assets en `output/Criatura/Effigy_Unity.png`. El FBX mantiene sus UV y pesos, y los mapas están horneados: el material no genera texturas durante el juego.

`Tools/Creature/validate_source.py` comprueba con Blender que las texturas estén empaquetadas, que las acciones sobrevivan al guardado, que los bucles cierren y que tobillo y punta mantengan su altura durante el apoyo. El ciclo usa una solución de dos huesos; el pie permanece plano en el apoyo y se eleva durante la recuperación.
