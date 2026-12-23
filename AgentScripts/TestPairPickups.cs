// Copy into the isolated BuildWindows.BuildIsolated player only. Start two batch players
// with -farmHost and -farmJoin and the same temporary SYHO_PAIR_38 path.
using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace SmokeYourHeartOut
{
    public class TestPairPickups : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(!Application.isEditor && Application.isBatchMode && Application.productName.EndsWith(" QA") &&
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SYHO_PAIR_38")))
                new GameObject("Pair runner").AddComponent<TestPairPickups>();
        }
        IEnumerator Start(){
            yield return null;
            float end=Time.realtimeSinceStartup+115;
            string file=Environment.GetEnvironmentVariable("SYHO_PAIR_38");
            var g=GameManager.Instance;
            var c=g.Coop;
            bool guest=FarmCoop.Guest;
            g.Player.enabled=false;
            if(guest){
                while(!File.Exists(file) && Time.realtimeSinceStartup<end)yield return null;
                c.Join("127.0.0.1",File.ReadAllText(file));
            }else{
                if(!c.Ready)throw new Exception("Host offline");
                g.StartGame();
                File.WriteAllText(file+".tmp",c.Invite.Substring(c.Invite.Length-6));
                File.Move(file+".tmp",file);
            }
            while((!c.ConnectedToPartner || !g.Started) && Time.realtimeSinceStartup<end)yield return null;
            if(!c.ConnectedToPartner || !g.Started)throw new Exception("Offline "+c.Status);
            var d=g.Data;
            int level=guest?2:3;
            d.truck=d.traction=0;
            d.vibes=guest?2610222:4710111;
            g.Player.GetComponent<CharacterController>().enabled=false;
            g.Player.transform.position=new(-30.44f,.1f,-10);
            g.HUD.SetShop(true);
            if(g.DisplaySide!=4)throw new Exception("Store "+g.DisplaySide);
            for(int i=0;i<level;i++)g.BuyUpgrade(UpgradeType.Truck);
            g.HUD.SetShop(false);
            if(d.truck!=level || d.vibes!=(guest?222:111))throw new Exception("Purchase "+d.truck+" "+d.vibes);
            d.traction=guest?1:3;
            var t=g.World.Pickup;
            g.Player.transform.position=t.transform.TransformPoint(new Vector3(0,.12f,2));
            if(!t.Toggle(g))throw new Exception("Entry");
            t.RequestCut(true);
            if(!t.CutterOn)throw new Exception("Cutter toggle");
            float z=guest?88:132;
            t.transform.position=new Vector3(34,0,z);
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            while(Time.realtimeSinceStartup<end){
                var other=GameObject.Find("Partner pickup");
                if(other && Mathf.Abs(other.transform.position.z-(guest?132:88))<.1f &&
                    (int)c.GetType().GetField("truckLevel",flags).GetValue(c)==(guest?3:2) &&
                    (int)c.GetType().GetField("truckTires",flags).GetValue(c)==(guest?3:1) &&
                    (bool)c.GetType().GetField("partnerDriving",flags).GetValue(c) &&
                    t.Driving && d.truck==level && d.vibes==(guest?222:111)){
                    Debug.Log("PICKUPS PASS "+level+" "+d.vibes+" "+other.transform.position);
                    yield return new WaitForSecondsRealtime(6);
                    Application.Quit();yield break;
                }
                yield return null;
            }
            Debug.LogError("PICKUPS TIMEOUT");Application.Quit();
        }
    }
}
