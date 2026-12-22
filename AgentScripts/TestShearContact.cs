if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception();var g=SmokeYourHeartOut.GameManager.Instance;var d=g.Data;if(!g.Paused || g.Player.enabled || d.harvesting!=0 || d.bud>=g.HarvestCapacity)throw new System.Exception("Use paused starter preview at the front row");
var p=g.Player;var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;var tp=p.GetType();p.PlayHarvestAnimation();tp.GetField("_cutPending",flags).SetValue(p,true);
var leaves=UnityEngine.GameObject.Find("Snipped leaf tips").GetComponent<UnityEngine.ParticleSystem>();leaves.Clear();
int before=d.harvested;foreach(float v in new[]{.35f,.361f,.38f,.44f}){tp.GetField("_harvestAnimation",flags).SetValue(p,1-v);tp.GetMethod("UpdateHandAnimation",flags).Invoke(p,null);if(d.harvested!=before+(v<.36f?0:1))throw new System.Exception("Harvest timing "+v);}
if(leaves.particleCount!=7)throw new System.Exception("Clippings "+leaves.particleCount);leaves.Simulate(.09f,true,false,false);
new {before,d.harvested,leaves.particleCount}
