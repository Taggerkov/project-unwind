using System.Collections.Generic;
using UnityEngine;
using Unwind.Sim;

namespace Unwind.Presentation
{
    /// <summary>Articulated plate fitted directly to the exported Redeemer skeleton.</summary>
    internal sealed class Reliquary : MonoBehaviour
    {
        readonly List<Mesh> _plates = new();
        ParticleSystem _impact;

        internal void Sparks(bool blocked)
        {
            if (!_impact) return;
            var main = _impact.main;
            main.startColor = blocked ? new Color(.52f,.85f,1) : new Color(1,.65f,.2f);
            _impact.Emit(blocked ? 9 : 19);
        }

        void PrepareImpact()
        {
            var obj = new GameObject("Impact");
            obj.transform.SetParent(transform,false);
            obj.transform.localPosition = new Vector3(0,1.22f,-.27f);
            _impact = obj.AddComponent<ParticleSystem>();
            _impact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _impact.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.09f,.23f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2,7);
            main.startSize = .032f;
            main.gravityModifier = 1.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = _impact.emission;
            emission.enabled = false;
            var shape = _impact.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .065f;
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("Vespers/Flame");
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .025f;
        }

        internal void Fit(int slot)
        {
            PrepareImpact();
            var bones = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            if (!bones.TryGetValue("Head",out var head)) return;
            var cloth = slot == 0 ? "Crimson" : "Cobalt";
            var plate = slot == 0 ? "Ivory" : "Steel";
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var finish = r.name switch {
                    "Alpha_Surface" => cloth, "Alpha_Joints" => "Mail",
                    "Shield" => plate, "Morning_Star" => "Steel", _ => "Brass"
                };
                var materials = r.sharedMaterials;
                for (int i=0;i<materials.Length;i++) materials[i]=Resources.Load<Material>("Vespers/"+finish);
                r.sharedMaterials = materials;
            }
            Plate(head,plate,1.08f,(-.045f,.105f),(.08f,.142f),(.187f,.14f),(.245f,.09f),(.28f,0));
            Plate(head,"Mail",1.09f,(.088f,.148f),(.13f,.148f));
            Plate(head,"Brass",1.10f,(.13f,.151f),(.15f,.154f),(.156f,.14f));
            Plate(head,cloth,1,(.228f,.08f),(.31f,.056f),(.42f,0));
            Plate(bones["Spine.002"],plate,.79f,(-.13f,.158f),(.035f,.206f),(.153f,.232f),(.22f,.13f));
            Plate(bones["Spine.002"],"Brass",.82f,(-.1f,.173f),(-.08f,.18f));
            Plate(bones["Hips"],cloth,.76f,(-.018f,.17f),(.19f,.221f),(.37f,.29f));
            Plate(bones["Hips"],"Brass",.78f,(.33f,.281f),(.355f,.292f));
            foreach (var side in new[]{".L",".R"})
            {
                Plate(bones["Arm"+side],plate,1,(-.093f,.07f),(.018f,.148f),(.127f,.134f),(.158f,.1f));
                Plate(bones["Arm"+side],"Brass",1,(.112f,.14f),(.133f,.139f));
                Plate(bones["Elbow"+side],plate,1,(.02f,.086f),(.19f,.065f),(.24f,.08f));
                Plate(bones["Knee"+side],plate,1,(0,.107f),(.12f,.1f),(.37f,.07f));
                Plate(bones["Knee"+side],"Brass",1,(.038f,.11f),(.06f,.11f));
            }
        }

        // Every ring is specified in metres along a bone's local Y axis.
        void Plate(Transform bone,string finish,float depth,params (float y,float radius)[] rings)
        {
            const int n=12;
            var vertices=new Vector3[(n+1)*rings.Length];
            var uv=new Vector2[vertices.Length];
            var faces=new List<int>();
            for(int j=0;j<rings.Length;j++)
            for(int i=0;i<=n;i++)
            {
                float a=i*2*Mathf.PI/n;
                int k=j*(n+1)+i;
                var (y,r)=rings[j];
                vertices[k]=new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r*depth);
                uv[k]=new Vector2(i/(float)n,j/(rings.Length-1f));
                if(i==n || j==0) continue;
                int b=k-n-1;
                faces.AddRange(new[]{b,k,k+1,b,k+1,b+1});
            }
            var mesh=new Mesh {name=finish,vertices=vertices,uv=uv,triangles=faces.ToArray()};
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            _plates.Add(mesh);
            var piece=new GameObject(finish,typeof(MeshFilter),typeof(MeshRenderer));
            piece.layer=bone.gameObject.layer;
            piece.transform.SetParent(bone,false);
            piece.transform.localScale=Vector3.one/Mathf.Abs(bone.lossyScale.y);
            piece.GetComponent<MeshFilter>().sharedMesh=mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterial=Resources.Load<Material>("Vespers/"+finish);
        }

        void OnDestroy()
        {
            foreach(var mesh in _plates) Destroy(mesh);
        }
    }
}
