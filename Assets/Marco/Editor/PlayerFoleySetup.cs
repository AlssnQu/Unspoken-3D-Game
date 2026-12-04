using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    public static class PlayerFoleySetup
    {
        public static void Integrate()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            var player=Object.FindFirstObjectByType<JugadorMovimiento>();
            var presentation=Object.FindFirstObjectByType<ObjectMemoryPresentation>();
            var link=player.GetComponent<PlayerAudioLink>();if(!link)link=player.gameObject.AddComponent<PlayerAudioLink>();
            var light=player.GetComponentInChildren<Linterna>().GetComponent<Light>();
            AudioSource Source(Transform parent,string name,Vector3 position,float max)
            {
                var t=parent.Find(name);if(!t){t=new GameObject(name).transform;t.SetParent(parent,false);}t.localPosition=position;
                var s=t.GetComponent<AudioSource>();if(!s)s=t.gameObject.AddComponent<AudioSource>();PositionalAudio.Configure(s,.5f,max);return s;
            }
            AudioClip Clip(string name)
            {
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Marco/Audio/Curated/"+name+".wav");
                if(!clip)throw new InvalidOperationException("Falta audio acreditado: "+name);return clip;
            }
            var steps=Source(player.transform,"Pasos · jugador",new Vector3(0,-.8f,0),8);
            steps.minDistance=1.5f;
            var feet=steps.GetComponent<SurfaceFootsteps>();if(!feet)feet=steps.gameObject.AddComponent<SurfaceFootsteps>();
            feet.tileClips=Enumerable.Range(0,4).Select(i=>Clip("kenney_footstep_concrete_"+i.ToString("000"))).ToArray();
            feet.woodClips=Enumerable.Range(0,4).Select(i=>Clip("kenney_footstep_wood_"+i.ToString("000"))).ToArray();
            var clicks=Source(light.transform,"Clic · jugador",Vector3.zero,3);
            var click=clicks.GetComponent<FlashlightSwitchAudio>();if(!click)click=clicks.gameObject.AddComponent<FlashlightSwitchAudio>();
            click.switchOn=Clip("laleksic_switch_on");click.switchOff=Clip("laleksic_switch_off");
            link.controller=player.GetComponent<CharacterController>();link.flashlight=light;link.footsteps=feet;link.switchAudio=click;
            var mix=presentation.mix;var channels=mix.channels.ToList();
            void Route(AudioSource source,float gain)
            {
                var channel=channels.FirstOrDefault(c=>c!=null && c.source==source);
                if(channel==null){channel=new SchoolAudioDirector.Channel{source=source};channels.Add(channel);}
                channel.authoredVolume=gain;channel.bus=SchoolAudioDirector.Bus.Effects;channel.foregroundInCinematics=false;
            }
            Route(steps,.44f);Route(clicks,.18f);mix.channels=channels.ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(mix);
            presentation.controls=presentation.controls.Where(c=>c).Concat(new Behaviour[]{link}).Distinct().ToArray();
            var memory=presentation.teamPhoneDirector.GetComponent<MemoryAudioLink>();
            memory.controlsToSuspend=memory.controlsToSuspend.Where(c=>c).Concat(new Behaviour[]{link}).Distinct().ToArray();
            int marked=0;
            foreach(var collider in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                var size=collider.bounds.size;if(collider.isTrigger || size.x<2 || size.z<2 || size.y>1.2f)continue;
                string materials=string.Join(" ",collider.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.name.ToLowerInvariant()));
                bool tile=materials.Contains("tile")||materials.Contains("ceramic")||materials.Contains("baldosa");
                bool wood=materials.Contains("wood")||materials.Contains("parquet")||materials.Contains("madera")
                    ||collider.name.StartsWith("wood floor",StringComparison.OrdinalIgnoreCase);
                if(!tile && !wood)continue;
                var marker=collider.GetComponent<FootstepSurface>();if(!marker)marker=collider.gameObject.AddComponent<FootstepSurface>();
                marker.surface=tile?SchoolSurface.Tile:SchoolSurface.Wood;marked++;
            }
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
            Debug.Log("PLAYER_FOLEY_INTEGRATED surfaces="+marked+" sources=2");
        }
    }
}
