using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public sealed class TractorController : MonoBehaviour
    {
        public int CombineLevel {get;private set;}
        Transform reel,auger;
        private TractorRoute _route;
        bool approaching;
        Vector3 visualVelocity;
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
            // Even on a partially cleared farm, deliver at the lane before heading out.
            Vector3 gate=new(sector*(CombineLevel>0?7f:4f),.02f,3f);
            approaching=Vector3.Distance(gate,_route.Position)>14;
            transform.SetPositionAndRotation(approaching?gate:_route.Position,Quaternion.Euler(0,_route.Heading,0));
            visualVelocity=Vector3.zero;
            _harvestTimer=0;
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

        internal static float Cruise(int level)=>level<=6?Mathf.Min(20.5f,7+level*2.5f):5f+(level-7)*.75f;
        EngineSmoke exhaust;
        int trip;
        Vector3 resume;
        float bendAngle;
        // Both machines queue outside the yard. Retain the lane through the turn
        // so a waiting truck or a second header cannot enter from the other end.
        bool Delivery(GameManager g,int id,int level)
        {
            var tank=g.Data.Tank(id);
            var bay=g.World.Garage;
            if(trip==0)
            {
                if(tank.bud<tank.Capacity && (!_route.Done || tank.bud==0))return false;
                trip=1;resume=transform.position;_speed=0;visualVelocity=Vector3.zero;
            }
            if(trip==2 && !bay.Enter(this,g)){exhaust.SetLoad(false,0);return true;}
            if(trip==4)
            {
                exhaust.SetLoad(false,0);
                bay.Unload(g,id,Time.deltaTime);
                if(tank.bud==0)trip=5;
                return true;
            }
            float speed=trip==1 || trip==8?Cruise(level):Mathf.Min(5.5f,Cruise(level));
            float step=speed*Time.deltaTime;
            var previous=transform.position;
            if(trip==6)
            {
                bendAngle=Mathf.Min(Mathf.PI,bendAngle+step/HarvestGarage.Radius);
                var point=HarvestGarage.Bend(bendAngle);
                point.y=resume.y;
                transform.SetPositionAndRotation(point,Quaternion.Euler(0,-bendAngle*Mathf.Rad2Deg,0));
                if(bendAngle>=Mathf.PI)trip=7;
            }
            else
            {
                var dest=trip switch {
                    1=>new Vector3(id==1?-12:28,resume.y,16),
                    2=>new Vector3(0,resume.y,16),
                    3=>new Vector3(0,resume.y,HarvestGarage.DockZ),
                    5=>new Vector3(0,resume.y,HarvestGarage.BendZ),
                    7=>new Vector3(2*HarvestGarage.Radius,resume.y,8),
                    _=>resume
                };
                var delta=dest-previous;
                if(delta.sqrMagnitude<.004f)
                {
                    transform.position=dest;
                    if(trip==5)bendAngle=0;
                    if(trip==7)bay.Leave(this);
                    trip=trip==8?0:trip+1;
                    return true;
                }
                var heading=Quaternion.LookRotation(-delta);
                transform.rotation=Quaternion.RotateTowards(transform.rotation,heading,Time.deltaTime*135);
                if(Quaternion.Angle(transform.rotation,heading)>10)return true;
                transform.position=Vector3.MoveTowards(previous,dest,step);
            }
            float distance=Vector3.Distance(previous,transform.position);
            for(int i=0;i<_wheels.Length;i++)
            {
                var wheel=_wheels[i];
                _spin[i]=Mathf.Repeat(_spin[i]+distance*Mathf.Rad2Deg/wheel.localScale.x,360);
                wheel.localRotation=Quaternion.Euler(_spin[i],0,0);
            }
            exhaust.SetLoad(true,speed);
            return true;
        }
        private void Update()
        {
            var game=GameManager.Instance;
            int level=Tier;
            if(level<=0 || game.RaidActive || !game.Started || game.Paused) return;

            if(Delivery(game,CombineLevel>0?2:1,level))return;
            if(_route.Done && Sector<0 && CombineLevel==0 && game.Data.combine==0)AssignSector(1);
            if(_route.Done && Sector>0 && CombineLevel>0 && game.Data.tractor==0)AssignSector(-1);
            _route.Plan(level);
            if(approaching)
            {
                Vector3 delta=_route.Position-transform.position;
                if(delta.sqrMagnitude>.04f)
                {
                    transform.rotation=Quaternion.LookRotation(-delta,Vector3.up);
                    float travelStep=Cruise(level)*Time.deltaTime;
                    transform.position=Vector3.MoveTowards(transform.position,_route.Position,travelStep);
                    foreach(var tire in _wheels)tire.Rotate(Vector3.right,travelStep*Mathf.Rad2Deg/tire.localScale.x,Space.Self);
                    exhaust.SetLoad(true,Cruise(level));
                    return;
                }
                approaching=false;
            }
            // Match travel to the number of full rows the cutter can clear per second.
            // The route may pause on a missed stalk. Ease the chassis through those short holds.
            float throughput=GameManager.TractorBatch(level)/GameManager.TractorInterval(level);
            float sustainable=throughput*MillionPlantFieldRenderer.SpacingX/Mathf.Max(1,_route.RowsPerPass);
            float target=_route.Waiting?0:_route.Turning?Cruise(level)*.72f:Mathf.Min(Cruise(level),sustainable);
            _speed=Mathf.MoveTowards(_speed,target,Time.deltaTime*(reel?3:12));
            exhaust.SetLoad(!_route.Done,_speed);
            Vector3 previous=transform.position;
            float previousHeading=_route.Heading;
            if (_speed>0) _route.Move(Mathf.Min(reel?1.4f:.45f,_speed*Time.deltaTime));
            var chassis=Vector3.SmoothDamp(previous,_route.Position,ref visualVelocity,.17f,Cruise(level)*1.15f);
            transform.SetPositionAndRotation(chassis,Quaternion.RotateTowards(transform.rotation,Quaternion.Euler(0,_route.Heading,0),Time.deltaTime*220));

            // Inner and outer tires cover different distances as the chassis turns.
            float travel=Vector3.Distance(previous,chassis);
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
            if (_route.Done) return;
            if(auger)auger.Rotate(-290*Time.deltaTime,0,0);
            if(reel)reel.Rotate((76+CombineLevel*14)*Time.deltaTime,0,0);
            _harvestTimer-=Time.deltaTime;
            if(_harvestTimer>0) return;
            int cut=game.GatherMachine(_route.Position,level,Sector,out var first,out int gold);
            if(cut>0)
            {
                game.HUD.ShowHarvest(first,cut,gold>0,true);
                game.Notify();
            }
            _harvestTimer=Mathf.Max(0,_harvestTimer+GameManager.TractorInterval(level));
        }
    }
}
