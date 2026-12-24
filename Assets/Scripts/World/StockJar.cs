using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        readonly List<StockJar> settling=new();

        // Full jars retain their normal LOD chain. Only a partial or moving jar
        // needs a draw with per-piece data. A jar is a fraction of shelf capacity.
        sealed class StockJar
        {
            static readonly int Packing=Shader.PropertyToID("_Packing");
            readonly Transform full;
            readonly Mesh mesh;
            readonly Material finish;
            readonly Vector3 scale;
            readonly Quaternion rotation;
            readonly int pieces;
            MeshRenderer partialJar;
            MaterialPropertyBlock properties;
            int count=-1,lastGrade=-1;
            Renderer[] surfaces;
            public void Shade(int grade)
            {
                if(grade==lastGrade)return;
                lastGrade=grade;
                properties??=new MaterialPropertyBlock();
                properties.SetColor("_StrainInk",StrainLot.Color(grade));
                surfaces??=full.GetComponentsInChildren<Renderer>(true);
                var ink=new MaterialPropertyBlock();
                ink.SetColor("_StrainInk",StrainLot.Color(grade));
                foreach(var renderer in surfaces)renderer.SetPropertyBlock(ink);
                if(partialJar)partialJar.SetPropertyBlock(properties);
            }
            float finishAt;
            bool pending;

            public StockJar(Transform full,Mesh mesh,Material finish,Vector3 scale,Quaternion rotation,int pieces)
            {
                this.full=full;
                this.mesh=mesh;
                this.finish=finish;
                this.scale=scale;
                this.rotation=rotation;
                this.pieces=pieces;
            }

            public void Set(int units,int capacity,List<StockJar> queue,int grade=0)
            {
                Shade(grade);
                int next=(Mathf.Clamp(units,0,capacity)*pieces+capacity-1)/capacity;
                if(count==next)return;
                int old=count;
                count=next;
                bool animate=old>=0 && next>old && full.parent.gameObject.activeInHierarchy &&
                    (GameManager.Instance.Player.transform.position-full.position).sqrMagnitude<225;
                if(count==0 || count==pieces && !animate)
                {
                    ShowResting();
                    return;
                }
                if(!partialJar)
                {
                    var part=FarmCraft.Mount(full.parent,mesh,finish,full.localPosition);
                    part.name="Loose stock";
                    part.localScale=scale;
                    part.localRotation=rotation;
                    partialJar=part.GetComponent<MeshRenderer>();
                    properties??=new MaterialPropertyBlock();
                }
                full.gameObject.SetActive(false);
                partialJar.enabled=true;
                properties.SetVector(Packing,new Vector4(count,animate?old:count,Time.time,1));
                partialJar.SetPropertyBlock(properties);
                if(count==pieces)
                {
                    finishAt=Time.time+.57f;
                    if(!pending){pending=true;queue.Add(this);}
                }
            }

            void ShowResting()
            {
                if(partialJar)partialJar.enabled=false;
                full.gameObject.SetActive(count==pieces);
            }

            public bool Finished()
            {
                if(count==pieces && Time.time<finishAt)return false;
                if(count==pieces)ShowResting();
                pending=false;
                return true;
            }
        }

        void FinishPacking()
        {
            for(int i=settling.Count-1;i>=0;i--)
                if(settling[i].Finished())settling.RemoveAt(i);
        }
    }
}
