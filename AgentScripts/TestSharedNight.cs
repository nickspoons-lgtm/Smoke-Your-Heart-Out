using SmokeYourHeartOut;
int goal=GameData.Goal;
if(goal!=4200000 || FarmWorld.PlantsPerRow!=2000 || FarmWorld.CropRows!=2100 || MillionPlantFieldRenderer.TotalPlants!=goal)throw new System.Exception("Field size");
if(DayNightWeather.StartHour!=4 || DayNightWeather.VisitMinute!=180 || DayNightWeather.ClockMinutes(0)!=0 || DayNightWeather.FullNight!=3696000 || DayNightWeather.ClockMinutes(goal)!=240 || DayNightWeather.ClockMinutes(DayNightWeather.FullNight-1)!=239)throw new System.Exception("Clock");
int AtMinute(int minute)
{
    int lo=0,hi=goal;
    while(hi-lo>1)
    {
        int m=lo+(hi-lo)/2;
        if(DayNightWeather.ClockMinutes(m)<minute)lo=m;else hi=m;
    }
    if(DayNightWeather.ClockMinutes(lo)!=minute-1 || DayNightWeather.ClockMinutes(hi)!=minute)throw new System.Exception("Clock step "+minute);
    return hi;
}
for(int i=1;i<=240;i++)AtMinute(i);
if(SiloFleet.Capacity(6)!=goal/10)throw new System.Exception("Machine progression");
new {goal,coffee=AtMinute(180),fullNight=AtMinute(240),quarter=DayNightWeather.ClockMinutes(goal/4),half=DayNightWeather.ClockMinutes(goal/2)}
