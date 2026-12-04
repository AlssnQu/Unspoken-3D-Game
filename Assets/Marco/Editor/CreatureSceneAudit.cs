using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    public static class CreatureSceneAudit
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            var lines=new System.Collections.Generic.List<string>();
            var filters=Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
            var colliders=Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
            lines.Add("Meshes="+filters.Length+" missing="+filters.Count(m=>!m.sharedMesh));
            lines.Add("Colliders="+colliders.Length+" missingMesh="+colliders.OfType<MeshCollider>().Count(c=>!c.sharedMesh));
            var player=Object.FindFirstObjectByType<JugadorMovimiento>();
            var creature=Object.FindFirstObjectByType<CriaturaIA>();
            lines.Add("PLAYER pos="+player.transform.position.ToString("F3")+" scale="+player.transform.lossyScale);
            var cc=player.GetComponent<CharacterController>();lines.Add("PLAYER height="+cc.height+" radius="+cc.radius+" center="+cc.center);
            lines.Add("CREATURE pos="+creature.transform.position.ToString("F3"));
            foreach(var point in creature.puntosRecorrido)lines.Add("PATROL "+point.name+" "+point.position.ToString("F3"));
            foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t=>t.name.ToLowerInvariant().Contains("stair")||t.name.ToLowerInvariant().Contains("azotea")||t.name=="locker "||t.name.StartsWith("locker row")||t.name.StartsWith("wood floor")||t.name.StartsWith("hall ceiling")))
            {
                var r=t.GetComponent<Renderer>();var m=t.GetComponent<MeshFilter>();
                lines.Add("MAP "+t.name+" pos="+t.position.ToString("F3")+" scale="+t.lossyScale+" mesh="+(m&&m.sharedMesh?m.sharedMesh.name:"missing")+" bounds="+(r?r.bounds.ToString():"none"));
            }
            foreach(var pos in new[]{player.transform.position,creature.transform.position,new Vector3(-9.705f,1,-28.5f),new Vector3(15,1.5f,-5),new Vector3(22,1.5f,-5)})
            {
                var hits=Physics.RaycastAll(pos+Vector3.up*3,Vector3.down,12,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance);
                lines.Add("GROUND "+pos+" hits="+string.Join(";",hits.Take(8).Select(h=>h.collider.name+" "+h.point)));
            }
            lines.Add("NAV vertices="+NavMesh.CalculateTriangulation().vertices.Length);
            Directory.CreateDirectory("../output/Creature-AI");
            File.WriteAllLines("../output/Creature-AI/scene-audit.txt",lines);
            Debug.Log("CREATURE_SCENE_AUDIT_OK");
        }
    }
}
