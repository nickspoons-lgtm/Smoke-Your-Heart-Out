using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace SmokeYourHeartOut
{
    public class TestLan95 : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(!Application.isEditor && Application.isBatchMode && Application.productName.EndsWith(" QA") &&
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SYHO_TEST_LAN")))
                new GameObject("LAN QA").AddComponent<TestLan95>();
        }
        IEnumerator Start()
        {
            Application.targetFrameRate=30;
            yield return null;
            var g=GameManager.Instance;
            var c=g.Coop;
            var d=g.Data;
            var path=Environment.GetEnvironmentVariable("SYHO_TEST_LAN");
            bool guest=FarmCoop.Guest;
            float end=Time.realtimeSinceStartup+110;
            if(guest)
            {
                while(!File.Exists(path) && Time.realtimeSinceStartup<end)yield return null;
                c.Join("127.0.0.1",File.ReadAllText(path));
            }
            else
            {
                if(!c.Ready || d.smoked!=0)throw new Exception("Fresh QA host required");
                d.smoked=GameData.Goal-12;
                g.StartGame();
                File.WriteAllText(path,c.Invite.Substring(c.Invite.Length-6));
            }
            while((!c.ConnectedToPartner || !g.Started) && Time.realtimeSinceStartup<end)yield return null;
            if(!c.ConnectedToPartner || !g.Started)throw new Exception("Offline "+c.Status);
            if(guest && d.vibes==0)
            {
                d.bong=1;d.selectedSmokeTool=1;d.bud=3;
                if(!g.Smoke() || d.vibes!=3)throw new Exception("guest hit");
                yield return new WaitForSecondsRealtime(2);
                Debug.Log("FIRST PASS");
                Application.Quit();yield break;
            }
            if(!guest)
            {
                while(c.ConnectedToPartner && Time.realtimeSinceStartup<end)yield return null;
                if(d.smoked!=GameData.Goal-9 || d.vibes!=0 || g.RaidActive)throw new Exception("host disconnect "+d.smoked);
                Debug.Log("DISCONNECT PASS");
            }
            else
            {
                if(d.vibes!=3 || d.bong!=1 || d.smoked!=GameData.Goal-9)throw new Exception("rejoin "+d.smoked+"/"+d.vibes);
                Debug.Log("REJOIN PASS");
                d.lungs=10;d.selectedSmokeTool=0;d.joints=15;
                if(!g.Smoke() || d.vibes!=12 || d.joints!=6)throw new Exception("last joint");
            }
            while(!g.RaidActive && Time.realtimeSinceStartup<end)yield return null;
            if(!g.RaidActive || d.smoked!=GameData.Goal)throw new Exception("timeout "+d.smoked);
            Debug.Log("RAID PASS "+d.smoked+" "+d.vibes);
            yield return new WaitForSecondsRealtime(guest?1:4);
            Application.Quit();
        }
    }
}
