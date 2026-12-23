using UnityEngine;

namespace SmokeYourHeartOut
{
    // Share one view-dependent scene capture across the fleet. Only the nearest visible
    // lens needs a fresh image, with the same 46 ms refresh limit as the puddles.
    [DefaultExecutionOrder(210)]
    public sealed class PickerOptics : MonoBehaviour
    {
        readonly System.Collections.Generic.List<Transform> eyes=new();
        Camera mirror;
        RenderTexture pool;
        Material lens;
        float next;
        public void Fit(Transform head)
        {
            if(!lens)lens=new Material(Resources.Load<Shader>("PickerLens"));
            var eye=Coachwork.PrimitivePart(head,PrimitiveType.Sphere,"Convex optic",new(0,0,.326f),new(.377f,.377f,.184f),lens);
            eyes.Add(eye);
        }
        void LateUpdate()
        {
            var view=Camera.main;
            if(!view || Time.unscaledTime<next)return;
            next=Time.unscaledTime+.046f;
            float best=225;Transform focus=null;
            foreach(var eye in eyes)
            {
                if(!eye)continue;
                var delta=view.transform.position-eye.position;
                if(delta.sqrMagnitude>best || Vector3.Dot(eye.forward,delta)<=0)continue;
                var uv=view.WorldToViewportPoint(eye.position);
                if(uv.z<0 || uv.x<-.05f || uv.x>1.05f || uv.y<-.05f || uv.y>1.05f)continue;
                best=delta.sqrMagnitude;focus=eye;
            }
            if(!focus)return;
            if(!mirror)
            {
                mirror=new GameObject("Orchard mirror").AddComponent<Camera>();
                mirror.transform.SetParent(transform,false);
                mirror.enabled=false;
                mirror.clearFlags=CameraClearFlags.Skybox;
                mirror.nearClipPlane=.09f;mirror.farClipPlane=72;
                mirror.allowMSAA=false;mirror.allowHDR=false;mirror.useOcclusionCulling=false;
                pool=new RenderTexture(256,256,16,RenderTextureFormat.ARGB32)
                    {name="Fleet reflections",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                mirror.targetTexture=pool;mirror.aspect=1;mirror.fieldOfView=98;
                lens.SetTexture("_RainMirror",pool);
            }
            mirror.cullingMask=view.cullingMask;
            mirror.transform.SetPositionAndRotation(focus.position+focus.forward*.12f,focus.rotation);
            mirror.Render();
            lens.SetMatrix("_MirrorView",mirror.worldToCameraMatrix);
        }
        void OnDestroy()
        {
            if(mirror)mirror.targetTexture=null;
            if(pool){pool.Release();Destroy(pool);}
            if(lens)Destroy(lens);
        }
    }
}
