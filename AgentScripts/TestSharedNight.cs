using SmokeYourHeartOut;
int goal=GameData.Goal;
if(goal!=42000000 || FarmWorld.PlantsPerRow!=6000 || FarmWorld.CropRows!=7000 || MillionPlantFieldRenderer.TotalPlants!=goal)throw new System.Exception("Field size");
if(DayNightWeather.ClockMinutes(0)!=0 || DayNightWeather.FullNight!=36960000 || DayNightWeather.ClockMinutes(goal)!=120 || DayNightWeather.ClockMinutes(DayNightWeather.FullNight-1)!=119)throw new System.Exception("Clock");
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
for(int i=1;i<=120;i++)AtMinute(i);
if(GameManager.TractorGate!=31500000 || SiloFleet.Capacity(6)!=goal/10)throw new System.Exception("Machine progression");
new {goal,coffee=AtMinute(60),fullNight=AtMinute(120),quarter=DayNightWeather.ClockMinutes(goal/4),half=DayNightWeather.ClockMinutes(goal/2),tractor=DayNightWeather.ClockMinutes(GameManager.TractorGate)}
