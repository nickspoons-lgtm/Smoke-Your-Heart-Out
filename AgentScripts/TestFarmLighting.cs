if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if(scene.path!="Assets/Scenes/Main.unity")throw new System.Exception("Review in the Windows player scene");
var lights=System.Array.FindAll(UnityEngine.Object.FindObjectsByType<UnityEngine.Light>(UnityEngine.FindObjectsSortMode.None),
    l=>l.enabled && l.type==UnityEngine.LightType.Directional);
var sun=UnityEngine.RenderSettings.sun;
var fill=UnityEngine.GameObject.Find("Valley skylight").GetComponent<UnityEngine.Light>();
if(lights.Length!=2 || !System.Array.Exists(lights,l=>l==sun) || sun.shadows==UnityEngine.LightShadows.None ||
   !System.Array.Exists(lights,l=>l==fill) || fill.shadows!=UnityEngine.LightShadows.None ||
   fill.renderMode!=UnityEngine.LightRenderMode.ForcePixel)throw new System.Exception("Incorrect farm lighting");
var lane=UnityEngine.GameObject.Find("Front Lane").GetComponent<UnityEngine.Renderer>().sharedMaterial;
if(!lane.shader.isSupported || UnityEditor.ShaderUtil.ShaderHasError(lane.shader) || lane.GetFloat("_Earth")!=3)
    throw new System.Exception("Lane shader");
foreach(string map in new[]{"_MainTex","_BumpMap","_HeightMap","_OcclusionMap","_YardShade"})
    if(!lane.GetTexture(map))throw new System.Exception("Missing "+map);
new {scene.path,sun=sun.intensity,fill=fill.intensity,wetness=UnityEngine.Shader.GetGlobalFloat("_FarmRain")}
