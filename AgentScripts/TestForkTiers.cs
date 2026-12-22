if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var p=g.Player;
if(!g.Paused || p.enabled)throw new System.Exception("Isolate the preview and disable player input");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var update=p.GetType().GetMethod("UpdateHandAnimation",flags);
var phase=p.GetType().GetField("_harvestAnimation",flags);
var fork=System.Array.Find(p.View.GetComponentsInChildren<UnityEngine.MeshFilter>(true),f=>f.name=="Field fork");
var mat=fork.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial;
if(!mat.shader.isSupported || UnityEditor.ShaderUtil.ShaderHasError(mat.shader) || mat.mainTexture==null)
    throw new System.Exception("Unsupported fork finish");
int saved=g.Data.harvesting,frames=0;
float span=0;
int max=SmokeYourHeartOut.GameManager.MaxLevel(SmokeYourHeartOut.UpgradeType.Harvesting);
try
{
    for(int i=1;i<=max;i++)
    {
        g.Data.harvesting=i;
        p.PlayHarvestAnimation();
        int id=0;
        for(int t=0;t<31;t++)
        {
            phase.SetValue(p,1-t/31f);
            update.Invoke(p,null);
            var mesh=fork.sharedMesh;
            if(!fork.gameObject.activeSelf || mesh.subMeshCount!=1)throw new System.Exception("Fork hidden");
            if(t==0)
            {
                id=mesh.GetInstanceID();
                if(mesh.bounds.size.x<=span)throw new System.Exception("No width upgrade");
                span=mesh.bounds.size.x;
                var tips=new System.Collections.Generic.HashSet<int>();
                foreach(var v in mesh.vertices)
                {
                    if(float.IsNaN(v.sqrMagnitude))throw new System.Exception("Invalid geometry");
                    if(v.y>.473f)tips.Add(UnityEngine.Mathf.RoundToInt(v.x*100));
                }
                // Check separate tip clusters in the last few millimetres of the head.
                int count=0;
                foreach(int x in tips)if(!tips.Contains(x-1))count++;
                if(count!=i+4)throw new System.Exception("Tier "+i+" has "+count+" tips");
            }
            if(id!=mesh.GetInstanceID())throw new System.Exception("Mesh rebuilt during sweep");
            frames++;
        }
    }
}
finally {g.Data.harvesting=saved;phase.SetValue(p,0f);update.Invoke(p,null);}
new {max,frames,span}
