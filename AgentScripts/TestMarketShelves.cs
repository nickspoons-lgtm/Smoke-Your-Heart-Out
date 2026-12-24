using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(g.Player.enabled || !g.Paused)throw new System.Exception("Pause isolated preview first");
var market=g.World.GetComponent<BackMarket>();
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var type=typeof(BackMarket);
var rows=(Transform[,])type.GetField("shelfRows",flags).GetValue(market);
var update=type.GetMethod("UpdateWall",flags);
try
{
    for(int rank=0;rank<=2;rank++)
    for(int pipe=0;pipe<=1;pipe++)
    {
        int expected=1+rank+2*pipe;
        var state=new GameData{marketOwned=true,marketTier=rank,pipeline=pipe};
        foreach(int amount in new[]{0,1,expected*210,expected*420})
        {
            state.marketStock=amount;
            state.marketDabs=expected*420-amount;
            update.Invoke(market,new object[]{state});
            for(int side=0;side<2;side++)
            for(int i=0;i<5;i++)
                if(rows[side,i].gameObject.activeSelf!=(i<expected))throw new System.Exception("Row "+i);
        }
    }
}
finally{update.Invoke(market,new object[]{g.Data});}
"PASS both shelf walls at all tiers and pipeline capacities"
