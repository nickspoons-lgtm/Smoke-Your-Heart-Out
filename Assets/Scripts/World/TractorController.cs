using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public sealed class TractorController : MonoBehaviour
    {
        public int CombineLevel {get;private set;}
        Transform reel,auger;
        private TractorRoute _route;
        private readonly float[] _spin=new float[4];
        private float _harvestTimer, _speed, _steer;
        private Transform[] _wheels;

        public int Sector {get;private set;}
        int Tier=>CombineLevel>0?6+CombineLevel:GameManager.Instance.Data.tractor;

        internal void AssignSector(int sector)
        {
            Sector=sector;
            _route=new TractorRoute(transform.parent.GetComponent<FarmWorld>().IsHarvested,sector);
            _route.Plan(Tier);
            transform.SetPositionAndRotation(_route.Position,Quaternion.Euler(0,_route.Heading,0));
            _speed=_steer=0;
        }

        public static TractorController Create(Transform parent, Material paint,int combineLevel=0,int sector=0)
        {
            GameObject root = new("Production Detailed Farm Tractor");
            root.transform.SetParent(parent,false);
            var tractor = root.AddComponent<TractorController>();
            tractor.CombineLevel=combineLevel;
            tractor.AssignSector(sector);
            var visual = new GameObject("Row tractor").transform;
            visual.SetParent(root.transform,false);
            visual.localRotation=Quaternion.Euler(0,180,0);
            if(tractor.CombineLevel>0)
            {
                root.name="Harvest combine";
                visual.name="Combine chassis";
                tractor._wheels=TractorCoachwork.FitCombine(visual,tractor.CombineLevel,out tractor.reel);
                tractor.auger=visual.Find("Opposed auger flights");
                tractor.exhaust=EngineSmoke.Fit(visual,new(-1.15f,4.12f,-1.6f),new(0,1,-.3f),true);
                return tractor;
            }
            tractor._wheels=TractorCoachwork.Fit(visual,paint);
            tractor.exhaust=EngineSmoke.Fit(visual,new(-.47f,2.97f,.612f),new(0,.143f,-.112f),true);
            return tractor;
        }

        internal static float Cruise(int level)=>level<=6?7+level*2.5f:5f+(level-7)*.75f;
        EngineSmoke exhaust;
        private void Update()
        {
            var game=GameManager.Instance;
            int level=Tier;
            if(level<=0 || game.RaidActive || !game.Started || game.Paused) return;

            bool full=game.Data.bud+game.Data.goldenBud>=game.HarvestCapacity;
            if(!full)_route.Plan(level);
            float target=full || _route.Waiting ? 0 : Cruise(level)*(_route.Turning ? .72f : 1);
            _speed=Mathf.MoveTowards(_speed,target,Time.deltaTime*(reel?3:12));
            exhaust.SetLoad(!_route.Done,_speed);
            Vector3 previous=_route.Position;
            float previousHeading=_route.Heading;
            if (_speed>0) _route.Move(Mathf.Min(reel?1.4f:.45f,_speed*Time.deltaTime));
            transform.SetPositionAndRotation(_route.Position,Quaternion.Euler(0,_route.Heading,0));

            // Inner and outer tires cover different distances as the chassis turns.
            float travel=Vector3.Distance(previous,_route.Position);
            float turn=Mathf.DeltaAngle(previousHeading,_route.Heading)*Mathf.Deg2Rad;
            _steer=Mathf.MoveTowards(_steer,Mathf.Atan(2.255f*_route.Curvature)*Mathf.Rad2Deg,Time.deltaTime*118);
            for(int i=0;i<_wheels.Length;i++)
            {
                var wheel=_wheels[i];
                float run=travel-wheel.localPosition.x*turn;
                bool front=wheel.localPosition.z>0;
                if(front) run/=Mathf.Cos(_steer*Mathf.Deg2Rad);
                _spin[i]=Mathf.Repeat(_spin[i]+run*Mathf.Rad2Deg/wheel.localScale.x,360);
                wheel.localRotation=Quaternion.Euler(0,front?_steer:0,0)*Quaternion.Euler(_spin[i],0,0);
            }
            if (full || _route.Done) return;
            if(auger)auger.Rotate(-290*Time.deltaTime,0,0);
            if(reel)reel.Rotate((76+CombineLevel*14)*Time.deltaTime,0,0);
            _harvestTimer-=Time.deltaTime;
            if(_harvestTimer>0) return;
            int cut=game.GatherMachine(transform.position,level,Sector,out var first,out int gold);
            if(cut>0)
            {
                game.HUD.ShowHarvest(first,cut,gold>0,true);
                game.Notify();
            }
            _harvestTimer=GameManager.TractorInterval(level);
        }
    }
}
