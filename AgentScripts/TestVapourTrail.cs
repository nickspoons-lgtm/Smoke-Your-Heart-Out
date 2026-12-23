using UnityEngine;
using SmokeYourHeartOut;
using System.Reflection;

if(!SaveSystem.PreviewOnly) throw new System.Exception("Requires a preview farm");
var game = GameManager.Instance;
var player = game.Player;
if(!game.Paused || player.enabled) throw new System.Exception("Disable movement and pause first");
var type = player.GetType();
var flags = BindingFlags.NonPublic | BindingFlags.Instance;
var line = (LineRenderer)type.GetField("_tipSmoke",flags).GetValue(player);
var wisp = type.GetMethod("Wisp",flags);
float error = 0, span = 0, lag = 0;
var origin = player.View.position + player.View.forward * .4f;
type.GetField("_plumeActive",flags).SetValue(player,false);
// During a paused frame the older smoke should stay behind as the source moves.
foreach(float dx in new float[]{0,.05f,8,-8})
{
    var source = origin + Vector3.right * dx;
    wisp.Invoke(player,new object[]{source,1f,.248f});
    var root = line.transform.TransformPoint(line.GetPosition(0));
    var end = line.transform.TransformPoint(line.GetPosition(line.positionCount-1));
    error = Mathf.Max(error,Vector3.Distance(source,root));
    span = Mathf.Max(span,Vector3.Distance(end,root));
    if(dx==0) lag = end.x-root.x;
    else if(dx==.05f) lag -= end.x-root.x;
}
type.GetField("_plumeActive",flags).SetValue(player,false);
var rings = GameObject.Find("Pooled Smoke Vortices").GetComponent<ParticleSystemRenderer>();
var streams = new System.Collections.Generic.List<ParticleSystemVertexStream>();
rings.GetActiveVertexStreams(streams);
if(error>.0001f || span>.36f || Mathf.Abs(lag-.05f)>.002f)
    throw new System.Exception("Unexpected emitter anchor, trail span or drift");
if(!streams.Contains(ParticleSystemVertexStream.AgePercent) ||
   UnityEditor.ShaderUtil.ShaderHasError(Resources.Load<Shader>("SunsetVapour")))
    throw new System.Exception("Vapour shader or particle stream invalid");
new {error,span,lag,streams=string.Join(",",streams)}
