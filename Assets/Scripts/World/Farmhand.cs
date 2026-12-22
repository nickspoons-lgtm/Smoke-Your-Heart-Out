using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed class Farmhand : MonoBehaviour
    {
        readonly Transform[] legs=new Transform[2],arms=new Transform[2];
        Vector3 last;
        float step;
        public static Transform Create(Transform parent,bool host)
        {
            var root=new GameObject(host?"Host":"Farmhand");
            root.transform.SetParent(parent,false);
            root.SetActive(false);
            var actor=root.AddComponent<Farmhand>();
            Color denim=new(.12f,.28f,.39f),boots=new(.26f,.13f,.07f),straw=new(.94f,.64f,.25f),
                skin=new(.72f,.43f,.25f),shirt=host?new(.7f,.18f,.055f):new(.08f,.5f,.36f);
            Transform Part(Transform t,string name,PrimitiveType type,Vector3 pos,Vector3 size,Color tint)
            {
                var part=GameObject.CreatePrimitive(type);
                Destroy(part.GetComponent<Collider>());
                part.name=name;
                part.transform.SetParent(t,false);
                part.transform.localPosition=pos;
                part.transform.localScale=size;
                part.GetComponent<Renderer>().sharedMaterial=FarmWorld.Mat(tint);
                return part.transform;
            }
            Transform body=root.transform;
            Part(body,"Work shirt",PrimitiveType.Capsule,new(0,1.14f,0),new(.51f,.36f,.37f),shirt);
            Part(body,"Overalls",PrimitiveType.Capsule,new(0,.99f,.018f),new(.52f,.28f,.39f),denim);
            Part(body,"Head",PrimitiveType.Sphere,new(0,1.62f,0),new(.396f,.458f,.384f),skin);
            Part(body,"Brim",PrimitiveType.Cylinder,new(0,1.766f,0),new(.77f,.022f,.77f),straw);
            Part(body,"Straw crown",PrimitiveType.Cylinder,new(0,1.84f,0),new(.456f,.091f,.456f),straw);
            Part(body,"Hat band",PrimitiveType.Cylinder,new(0,1.81f,0),new(.465f,.022f,.465f),boots);
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                Part(body,"Eye",PrimitiveType.Sphere,new(.077f*s,1.62f,.18f),new(.036f,.054f,.023f),Palette.Ink);
                Part(body,"Bib strap",PrimitiveType.Capsule,new(.146f*s,1.31f,.147f),new(.065f,.124f,.046f),denim);
                Part(body,"Stud",PrimitiveType.Sphere,new(.146f*s,1.242f,.171f),Vector3.one*.044f,straw);
                var leg=actor.legs[i]=new GameObject("Hip").transform;
                leg.SetParent(body,false);leg.localPosition=new(.132f*s,.884f,0);
                Part(leg,"Jeans",PrimitiveType.Capsule,new(0,-.36f,0),new(.225f,.408f,.221f),denim);
                Part(leg,"Work boot",PrimitiveType.Sphere,new(0,-.76f,.057f),new(.243f,.234f,.36f),boots);
                var arm=actor.arms[i]=new GameObject("Shoulder").transform;
                arm.SetParent(body,false);arm.localPosition=new(.29f*s,1.322f,0);
                Part(arm,"Sleeve",PrimitiveType.Capsule,new(0,-.165f,0),new(.19f,.25f,.194f),shirt);
                Part(arm,"Glove",PrimitiveType.Capsule,new(0,-.47f,.052f),new(.153f,.152f,.162f),straw);
            }
            return body;
        }
        void LateUpdate()
        {
            float speed=Vector3.Distance(last,transform.position);
            last=transform.position;
            step+=speed*3.2f;
            float stride=28*Mathf.Sin(step)*Mathf.Clamp01(speed/Mathf.Max(.001f,Time.unscaledDeltaTime*3));
            for(int i=0;i<2;i++)
            {
                legs[i].localRotation=Quaternion.Euler(stride,0,0);
                arms[i].localRotation=Quaternion.Euler(-stride-14,0,0);
                stride=-stride;
            }
        }
    }
}
