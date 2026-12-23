using UnityEngine;
using SmokeYourHeartOut;
using System.Collections.Generic;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var game=GameManager.Instance;
var weather=game.GetComponent<DayNightWeather>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var source=(AudioSource)weather.GetType().GetField("thunder",flags).GetValue(weather);
if(source.clip || !game.Paused)throw new System.Exception("Use a fresh paused farm");
var data=JsonUtility.ToJson(game.Data);
string original=weather.WeatherName;
game.HUD.OpenTestBench(game);
var button=GameObject.Find("Test thunder").GetComponent<UnityEngine.UI.Button>();
var last=new Queue<string>();
int plays=0;
var names=new HashSet<string>();
for(int cycle=0;cycle<4;cycle++)
{
    var heard=new HashSet<string>();
    for(int i=0;i<25;i++)
    {
        button.onClick.Invoke();
        var clip=source.clip;
        if(!clip || !source.isPlaying || clip.channels!=2 || clip.frequency!=44100 || clip.length<6 || clip.length>14)
            throw new System.Exception("Audio "+i);
        if(!heard.Add(clip.name) || last.Contains(clip.name))throw new System.Exception("Repeat "+clip.name);
        last.Enqueue(clip.name);
        if(last.Count>5)last.Dequeue();
        names.Add(clip.name);
        plays++;
    }
}
if(game.Testing || !game.Paused || weather.WeatherName!=original || data!=JsonUtility.ToJson(game.Data))
    throw new System.Exception("Preview changed farm");
new {plays,unique=names.Count,source.volume,source.pitch,source.isPlaying}
