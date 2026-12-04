# La figura de piedra · Unspoken

Modelo original inspirado en la referencia visual de Marco: efigie sin rostro ni brazos, cabeza inclinada, hombros erosionados, cintura estrecha y piernas largas. Piedra gris marfil con manchas, grietas y cavidades minerales; no utiliza modelos extraídos de otros videojuegos.

![Vista real del modelo y material en Unity](../../../Tools/Creature/Preview-Unity.png)

## Probar con el equipo

Unity **6000.3.23f1** → abrir `Assets/Scenes/Example.unity` → Play. La `Criatura` del equipo conserva su `CriaturaIA`, cápsula, dos puntos de recorrido y enlace con `NivelCulpa`. El hijo `Unspoken_Effigy` reemplaza únicamente su apariencia. La cápsula sigue colisionando pero su renderer está oculto.

La criatura se detiene cerca del jugador y aparece detrás siguiendo las reglas existentes de la IA. Para observar la marcha, permanecer a más de 7.5 m al comienzo; la distancia y velocidad cambian con la culpa. No se han añadido ataques o cambios al equilibrio del equipo.

- Animaciones de reposo y marcha en el FBX, esqueleto genérico de 10 huesos deformantes, sin root motion.
- El ritmo de la marcha responde al desplazamiento medido; los saltos de posición no se interpretan como pasos. La pausa respeta `Time.timeScale`.
- La respiración y el roce ya presentes en la mezcla siguen al torso. Se conservan sus clips, volumen, distancia y supresión durante recuerdos.
- FBX, texturas de 2048 px, material URP y prefab incluidos. **No hace falta instalar Blender, Python ni paquetes adicionales** para usar esta criatura.

## Edición y regeneración

El original editable y el generador están en `Tools/Creature/`. Para regenerar, usar Blender 4.5 LTS en segundo plano:

```text
blender --background --python Tools/Creature/build_creature.py
```

Después, en Unity: **Marco → Criatura → Integrar figura de piedra**. El integrador sustituye su propio hijo visual y conserva los componentes del equipo. No regenera las cinemáticas ni el colegio.

La prueba `LoQueCallaste.Editor.CreaturePlayReview.Run` comprueba en Play la patrulla, esqueleto animado, culpa, audio vinculado, teletransporte y pausa. La captura de revisión se guarda fuera de Assets en `output/Criatura/Effigy_Unity.png`. El FBX mantiene sus UV y pesos, y los mapas están horneados: el material no genera texturas durante el juego.

`Tools/Creature/validate_source.py` comprueba con Blender que las texturas estén empaquetadas, que las acciones sobrevivan al guardado, que los bucles cierren y que tobillo y punta mantengan su altura durante el apoyo. El ciclo usa una solución de dos huesos; el pie permanece plano en el apoyo y se eleva durante la recuperación.
