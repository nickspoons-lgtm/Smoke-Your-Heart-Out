using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var weather=g.GetComponent<DayNightWeather>();
var rain=(ParticleSystem)weather.GetType().GetField("_rain",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(weather);
var mat=rain.GetComponent<ParticleSystemRenderer>().sharedMaterial;
var roots=mat.GetVectorArray("_Roofs");
if(roots.Length!=7 || !mat.shader.isSupported)throw new System.Exception("Rain material");
var cam=new GameObject("Rain probe").AddComponent<Camera>();
var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
var rt=new RenderTexture(16,16,16);
var read=new Texture2D(16,16);
var active=RenderTexture.active;
int checkedRoofs=0;
try
{
    quad.GetComponent<Renderer>().sharedMaterial=mat;
    quad.layer=30;
    cam.enabled=false;cam.cullingMask=1<<30;
    cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.targetTexture=rt;
    cam.fieldOfView=10;
    System.Func<Vector3,float> test=pos=>{
        quad.transform.position=pos;cam.transform.position=pos-Vector3.forward*3;
        cam.Render();RenderTexture.active=rt;read.ReadPixels(new Rect(0,0,16,16),0,0);
        return read.GetPixel(8,8).r;
    };
    foreach(var roof in roots)
    {
        if(roof.z==0)continue;
        Vector3 center=new Vector3(roof.x,2,roof.y);
        if(test(center)>.01f || test(center+Vector3.right*(roof.z-.15f))>.01f ||
            test(center+Vector3.up*9)<.25f)throw new System.Exception("Rain at "+center);
        checkedRoofs++;
    }
    if(test(new Vector3(0,1,5))<.25f || test(new Vector3(-36,2,-14))<.25f)
        throw new System.Exception("Outdoor rain missing");
}
finally
{
    RenderTexture.active=active;cam.targetTexture=null;rt.Release();
    Object.Destroy(read);Object.Destroy(rt);Object.Destroy(quad);Object.Destroy(cam.gameObject);
}
checkedRoofs
