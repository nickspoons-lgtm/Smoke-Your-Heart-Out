using UnityEngine;
using SmokeYourHeartOut;
using System.IO;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var load=typeof(SaveSystem).GetMethod("LoadFile",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
var source=new byte[5250000];
for(int i=0;i<source.Length/2;i++)source[i]=255;
var profile=new GameData{harvesting=8,reach=5,truck=4,personalSmoked=10000000,concentrate=2000,jetpack=4};
var original=new GameData{harvested=21000000,smoked=20990000,personalSmoked=10990000,tractor=6,combine=4,harvesting=4,reach=3,
    bud=5000,joints=2000,fleet=1,silo=6,siloBud=900,vibes=5600,harvestedField=System.Convert.ToBase64String(source),
    partners=new System.Collections.Generic.List<GameData.Partner>{new GameData.Partner{id="tester",profile=JsonUtility.ToJson(profile)}}};
original.loads[0]=100;
string path=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString()+".json");
string json=JsonUtility.ToJson(original);
try
{
    File.WriteAllText(path,json);
    var d=(GameData)load.Invoke(null,new object[]{path});
    var other=JsonUtility.FromJson<GameData>(d.partners[0].profile);
    if(File.ReadAllText(path+".42m.bak")!=json || File.ReadAllText(path)!=json)throw new System.Exception("Original save");
    if(d.smoked!=2099000 || d.harvested!=2100000 || d.personalSmoked!=1099000 || other.personalSmoked!=1000000 ||
        d.tractor!=6 || d.combine!=4 || d.reach!=3 || d.harvesting!=4 || d.vibes!=5600 || other.truck!=4 || other.reach!=5 || other.harvesting!=8)
        throw new System.Exception("Progress");
    if(d.smoked+d.bud+d.joints+d.loads[0]+d.siloBud+other.concentrate!=d.harvested)throw new System.Exception("Inventory conservation");
    int cuts=0;
    var bits=System.Convert.FromBase64String(d.harvestedField);
    foreach(byte b in bits)for(int i=0;i<8;i++)cuts+=(b>>i)&1;
    if(cuts!=d.harvested || bits.Length!=525000)throw new System.Exception("Plots "+cuts);
    File.WriteAllText(path,JsonUtility.ToJson(d));
    var next=(GameData)load.Invoke(null,new object[]{path});
    if(next.smoked!=d.smoked || next.harvestedField!=d.harvestedField || File.ReadAllText(path+".42m.bak")!=json)throw new System.Exception("Repeat conversion");
}
finally{File.Delete(path);File.Delete(path+".42m.bak");}
"Backup, field, personal progress, equipment and repeat load passed"
