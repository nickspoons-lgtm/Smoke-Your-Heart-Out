using UnityEngine;

namespace SmokeYourHeartOut
{
    // Static, single-channel contact mask for the yard. Project the existing
    // collision shapes once, never the million crop positions or moving tractor.
    public sealed class YardShade : MonoBehaviour
    {
        const int Density=12, Width=1920, Height=480;
        Texture2D mask;

        public void Bake(Material lane,Material dirt)
        {
            var data=new byte[Width*Height];
            foreach(var collider in GetComponentsInChildren<Collider>())
            {
                if(collider.GetComponent<OrchardTruck>()) continue;
                var b=collider.bounds;
                if (!collider.enabled || collider.isTrigger || b.min.y>.31f || b.max.y<.29f ||
                    b.min.z>=-.4f || b.max.z< -37 || b.min.x>=78 || b.max.x<=-78) continue;
                var box=collider as BoxCollider;
                var cap=collider as CapsuleCollider;
                if(!box && !cap) continue;
                var tr=collider.transform;
                var scale=tr.lossyScale;
                Vector2 half=box?new(box.size.x*scale.x*.5f,box.size.z*scale.z*.5f):
                    Vector2.one*cap.radius*Mathf.Max(scale.x,scale.z);
                float spread=Mathf.Clamp(.29f+b.size.y*.092f,.36f,1.27f);
                int left=Mathf.Max(0,Mathf.FloorToInt((80+b.min.x-spread)*Density));
                int right=Mathf.Min(Width,Mathf.CeilToInt((80+b.max.x+spread)*Density));
                int bottom=Mathf.Max(0,Mathf.FloorToInt((39+b.min.z-spread)*Density));
                int top=Mathf.Min(Height,Mathf.CeilToInt((39+b.max.z+spread)*Density));
                Vector3 axis=tr.right;
                for(int j=bottom;j<top;j++)
                for(int i=left;i<right;i++)
                {
                    float x=(i+.5f)/Density-80-b.center.x, z=(j+.5f)/Density-39-b.center.z;
                    float dx=Mathf.Abs(axis.x*x+axis.z*z)-half.x;
                    float dz=Mathf.Abs(axis.x*z-axis.z*x)-half.y;
                    float d=cap ? Mathf.Sqrt(x*x+z*z)-half.x : Mathf.Max(dx,dz);
                    float strength=Mathf.Clamp01((spread-d)/(spread+.27f));
                    int n=j*Width+i;
                    data[n]=(byte)Mathf.Max(data[n],Mathf.RoundToInt(strength*strength*255));
                }
            }
            // R stores contact darkening. G feathers the lawn under the flower beds.
            var pixels=new byte[data.Length*2];
            for(int i=0;i<data.Length;i++) pixels[2*i]=data[i];
            GetComponent<YardFlowers>()?.Shade(pixels,Width,Height,Density);
            mask=new Texture2D(Width,Height,TextureFormat.RG16,true,true){
                name="Yard contact",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            mask.SetPixelData(pixels,0);
            mask.Apply(true,true);
            foreach(var mat in new[]{lane,dirt}) mat.SetTexture("_YardShade",mask);
        }

        void OnDestroy()
        {
            if(mask) Destroy(mask);
        }
    }
}
