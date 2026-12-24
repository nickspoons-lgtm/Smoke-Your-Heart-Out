using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var old=Random.state;
var counts=new int[37];var totals=new int[3];
double chi=0;
try{
 Random.InitState(125793);
 for(int i=0;i<3700000;i++)counts[RouletteTable.DrawPocket()]++;
 for(int slot=0;slot<37;slot++){
   double gap=counts[slot]-100000;
   chi+=gap*gap/100000;
   totals[RouletteTable.ColorIndex(slot)]+=counts[slot];
 }
 if(chi>85)throw new System.Exception("Check pocket spread "+chi);
}finally{Random.state=old;}
(totals[0],totals[1],totals[2],chi)
