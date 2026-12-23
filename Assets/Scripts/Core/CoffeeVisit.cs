using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed partial class GameManager
    {
        public const int DropsPrice=45_000, CarrotPrice=90_000;
        public enum Visit { Unscheduled, Expected, Passed, Grounded, Past }
        public Visit CoffeeState => (Visit)Data.coffeeVisit;
        public int EveningMinute => DayNightWeather.ClockMinutes(Data.smoked);
        public bool CoffeePending => CoffeeState==Visit.Expected && EveningMinute<DayNightWeather.VisitMinute;
        public float CoffeeMessage { get; private set; }
        CarrotRow carrots;

        void BeginCoffeeVisit()
        {
            if(CoffeeState==Visit.Unscheduled)
                Data.coffeeVisit=(int)(EveningMinute>=DayNightWeather.VisitMinute?Visit.Past:Visit.Expected);
            if(Data.carrotRow)PlantCarrots();
        }

        void PlantCarrots()
        {
            if(carrots){carrots.ShowRow(true);return;}
            carrots=World.gameObject.AddComponent<CarrotRow>();
            carrots.Plant();
        }

        public bool CanClearCarrots
        {
            get
            {
                if(!Data.carrotRow || HUD.Visiting || CoffeeState==Visit.Expected || CoffeeState==Visit.Unscheduled)return false;
                var p=Player.transform.position;
                return Mathf.Abs(p.x+15)<28 && Mathf.Abs(p.z-FarmWorld.RowStart+FarmWorld.RowSpacing)<1.9f && Mathf.Abs(p.y)<2;
            }
        }
        public void ClearCarrots()
        {
            if(!CanClearCarrots || Paused || RaidActive)return;
            if(carrots)carrots.ShowRow(false);
            Data.carrotRow=false;
            HUD.Toast("Carrot row cleared.");
            Notify();
            SaveNow();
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
            if(CoffeeState!=Visit.Expected || EveningMinute<DayNightWeather.VisitMinute)return;
            ResolveVisit(Data.eyeDrops && Data.carrotRow);
        }
        void ResolveVisit(bool fooled)
        {
            Data.coffeeVisit=(int)(fooled?Visit.Passed:Visit.Grounded);
            Data.coffeeLoss=fooled?0:Data.vibes;
            Data.vibes-=Data.coffeeLoss;
            CoffeeMessage=18;
            JuiceSystem.Instance.Doorbell();
            HUD.VisitScene(fooled);
            Notify();
            SaveNow();
        }
    }
}
