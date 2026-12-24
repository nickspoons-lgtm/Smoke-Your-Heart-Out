using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        GameObject garage;
        void CloseGarage(GameManager g)
        {
            garage.SetActive(false);_hudRoot.SetActive(true);g.SetPaused(false);
        }
        internal void OpenGarage(GameManager g)
        {
            if(!HarvestGarage.Near(g.Player.transform.position) || g.RaidActive || g.World.Pickup.Driving)return;
            if(garage)Destroy(garage);
            garage=CreateRoot("Receiving depot");
            g.SetPaused(true);_hudRoot.SetActive(false);
            var d=g.Data;
            var page=CreatePanel("Tank catalog",garage.transform,Pine,new(.17f,.13f),new(.83f,.87f),default,default).transform;
            var title=FieldText(page,"Title",46,Ochre,.05f,.83f,.67f,.99f);
            title.text="Vehicle tanks";title.font=Resources.Load<Font>("Fonts/Rye-Regular");
            FieldText(page,"Balance",26,Palette.Cream,.61f,.84f,.95f,.98f,TextAnchor.MiddleRight).text=$"{d.vibes:N0} vibes";
            FieldText(page,"Guide",24,Palette.Cream,.05f,.71f,.96f,.85f).text=
                "Park your truck here to unload. Field machines return when full.\nIf the silo fills up, the rest stays in the tank.";
            string[] names={"Truck","Tractor","Combine"};
            for(int i=0;i<3;i++)
            {
                int id=i;
                var tank=d.Tank(i);
                float y=.528f-.177f*i;
                var row=CreatePanel(names[i],page,Palette.Cream,new(.04f,y),new(.96f,y+.156f),default,default).transform;
                FieldText(row,"Storage",26,Pine,.025f,.04f,.39f,.96f).text=$"{names[i]}\n{tank.bud:N0} / {tank.Capacity:N0} bud";
                var collect=CreateButton("Take "+names[i],row,"Take bud",new(.36f,.14f),new(.56f,.86f),Pine,Palette.Cream,21);
                collect.interactable=tank.bud>0 && d.bud+d.goldenBud<g.HarvestCapacity &&
                    (id==0?HarvestGarage.Parked(g.World.Pickup.transform.position):AtPad(id));
                collect.onClick.AddListener(()=>{HarvestGarage.Take(g,id);OpenGarage(g);});
                int price=tank.Price;
                var button=CreateButton("Upgrade "+names[i],row,price>0?$"Expand to {MachineTank.Size(tank.level+1):N0}\n{price:N0} vibes":"Max capacity",
                    new(.58f,.09f),new(.98f,.91f),Pine,Palette.Cream,22);
                button.interactable=price>0 && d.vibes>=price;
                button.onClick.AddListener(()=>{
                    if(!g.Paused || d.vibes<price || price!=tank.Price || price<=0)return;
                    d.vibes-=price;tank.level++;g.Notify();g.SavePurchase();OpenGarage(g);
                });
            }
            FieldText(page,"Silo",25,Ochre,.05f,.024f,.68f,.15f).text=$"Silo    {d.Stored:N0} / {SiloFleet.Capacity(d.silo):N0} bud";
            CreateButton("Leave garage",page,"Esc   Close",new(.73f,.034f),new(.96f,.145f),Ochre,Pine,24).onClick.AddListener(()=>CloseGarage(g));
        }
        static bool AtPad(int id)
        {
            foreach(var machine in Object.FindObjectsByType<TractorController>(FindObjectsSortMode.None))
                if((machine.CombineLevel>0?2:1)==id && (machine.transform.position-HarvestGarage.Pad(id)).sqrMagnitude<1)return true;
            return false;
        }
    }
}
