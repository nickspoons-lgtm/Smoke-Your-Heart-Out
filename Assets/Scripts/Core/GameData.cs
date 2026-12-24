using System;

namespace SmokeYourHeartOut
{
    // Only premium plants need tags. Untagged inventory, including older saves, is green.
    [Serializable]
    public struct StrainLot : Unity.Netcode.INetworkSerializeByMemcpy
    {
        public int orange,red,violet;
        public int Best=>At(0);
        public int At(int index)=>index<violet?3:index<violet+red?2:index<violet+red+orange?1:0;
        public int Count(int grade,int total)=>grade switch
        {
            3=>violet,2=>red,1=>orange,_=>Math.Max(0,total-violet-red-orange)
        };
        public void Add(StrainLot other){orange+=other.orange;red+=other.red;violet+=other.violet;}
        public StrainLot Take(int count)
        {
            if(count<=0)return default;
            int v=Math.Min(violet,count),r=Math.Min(red,count-v),o=Math.Min(orange,count-v-r);
            violet-=v;red-=r;orange-=o;
            return new StrainLot{violet=v,red=r,orange=o};
        }
        public static UnityEngine.Color Color(int grade)=>grade switch
        {
            3=>new(.69f,.23f,1),2=>new(1,.095f,.13f),1=>new(1,.38f,.025f),_=>UnityEngine.Color.clear
        };
        public static string Name(int grade)=>grade switch {3=>"Violet Haze",2=>"Red Velvet",1=>"Tangelo",_=>"Green"};
    }

    [Serializable]
    public sealed class MachineTank
    {
        public int bud,level;
        public StrainLot lot;
        public int Capacity=>Size(level);
        public static int Size(int rank)=>rank switch {0=>2100,1=>8400,2=>42000,3=>210000,_=>420000};
        public int Price=>Cost(level);
        public static int Cost(int level)=>level switch {0=>12000,1=>48000,2=>175000,3=>425000,_=>0};
        public int Transfer(ref int target,ref StrainLot destination,int space)
        {
            int n=Math.Min(bud,space);
            if(n<=0)return 0;
            destination.Add(lot.Take(n));
            target+=n;bud-=n;
            return n;
        }
    }

    [Serializable]
    public sealed class GameData
    {
        public const int Goal = FarmWorld.CropRows * FarmWorld.PlantsPerRow;
        public const int PlantsPerHarvest = 1;

        [Serializable]
        public class Partner { public string id, profile; }
        public System.Collections.Generic.List<Partner> partners;
        public StrainLot bagLot,jointLot,dabLot,hopperLot,trayLot,siloLot,shopBud,shopDabs;
        public StrainLot[] cargoLots=new StrainLot[6];
        public int outfit,marketing;
        public bool outfitChosen;
        // A new co-op guest inherits field progress but has a personal clock.
        internal bool NeedsOutfit => !outfitChosen && outfit==0 && playSeconds<=0;
        public MachineTank pickupTank=new(),tractorTank=new(),combineTank=new();
        public MachineTank Tank(int id)
        {
            if(id==0)return pickupTank??=new();
            if(id==1)return tractorTank??=new();
            return combineTank??=new();
        }
        public int harvested;
        public int bud;
        public int joints;
        public int goldenBud;
        public int skippedForks,marketVisits;
        public int goldenJoints;
        public int concentrate;
        public int smoked;
        public int personalSmoked;
        public int vibes;
        public bool eyeDrops, carrotRow;
        public int coffeeVisit, coffeeLoss;
        public int lastPatrolHour;
        public int shopVisits, farewellStep, casinoVisits;
        public int tobacco;
        public int clipperSpeed;
        public int tobaccoLevel, tobaccoStreak, tolerance;
        public float rushSeconds, tobaccoBreak, sickSeconds;
        public int barnTickets;
        public bool portablePress;
        public int truck;
        public int traction;
        public int autoRoller;
        public int hopper, hopperGold, tray, trayGold;
        public bool rollerOff;
        public int rollerReserve;
        public int lungs;
        public int rolling;
        public int harvesting, reach;
        public int bong,largeBong,largeRig;
        public bool smallBongSelected,smallRigSelected;
        public int BongTier=>largeBong>0 && (!smallBongSelected || bong==0)?5+largeBong:bong;
        public int RigTier=>largeRig>0 && (!smallRigSelected || rig==0)?4+largeRig:rig;
        public void SplitGlass()
        {
            if(bong>5){largeBong=UnityEngine.Mathf.Clamp(bong-5,1,5);bong=5;}
            if(rig>4){largeRig=UnityEngine.Mathf.Clamp(rig-4,1,4);rig=4;}
        }
        public int press;
        public int rig;
        public int tractor;
        public int combine,jetpack;
        public bool marketOwned;
        public int exchangeBud, pipeline;
        public void RestorePipeline()
        {
            // v0.43.2 stored the line and press as store ranks three and four.
            if(marketTier<=2)return;
            pipeline=System.Math.Max(pipeline,System.Math.Min(2,marketTier-2));
            marketTier=2;
        }
        public int marketStock, marketDabs, marketTier;
        public float customerWait;
        public long marketEarnings;
        public int marketSold;
        public bool directDelivery;
        public int fleet,silo,siloBud,siloGold;
        public void EnsureCargo()
        {
            if(cargoLots==null || cargoLots.Length<fleet)Array.Resize(ref cargoLots,fleet);
            if(loads==null || loads.Length<fleet)System.Array.Resize(ref loads,fleet);
            if(rareLoads==null || rareLoads.Length<fleet)System.Array.Resize(ref rareLoads,fleet);
        }
        public int[] loads=new int[6],rareLoads=new int[6];
        public int Stored=>siloBud+siloGold;
        public int CombineTier => combine>0 ? 6+combine : 0;
        public int harvestCrate;
        public int jointCase;
        public int selectedSmokeTool;
        public string harvestedField;
        public float playSeconds;
    }

    public enum UpgradeType { Lungs, Rolling, Harvesting, Bong, Press, Rig, Tractor, HarvestCrate, JointCase, Tobacco, Truck, AutoRoller, Traction, PortablePress, Reach, Combine, Fleet, Silo, Jetpack, Tolerance, ClipperSpeed, Pipeline, Delivery, LargeBong, LargeRig }
    public enum SmokeTool { Joint, Bong, Rig, PocketPress }
}
