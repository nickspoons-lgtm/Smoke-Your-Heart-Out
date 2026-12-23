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
        public int goldenJoints;
        public int concentrate;
        public int smoked;
        public int personalSmoked;
        public int vibes;
        public bool eyeDrops, carrotRow;
        public int coffeeVisit, coffeeLoss;
        public int tobacco;
        public int tobaccoLevel;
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
        public int bong;
        public int press;
        public int rig;
        public int tractor;
        public int harvestCrate;
        public int jointCase;
        public int selectedSmokeTool;
        public string harvestedField;
        public float playSeconds;
        public int day = 1;
    }

    public enum UpgradeType { Lungs, Rolling, Harvesting, Bong, Press, Rig, Tractor, HarvestCrate, JointCase, Tobacco, Truck, AutoRoller, Traction, PortablePress, Reach }
    public enum SmokeTool { Joint, Bong, Rig }
}
