using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    public static class CinematicSchoolAudioSetup
    {
        public static void RebaseSchool()
        {
            // Rebuild navigation from the updated school's colliders, preserving its player and map.
            CreatureEncounterSetup.Integrate();
            var presentation=Object.FindFirstObjectByType<ObjectMemoryPresentation>();
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Marco/Audio/fluorescentstart.wav");
            var sources=Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(s=>s.clip==clip).ToArray();
            if(!clip || sources.Length!=1)throw new InvalidOperationException("No se identifica una única fuente de fluorescente del equipo");
            var source=sources[0];source.spatialBlend=1;source.minDistance=.8f;source.maxDistance=12;
            source.dopplerLevel=0;source.rolloffMode=AudioRolloffMode.Logarithmic;
            var occlusion=source.GetComponent<SimpleAudioOcclusion>();if(!occlusion)occlusion=source.gameObject.AddComponent<SimpleAudioOcclusion>();
            occlusion.listener=presentation.view.transform;occlusion.obstacles=Physics.DefaultRaycastLayers & ~(1<<31);occlusion.blockedCutoff=1800;
            var mix=presentation.mix;var channels=mix.channels.ToList();var channel=channels.FirstOrDefault(c=>c!=null && c.source==source);
            if(channel==null){channel=new SchoolAudioDirector.Channel{source=source};channels.Add(channel);}
            channel.bus=SchoolAudioDirector.Bus.Ambience;channel.authoredVolume=.2f;channel.foregroundInCinematics=false;
            mix.channels=channels.ToArray();PrefabUtility.RecordPrefabInstancePropertyModifications(mix);EditorUtility.SetDirty(mix);
            EditorSceneManager.MarkSceneDirty(source.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
            Debug.Log("SCHOOL_FLUORESCENT_AUDIO_INTEGRATED positional=1 maxDistance=12 ambience=.2 occlusion=1800");
        }
    }
}
