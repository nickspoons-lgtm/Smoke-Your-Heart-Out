using UnityEngine;

namespace SmokeYourHeartOut
{
    // One small reflection for the flat vehicle lane. Project with the capture
    // matrix so the image stays anchored between updates as the player walks.
    [DefaultExecutionOrder(200)]
    public sealed class LaneWater : MonoBehaviour
    {
        Material surface;
        Renderer[] ground;
        Camera mirror;
        RenderTexture pool;
        float next;
        bool showing;
        static readonly int Strength=Shader.PropertyToID("_ReflectionStrength");

        internal void Setup(Material path,params GameObject[] parts)
        {
            surface=path;
            ground=System.Array.ConvertAll(parts,p=>p.GetComponent<Renderer>());
        }

        void LateUpdate()
        {
            var eye=Camera.main;
            if(!eye || !surface)return;
            Vector3 pos=eye.transform.position;
            float range=Mathf.Max(Mathf.Abs(pos.x)-80,Mathf.Abs(pos.z+19.25f)-18.25f);
            float strength=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,26,range)))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.63f,Shader.GetGlobalFloat("_FarmRain")));
            if(strength<=0 || pos.y<.1f)
            {
                if(showing) surface.SetFloat(Strength,0);
                showing=false;
                return;
            }
            surface.SetFloat(Strength,strength);
            if(showing && Time.unscaledTime<next)return;
            if(!mirror)
            {
                var go=new GameObject("Rainwater reflections");
                go.transform.SetParent(transform,false);
                mirror=go.AddComponent<Camera>();
                mirror.enabled=false;
                mirror.clearFlags=CameraClearFlags.Skybox;
                mirror.nearClipPlane=.1f;
                mirror.farClipPlane=72;
                mirror.allowHDR=false;
                mirror.allowMSAA=false;
                mirror.useOcclusionCulling=false;
                pool=new RenderTexture(512,288,16,RenderTextureFormat.ARGB32)
                    {name="Barn puddles",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                mirror.targetTexture=pool;
            }
            mirror.cullingMask=eye.cullingMask;
            mirror.aspect=eye.aspect;
            mirror.fieldOfView=Mathf.Min(145f,eye.fieldOfView+12);
            Vector3 Reflect(Vector3 p)=>new(p.x,-p.y,p.z);
            mirror.transform.SetPositionAndRotation(Reflect(pos),
                Quaternion.LookRotation(Reflect(eye.transform.forward),-Reflect(eye.transform.up)));
            try
            {
                foreach(var r in ground)r.forceRenderingOff=true;
                mirror.Render();
            }
            finally { foreach(var r in ground)r.forceRenderingOff=false; }
            surface.SetTexture("_RainMirror",pool);
            surface.SetMatrix("_WaterVP",mirror.projectionMatrix*mirror.worldToCameraMatrix);
            next=Time.unscaledTime+.046f;
            showing=true;
        }

        void OnDisable()
        {
            if(surface) surface.SetFloat(Strength,0);
            showing=false;
        }
        void OnDestroy()
        {
            if(mirror) mirror.targetTexture=null;
            if(pool) {pool.Release();Destroy(pool);}
        }
    }
}
