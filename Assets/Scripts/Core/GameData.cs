using System;

namespace SmokeYourHeartOut
{
    [Serializable]
    public sealed class GameData
    {
        public const int Goal = FarmWorld.CropRows * FarmWorld.PlantsPerRow;
        public const int PlantsPerHarvest = 1;

        [Serializable]
        public class Partner { public string id, profile; }
        public System.Collections.Generic.List<Partner> partners;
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
        // Older saves used regenerating stock. Require enabling backpack transfers
        // before an existing auto-restocker can draw from the player's inventory.
        public bool autoStockFromBag;
        public float customerWait;
        public long marketEarnings;
        public int marketSold;
        public bool directDelivery;
        public int fleet,silo,siloBud,siloGold;
        public void EnsureCargo()
        {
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
        public int day = 1;
    }

    public enum UpgradeType { Lungs, Rolling, Harvesting, Bong, Press, Rig, Tractor, HarvestCrate, JointCase, Tobacco, Truck, AutoRoller, Traction, PortablePress, Reach, Combine, Fleet, Silo, Jetpack, Tolerance, ClipperSpeed, Pipeline, Delivery, LargeBong, LargeRig }
    public enum SmokeTool { Joint, Bong, Rig, PocketPress }
}
