// Standalone integration harness for a disposable test project with isolated save files.
// Use fresh product and company names, never the live save directory. Build in batch mode.
// Run with FARM_PAIR_CHECK=1 then run the second copy with -checkJoin. Repeat for resume.
using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace SmokeYourHeartOut
{
    public sealed class TestFarmPair : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if(Environment.GetEnvironmentVariable("FARM_PAIR_CHECK")=="1" && Application.isEditor==false && Application.isBatchMode)
                new GameObject("Pair check").AddComponent<TestFarmPair>();
        }
        IEnumerator Start()
        {
            float stop=Time.realtimeSinceStartup+70;
            yield return null;
            if(!FarmCoop.Enabled)
            {
                DontDestroyOnLoad(gameObject);
                bool join=Array.IndexOf(Environment.GetCommandLineArgs(),"-checkJoin")>=0;
                GameObject.Find(join?"Join farm":"Host farm").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                yield return null;
            }
            var g=GameManager.Instance;
            var c=g.Coop;
            var d=g.Data;
            var p=g.Player;
            p.enabled=false;
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            string file=Path.Combine(Application.temporaryCachePath,"farm-pair-check.txt");
            if(!c)throw new Exception("Title menu");
            if(!FarmCoop.Guest)
            {
                bool restore=d.harvested>0;
                while(!c.Ready)yield return null;
                g.StartGame();
                d.vibes=321;
                p.transform.position=new Vector3(0,0,10);
                if(d.harvested==0)g.HarvestNearest();
                File.WriteAllText(file,(string)c.GetType().GetField("pin",flags).GetValue(c));
                Debug.Log("PAIR HOST WAIT");
                while(Time.realtimeSinceStartup<stop)
                {
                    c.SavePartner();
                    var other=d.partners.Count==0?new GameData():JsonUtility.FromJson<GameData>(d.partners[0].profile);
                    if(c.ConnectedToPartner && d.smoked==1 && d.harvested==2 && d.vibes==321 && d.harvesting==0 && d.bud==1 &&
                        other.harvesting==1 && other.vibes==2 && other.bud==0)
                    {
                        if(restore)
                        {
                            yield return new WaitForSecondsRealtime(4);
                            d.bong=1;d.bud=3;g.SelectSmokeTool(SmokeTool.Bong);
                            if(!g.Smoke())throw new Exception("Host bong");
                            yield return new WaitForSecondsRealtime(2);
                            if(d.smoked!=12 || d.personalSmoked!=3)throw new Exception("Both players share progress "+d.smoked);
                            d.smoked=GameData.Goal-1;
                            yield return new WaitForSecondsRealtime(.75f);
                            d.bud=1;g.Smoke();
                            if(!g.RaidActive)throw new Exception("Host raid");
                            Debug.Log("PAIR HOST TEAM RAID PASS");
                        }
                        Debug.Log("PAIR HOST PASS");
                        g.SaveNow();
                        yield return new WaitForSecondsRealtime(5);
                        Application.Quit();yield break;
                    }
                    yield return new WaitForSecondsRealtime(.25f);
                }
            }
            else
            {
                GameObject.Find("Host address").GetComponent<UnityEngine.UI.InputField>().text="127.0.0.1";
                GameObject.Find("Farm code").GetComponent<UnityEngine.UI.InputField>().text=File.ReadAllText(file);
                GameObject.Find("Connect").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                while(!g.Started && Time.realtimeSinceStartup<stop)yield return null;
                yield return new WaitForSecondsRealtime(.6f);
                Debug.Log("PAIR GUEST READY "+d.harvested+" "+d.harvesting);
                if(d.personalSmoked==1 && d.harvesting==1 && d.harvested==2 && d.vibes==2 && d.smoked==1)
                {
                    Debug.Log("PAIR RESTORE PASS");
                    d.press=d.rig=1;d.concentrate=8;
                    if(!g.Dab())throw new Exception("Guest dab");
                    yield return new WaitForSecondsRealtime(4);
                    if(d.smoked!=12 || d.personalSmoked!=9)throw new Exception("Team progress "+d.smoked);
                    yield return new WaitForSecondsRealtime(3);
                    if(!g.RaidActive)throw new Exception("Guest raid");
                    Debug.Log("PAIR GUEST TEAM RAID PASS");Application.Quit();yield break;
                }
                if(!g.Started || d.harvested!=1 || d.vibes!=0 || d.bud!=0)throw new Exception("Snapshot");
                p.transform.position=new Vector3(0,0,10);
                g.HarvestNearest();
                while(c.Waiting && Time.realtimeSinceStartup<stop)yield return null;
                if(d.bud!=1 || !g.Roll() || !g.Smoke())throw new Exception("Grant");
                d.vibes+=1000;
                p.transform.position=g.World.Shop.Ledger+new Vector3(0,-1.08f,1.8f);
                p.View.LookAt(g.World.Shop.Ledger);
                g.HUD.SetShop(true);
                g.HUD.SetShop(false);g.Player.transform.position=new UnityEngine.Vector3(-30.732f,.1f,-19.98f);g.Player.transform.rotation=UnityEngine.Quaternion.Euler(0,180,0);g.Player.View.localRotation=UnityEngine.Quaternion.identity;g.HUD.SetShop(true);
                g.BuyUpgrade(UpgradeType.Harvesting);
                yield return new WaitForSecondsRealtime(1);
                if(d.harvesting!=1 || d.vibes!=2 || d.harvested!=2 || d.smoked!=1)throw new Exception("Personal wallet");
                Debug.Log("PAIR GUEST PASS");
                Application.Quit();yield break;
            }
            Debug.LogError("PAIR TIMEOUT");
            Application.Quit();
        }
        void Update(){if(Time.realtimeSinceStartup>95)Application.Quit();}
    }
}
