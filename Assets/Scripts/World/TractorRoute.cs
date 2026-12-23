using UnityEngine;

namespace SmokeYourHeartOut
{
    // The harvested bitset is monotonic. Each edge moves inward at most once
    // per plant for the lifetime of the farm, including truck and co-op cuts.
    public sealed class TractorRoute
    {
        public const float Edge=(FarmWorld.PlantsPerRow-1)*MillionPlantFieldRenderer.SpacingX*.5f-1.1f;
        public const float Last=FarmWorld.RowStart+(FarmWorld.CropRows-1)*MillionPlantFieldRenderer.SpacingZ;
        const int Rows=FarmWorld.CropRows, Columns=FarmWorld.PlantsPerRow;
        const float Width=MillionPlantFieldRenderer.SpacingX, Depth=MillionPlantFieldRenderer.SpacingZ;
        public const float Midpoint=FarmWorld.RowStart+(Rows*.5f-.5f)*Depth;
        readonly int firstRow,endRow;
        readonly int[] left=new int[Rows],right=new int[Rows];
        readonly System.Func<int,bool> cut;
        int lane,lanes,step,advance=1,direction=1;
        float end,turnX,turnZ,turnDistance,turnLength,bend,across;
        bool ready,waiting;
        public Vector3 Position {get;private set;}=new(-23.5f,.02f,FarmWorld.RowStart);
        public float Heading {get;private set;}=-90;
        public float Curvature {get;private set;}
        public bool Turning=>turnLength>0;
        public bool Done {get;private set;}
        public bool Waiting=>waiting || Done;

        public TractorRoute(System.Func<int,bool> harvested,int sector=0)
        {
            cut=harvested;
            firstRow=sector>0?Rows/2:0;
            endRow=sector<0?Rows/2:Rows;
            if(sector!=0)Position=new(-Edge,.02f,FarmWorld.RowStart+firstRow*Depth);
            for(int i=0;i<Rows;i++)right[i]=Columns-1;
        }

        float Center(int band)
        {
            int start=firstRow+band*step;
            return FarmWorld.RowStart+(start+Mathf.Min(endRow,start+step)-1)*.5f*Depth;
        }
        bool Limits(int band,out float lo,out float hi)
        {
            int a=Columns,b=-1;
            for(int r=firstRow+band*step;r<Mathf.Min(endRow,firstRow+(band+1)*step);r++)
            {
                int start=r*Columns;
                while(left[r]<=right[r] && cut(start+left[r]))left[r]++;
                while(right[r]>=left[r] && cut(start+right[r]))right[r]--;
                if(left[r]>right[r])continue;
                a=Mathf.Min(a,left[r]);b=Mathf.Max(b,right[r]);
            }
            lo=(a-(Columns-1)*.5f)*Width;
            hi=(b-(Columns-1)*.5f)*Width;
            return a<=b;
        }

        public void Plan(int level)
        {
            if(Done || Turning)return;
            float reach=GameManager.TractorRange(level);
            // Bound pass width by the actual cutting radius. Never skip an edge row.
            int span=Mathf.FloorToInt(reach*1.45f/Depth);
            if(!ready)
            {
                step=span;lanes=(endRow-firstRow+step-1)/step;
                for(int band=0;band<lanes;band++)
                {
                    if(!Limits(band,out float a,out float b))continue;
                    Position=new(a,.02f,Center(band));
                    ready=true;
                    lane=band;
                    break;
                }
            }
            if(!ready){Done=true;return;}
            if(Limits(lane,out float low,out float high))
            {
                end=direction>0?high:low;
                float trailing=direction>0?low:high;
                float ahead=(end-Position.x)*direction;
                // Do not outrun the cutter at low tiers or leave islands behind.
                waiting=ahead<=.02f || (Position.x-trailing)*direction>=reach*.45f;
                return;
            }
            for(int pass=0;pass<2;pass++)
            {
                for(int next=lane+advance;next>=0 && next<lanes;next+=advance)
                    if(Limits(next,out float first,out float last))
                    {
                        // Approach the next lane from outside its standing edge.
                        end=direction>0?last:first;
                        if((end-Position.x)*direction>.02f){waiting=false;return;}
                        BeginTurn(next);return;
                    }
                advance=-advance;
            }
            Done=true;
        }

        void BeginTurn(int next)
        {
            waiting=false;
            turnDistance=0;turnX=Position.x;turnZ=Position.z;
            lane=next;
            float delta=Center(next)-turnZ;
            advance=delta>=0?1:-1;
            bend=Mathf.Min(3.8f,Mathf.Abs(delta)*.5f);
            across=Mathf.Max(0,Mathf.Abs(delta)-2*bend);
            turnLength=Mathf.PI*bend+across;
        }

        public void Move(float distance)
        {
            if(Waiting || !ready)return;
            if(!Turning)
            {
                Position=new(Mathf.MoveTowards(Position.x,end,distance),.02f,Position.z);
                return;
            }
            turnDistance=Mathf.Min(turnLength,turnDistance+distance);
            float straight=Mathf.Clamp(turnDistance-bend*Mathf.PI*.5f,0,across);
            float angle=(turnDistance-straight)/bend;
            Position=new(turnX+direction*bend*Mathf.Sin(angle),.02f,
                turnZ+advance*(straight+bend*(1-Mathf.Cos(angle))));
            Curvature=straight>0 && straight<across?0:-direction*advance/bend;
            Heading=-direction*(90+advance*angle*Mathf.Rad2Deg);
            if(turnDistance>=turnLength)
            {
                Position=new(turnX,.02f,Center(lane));
                direction=-direction;Heading=-direction*90;
                turnLength=Curvature=0;waiting=true;
            }
        }
    }
}
