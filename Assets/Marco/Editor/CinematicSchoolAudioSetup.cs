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
        public static void RebaseSchoolAndPlayer(){RebaseSchool();PlayerFoleySetup.Integrate();}
        public static void RebaseSchool()
        {
            // Rebuild navigation from the updated school's colliders, preserving its player and map.
            CreatureEncounterSetup.Integrate();
            var ai=Object.FindFirstObjectByType<CriaturaIA>();
            var teamModel=ai.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="MonsterPSX");
            if(teamModel)
            {
                var renderers=teamModel.GetComponentsInChildren<Renderer>(true);
                if(renderers.Length>0 && UnityEngine.AI.NavMesh.SamplePosition(ai.transform.position,out var ground,2,UnityEngine.AI.NavMesh.AllAreas))
                {
                    var bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);
                    teamModel.position+=Vector3.up*(ground.position.y-bounds.min.y);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(teamModel);
                    var legacy=ai.GetComponentInChildren<CreatureVisualMotion>(true);
                    if(legacy){legacy.gameObject.SetActive(false);PrefabUtility.RecordPrefabInstancePropertyModifications(legacy.gameObject);}
                    teamModel.gameObject.SetActive(true);
                    Debug.Log("TEAM_CREATURE_INTEGRATED visible="+teamModel.name+" height="+bounds.size.y+" scale="+teamModel.lossyScale+" legacyInactive=true");
                }
            }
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
