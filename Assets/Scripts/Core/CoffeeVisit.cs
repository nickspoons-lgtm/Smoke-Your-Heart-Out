using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed partial class GameManager
    {
        public const int DropsPrice=45, CarrotPrice=90;
        public enum Visit { Unscheduled, Expected, Passed, Grounded, Past }
        public Visit CoffeeState => (Visit)Data.coffeeVisit;
        public int EveningMinute => Mathf.FloorToInt(120*DayNightWeather.Darkness(Data.smoked));
        public bool CoffeePending => CoffeeState==Visit.Expected && EveningMinute<60;
        public float CoffeeMessage { get; private set; }
        CarrotRow carrots;

        void BeginCoffeeVisit()
        {
            if(CoffeeState==Visit.Unscheduled)
                Data.coffeeVisit=(int)(EveningMinute>=60?Visit.Past:Visit.Expected);
            if(Data.carrotRow)PlantCarrots();
        }

        void PlantCarrots()
        {
            if(carrots)return;
            carrots=World.gameObject.AddComponent<CarrotRow>();
            carrots.Plant();
        }

        public void BuyCoffeeSupply(bool row)
        {
            if(!CoffeePending || !HUD.SupplyPageOpen(this))return;
            int cost=row?CarrotPrice:DropsPrice;
            if(Data.vibes<cost || (row?Data.carrotRow:Data.eyeDrops))return;
            Data.vibes-=cost;
            if(row){Data.carrotRow=true;PlantCarrots();}
            else Data.eyeDrops=true;
            Notify();
            SaveNow();
        }

        void CheckCoffeeVisit()
        {
            CoffeeMessage=Mathf.Max(0,CoffeeMessage-Time.deltaTime);
            if(CoffeeState!=Visit.Expected || EveningMinute<60)return;
            bool fooled=Data.eyeDrops && Data.carrotRow;
            Data.coffeeVisit=(int)(fooled?Visit.Passed:Visit.Grounded);
            Data.coffeeLoss=fooled?0:Data.vibes;
            Data.vibes-=Data.coffeeLoss;
            CoffeeMessage=18;
            JuiceSystem.Instance.Doorbell();
            HUD.VisitResult(fooled?"Your parents loved the carrot farm!":"Grounded! Your parents caught you.");
            Notify();
            SaveNow();
        }
    }
}
