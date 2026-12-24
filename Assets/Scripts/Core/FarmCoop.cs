using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace SmokeYourHeartOut
{
    // One trusted LAN partner. The host is the sole writer of plot availability.
    // Solo, host and guest never use each other's personal inventory.
    public sealed class FarmCoop : MonoBehaviour
    {
        public static bool Guest {get;private set;}=Array.IndexOf(Environment.GetCommandLineArgs(),"-farmJoin")>=0;
        public static bool Enabled {get;private set;}=Guest || Array.IndexOf(Environment.GetCommandLineArgs(),"-farmHost")>=0;
        internal static void Choose(bool guest){Enabled=true;Guest=guest;}
        public string Status=>message;
        public string Invite=>address+"     /     "+pin;
        public bool Closed=>closed;
        public bool ConnectedToPartner=>connected;
        string partnerId;
        public void Join(string ip,string code){address=ip;pin=code;Connect();}
        public bool Ready {get;private set;}
        public bool Waiting {get;private set;}
        const ushort Port=27942;
        const int Block=4096;
        enum Op:byte { Map,Welcome,Cuts,Pick,Grant,Profile,Progress,Pose,Raid,Stake,Funding,Settle }
        NetworkManager net;
        GameManager g;
        DayNightWeather weather;
        GameData partner;
        ulong peer;
        string address="127.0.0.1", pin="", message="";
        bool connected,joining,closed,receiving,ending;
        StrainLot pendingLot;
        int offset,unreported,serial,received,pendingBud,pendingGold,pendingBonus;
        float nextPose,nextProfile,nextProgress;
        string map,lastProfile;
        Vector3 goal;
        Quaternion heading;
        Transform buddy;
        int partnerLook=-1;
        internal bool HasPartnerPin=>connected && (buddy && buddy.gameObject.activeSelf || partnerDriving && remoteTruck && remoteTruck.gameObject.activeSelf);
        internal Vector3 PartnerPosition=>partnerDriving?truckGoal:goal;
        OrchardTruck remoteTruck;
        Vector3 truckGoal;
        Quaternion truckHeading;
        int truckLevel,truckTires;
        bool partnerDriving,partnerCutting;
        internal bool NearPartnerTruck(Vector3 p)=>remoteTruck && remoteTruck.gameObject.activeSelf && remoteTruck.Near(p);
        readonly Queue<int> cuts=new();

        void Start()
        {
            g=GameManager.Instance;
            weather=g.GetComponent<DayNightWeather>();
            Application.runInBackground=true;
            if(Guest)return;
            g.Data.partners??=new List<GameData.Partner>();
            pin=UnityEngine.Random.Range(100000,1000000).ToString();
            foreach(var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                if(ip.AddressFamily==AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip)){address=ip.ToString();break;}
            Connect();
        }

        void Connect()
        {
            if(joining || connected || closed)return;
            if(!IPAddress.TryParse(address.Trim(),out var ip) || ip.AddressFamily!=AddressFamily.InterNetwork || pin.Length!=6)
            { message="Enter an IPv4 address and six digits.";return; }
            joining=true;
            var obj=new GameObject("Farm network");
            net=obj.AddComponent<NetworkManager>();
            var transport=obj.AddComponent<UnityTransport>();
            transport.SetConnectionData(Guest?ip.ToString():"127.0.0.1",Port,Guest?null:"0.0.0.0");
            string identity=PlayerPrefs.GetString("FarmhandProfile","");
            if(Guest && identity.Length!=32)
            {
                identity=Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString("FarmhandProfile",identity);
                PlayerPrefs.Save();
            }
            net.NetworkConfig=new NetworkConfig {
                NetworkTransport=transport,EnableSceneManagement=false,ConnectionApproval=true,
                ConnectionData=System.Text.Encoding.ASCII.GetBytes(pin+identity),ProtocolVersion=44,TickRate=20
            };
            if(!Guest)net.ConnectionApprovalCallback=(req,res)=>{
                bool self=req.ClientNetworkId==NetworkManager.ServerClientId;
                string hello=System.Text.Encoding.ASCII.GetString(req.Payload);
                res.Approved=self || (!connected && !receiving && !g.RaidActive &&
                    hello.Length==38 && hello.Substring(0,6)==pin && Guid.TryParseExact(hello.Substring(6),"N",out _));
                if(!self && res.Approved)
                {
                    receiving=true;
                    partnerId=hello.Substring(6);
                    var entry=g.Data.partners.Find(slot=>slot.id==partnerId);
                    partner=entry==null?new GameData():JsonUtility.FromJson<GameData>(entry.profile);
                }
                res.CreatePlayerObject=false;
                res.Pending=false;
            };
            net.OnClientConnectedCallback+=Connected;
            net.OnClientDisconnectCallback+=Disconnected;
            if(!(Guest?net.StartClient():net.StartHost()))
            { closed=true;message="Connection failed. Restart co-op.";return; }
            net.CustomMessagingManager.OnUnnamedMessage+=Read;
            Ready=!Guest;
            message=Guest?"Connecting to farm...":"";
        }

        void Connected(ulong id)
        {
            if(!Guest && id==NetworkManager.ServerClientId)return;
            peer=Guest?NetworkManager.ServerClientId:id;
            connected=true;
            joining=false;
            receiving=false;
            if(!Guest)
            {
                cuts.Clear();
                map=g.World.ExportHarvestState();
                pendingLot=default;serial=offset=pendingBud=pendingGold=pendingBonus=0;
                g.HUD.Toast("Farmhand connected.");
            }
            else message="Loading the shared field...";
        }

        public int PartnerWallet { get; private set; }
        int lent,borrowed;
        System.Action<bool> pendingBet;

        internal void Borrow(int amount,System.Action<bool> reply)
        {
            if(!connected || !Ready || borrowed!=0 || pendingBet!=null || amount<1 || amount>PartnerWallet)
            {reply(false);return;}
            pendingBet=reply;
            Send(Op.Stake,w=>w.WriteValueSafe(amount));
        }
        internal void Settle(bool refund)
        {
            if(borrowed==0)return;
            borrowed=0;
            Send(Op.Settle,w=>w.WriteValueSafe(refund));
        }
        void CasinoMessage(Op op,FastBufferReader reader)
        {
            if(op==Op.Stake)
            {
                reader.ReadValueSafe(out int amount);
                // Wallet owner debits once. Never use the balance from the pose for payment.
                int paid=0;
                if(Ready && g.Started && !g.RaidActive && lent==0 && amount>0 && amount<=g.Data.vibes)
                {
                    lent=paid=amount;g.Data.vibes-=amount;
                    g.HUD.Toast($"Friend bet {amount:N0} of your vibes");
                    g.Notify();
                }
                Send(Op.Funding,w=>w.WriteValueSafe(paid));
            }
            else if(op==Op.Funding)
            {
                reader.ReadValueSafe(out int paid);
                if(pendingBet==null)return;
                var reply=pendingBet;pendingBet=null;
                borrowed=paid;
                reply(paid>0);
            }
            else if(lent>0)
            {
                reader.ReadValueSafe(out bool refund);
                if(refund)g.Data.vibes=(int)Math.Min(int.MaxValue,(long)g.Data.vibes+lent);
                g.HUD.Toast(refund?$"Friend returned {lent:N0} vibes":$"Friend lost {lent:N0} of your vibes");
                lent=0;
                g.Notify();
            }
            if(Guest)Profile();else g.SaveNow();
        }

        void Disconnected(ulong id)
        {
            if(!Guest && !connected){receiving=false;return;}
            if(!Guest && id!=peer)return;
            connected=false;
            PartnerWallet=lent=borrowed=0;
            var reply=pendingBet;pendingBet=null;reply?.Invoke(false);
            if(g.HUD.PlayingRoulette)g.HUD.CloseRoulette(g);
            if(buddy)buddy.gameObject.SetActive(false);
            if(remoteTruck)remoteTruck.gameObject.SetActive(false);
            if(!Guest)
            {
                map=null;
                SavePartner();
                partner=null;
                pendingLot=default;pendingBud=pendingGold=pendingBonus=0;
                g.HUD.Toast(g.SaveNow()?"Farmhand left. Progress saved.":"Farmhand left. Could not save the farm.");
                return;
            }
            Ready=false;closed=true;
            if(g.RaidActive)return;
            g.SetPaused(true);
            g.Player.enabled=false;
            message="Disconnected. Restart and select Join co-op.";
        }

        public void SavePartner()
        {
            if(Guest || partner==null)return;
            // The host retains grants until a guest inventory update acknowledges them.
            var prior=partner.bagLot;partner.bagLot.Add(pendingLot);
            partner.bud+=pendingBud;partner.goldenBud+=pendingGold;
            var entry=g.Data.partners.Find(slot=>slot.id==partnerId);
            if(entry==null){entry=new GameData.Partner{id=partnerId};g.Data.partners.Add(entry);}
            int savedVibes=partner.vibes;
            partner.vibes=(int)Math.Min(int.MaxValue,(long)savedVibes+pendingBonus);
            entry.profile=JsonUtility.ToJson(partner);
            partner.vibes=savedVibes;
            partner.bagLot=prior;
            partner.bud-=pendingBud;partner.goldenBud-=pendingGold;
        }

        void Send(Op op,Action<FastBufferWriter> write,bool pose=false)
        {
            if(!connected || !net || !net.IsListening)return;
            using var w=new FastBufferWriter(pose?48:5600,Allocator.Temp,65536);
            w.WriteValueSafe((byte)op);
            write(w);
            net.CustomMessagingManager.SendUnnamedMessage(peer,w,pose?NetworkDelivery.UnreliableSequenced:NetworkDelivery.ReliableFragmentedSequenced);
        }
        public void TrackCut(int index)
        {
            if(connected && !Guest)cuts.Enqueue(index);
        }
        int courier=-1;
        public void Request(Vector3 origin,float range,int limit,Vector3 forward,int robot=-1,int tool=0,int sector=0)
        {
            if(!Ready || Waiting || limit<=0)return;
            Waiting=true; courier=robot;
            Send(Op.Pick,w=>{w.WriteValueSafe(origin);w.WriteValueSafe(range);w.WriteValueSafe(limit);w.WriteValueSafe(forward);w.WriteValueSafe(tool);w.WriteValueSafe(sector);});
        }
        public void Smoked(int amount)
        {
            if(!Guest)return;
            unreported+=amount;
            nextProfile=0;
            if(g.Data.smoked>=GameData.Goal)Profile();
        }
        public void EndRaid()
        {
            if(ending || Guest)return;
            ending=true;
            Send(Op.Raid,w=>{});
        }
        internal void Profile()
        {
            if(!Guest || !Ready)return;
            var json=JsonUtility.ToJson(g.Data);
            if(lastProfile==json && unreported==0)return;
            Send(Op.Profile,w=>{w.WriteValueSafe(received);w.WriteValueSafe(unreported);w.WriteValueSafe(json,true);});
            lastProfile=json;unreported=0;
        }

        void Update()
        {
            if(net && net.IsListening)Shader.SetGlobalFloat("_FarmSkyClock",(float)net.ServerTime.Time);
            if(!connected || !net.IsListening)return;
            if(!Guest && map!=null)
            {
                for(int i=0;i<4 && offset<map.Length;i++)
                {
                    string part=map.Substring(offset,Math.Min(Block,map.Length-offset));
                    Send(Op.Map,w=>{w.WriteValueSafe(offset);w.WriteValueSafe(part,true);});
                    offset+=part.Length;
                }
                if(offset<map.Length)return;
                map=null;
                partner.harvested=g.Data.harvested;
                partner.smoked=g.Data.smoked;
                Send(Op.Welcome,w=>w.WriteValueSafe(JsonUtility.ToJson(partner),true));
            }
            if(!Ready)return;
            if(!Guest)
            {
                for(int j=0;j<4 && cuts.Count>0;j++)
                {
                    int size=Math.Min(1024,cuts.Count);
                    Send(Op.Cuts,w=>{w.WriteValueSafe(size);for(int i=0;i<size;i++)w.WriteValueSafe(cuts.Dequeue());});
                }
                if(Time.unscaledTime>=nextProgress)
                {
                    nextProgress=Time.unscaledTime+.1f;
                    Send(Op.Progress,w=>{w.WriteValueSafe(g.Data.harvested);w.WriteValueSafe(g.Data.smoked);w.WriteValueSafe(weather.WeatherName,true);});
                }
            }
            else if(Time.unscaledTime>=nextProfile){nextProfile=Time.unscaledTime+.3f;Profile();}
            if(g.Started && Time.unscaledTime>=nextPose)
            {
                nextPose=Time.unscaledTime+.05f;
                var pickup=g.World.Pickup;
                Send(Op.Pose,w=>{
                    w.WriteValueSafe(g.Player.transform.position);w.WriteValueSafe(g.Player.transform.eulerAngles.y);
                    w.WriteValueSafe(g.Data.vibes);w.WriteValueSafe(g.Data.outfit);w.WriteValueSafe(g.Data.truck);
                    if(g.Data.truck==0)return;
                    w.WriteValueSafe(pickup.transform.position);w.WriteValueSafe(pickup.transform.eulerAngles.y);
                    w.WriteValueSafe(g.Data.traction);w.WriteValueSafe(pickup.Driving);w.WriteValueSafe(pickup.Cutting);
                },true);
            }
            if(remoteTruck && remoteTruck.gameObject.activeSelf)
                remoteTruck.Mirror(truckGoal,truckHeading,truckLevel,truckTires,partnerDriving,partnerCutting,1-Mathf.Exp(-18*Time.unscaledDeltaTime));
            if(buddy && buddy.gameObject.activeSelf)
            {
                float f=1-Mathf.Exp(-16*Time.unscaledDeltaTime);
                buddy.position=Vector3.Lerp(buddy.position,goal,f);
                buddy.rotation=Quaternion.Slerp(buddy.rotation,heading,f);
            }
        }

        void Read(ulong sender,FastBufferReader r)
        {
            if(!connected || sender!=peer)return;
            r.ReadValueSafe(out byte code);
            var op=(Op)code;
            if(op==Op.Stake || op==Op.Funding || op==Op.Settle){CasinoMessage(op,r);return;}
            if(op==Op.Pose)
            {
                r.ReadValueSafe(out Vector3 p);r.ReadValueSafe(out float yaw);
                if(!(p.sqrMagnitude<1e9f && Mathf.Abs(yaw)<361))return;
                r.ReadValueSafe(out int wallet);PartnerWallet=Math.Max(0,wallet);
                r.ReadValueSafe(out int look);
                r.ReadValueSafe(out int level);
                if(level<0 || level>GameManager.MaxLevel(UpgradeType.Truck))return;
                if(level>0)
                {
                    r.ReadValueSafe(out Vector3 pos);r.ReadValueSafe(out float angle);
                    r.ReadValueSafe(out int tires);r.ReadValueSafe(out bool driving);r.ReadValueSafe(out bool cutting);
                    if(!(pos.sqrMagnitude<1e9f && Mathf.Abs(angle)<361) || tires<0 || tires>4)return;
                    truckLevel=level;truckTires=tires;truckGoal=pos;truckHeading=Quaternion.Euler(0,angle,0);
                    partnerDriving=driving;partnerCutting=cutting;
                    bool first=!remoteTruck || !remoteTruck.gameObject.activeSelf;
                    if(!remoteTruck)remoteTruck=OrchardTruck.Partner(transform,!Guest);
                    if(first)
                    {
                        remoteTruck.gameObject.SetActive(true);
                        remoteTruck.Mirror(pos,truckHeading,level,tires,driving,cutting,1);
                    }
                    if(driving){if(buddy)buddy.gameObject.SetActive(false);return;}
                }
                else {partnerDriving=false;if(remoteTruck)remoteTruck.gameObject.SetActive(false);}
                goal=p;heading=Quaternion.Euler(0,yaw,0);
                if(!buddy){buddy=Farmhand.Create(transform,Guest,player:true);partnerLook=-1;}
                if(partnerLook!=look){FarmerStyle.Apply(buddy.GetComponent<Farmhand>(),look);partnerLook=look;}
                if(!buddy.gameObject.activeSelf){buddy.position=p;buddy.gameObject.SetActive(true);}
                return;
            }
            if(op==Op.Raid)
            {
                if(Guest && !ending)
                {
                    ending=true;
                    g.Data.smoked=GameData.Goal;
                    g.BeginRaid("Step away from the farm!");
                }
                return;
            }
            if(!Guest){HandleRequest(op,r);return;}
            switch(op)
            {
                case Op.Map:
                    r.ReadValueSafe(out int start);
                    r.ReadValueSafe(out string part,true);
                    byte[] bytes=Convert.FromBase64String(part);
                    for(int j=0;j<bytes.Length;j++)
                        if(bytes[j]!=0)for(int bit=0;bit<8;bit++)
                            if((bytes[j]&(1<<bit))!=0)g.World.RemoteCut((start/4*3+j)*8+bit);
                    message=$"Loading field   {(start+part.Length)*100/(((GameData.Goal+7)/8+2)/3*4)}%";
                    break;
                case Op.Welcome:
                    r.ReadValueSafe(out string data,true);
                    JsonUtility.FromJsonOverwrite(data,g.Data);
                    Ready=true;message="";
                    g.HUD.StartGameFromUI();
                    g.Player.transform.position+=Vector3.right*2;
                    break;
                case Op.Cuts:
                    r.ReadValueSafe(out int count);
                    for(int i=0;i<count;i++){r.ReadValueSafe(out int index);g.World.RemoteCut(index);}
                    break;
                case Op.Grant:
                    r.ReadValueSafe(out received);
                    r.ReadValueSafe(out int regular);r.ReadValueSafe(out int rare);r.ReadValueSafe(out Vector3 point);
                    r.ReadValueSafe(out int bonus);
                    r.ReadValueSafe(out StrainLot lot);
                    g.CreditStrain(bonus);
                    Waiting=false;
                    if(courier<=-2)
                    {
                        var tank=g.Data.Tank(-2-courier);
                        tank.bud+=regular;
                        tank.lot.Add(lot);
                        g.Data.goldenBud+=rare;
                        courier=-1;
                        g.Notify();
                        break;
                    }
                    if(courier>=0)
                    {
                        g.Data.EnsureCargo();
                        g.Data.cargoLots[courier].Add(lot);
                        g.Data.loads[courier]+=regular;
                        g.Data.rareLoads[courier]+=rare;
                        courier=-1;
                        g.Notify();
                        break;
                    }
                    g.Data.bagLot.Add(lot);
                    g.Data.bud+=regular;g.Data.goldenBud+=rare;
                    if(regular+rare>0)
                    {
                        g.HUD.ShowHarvest(point,regular+rare,rare>0);
                        JuiceSystem.Instance.PlayHarvest(g.Data.harvesting>GameManager.ForkLimit);
                        JuiceSystem.Instance.LeafBurst(point+Vector3.up,10,rare>0);
                        g.Notify();
                    }
                    Profile();
                    break;
                case Op.Progress:
                    r.ReadValueSafe(out g.Data.harvested);
                    r.ReadValueSafe(out int shared);
                    g.Data.smoked=Mathf.Max(shared,g.Data.smoked);
                    r.ReadValueSafe(out string conditions,true);
                    if(weather.WeatherName!=conditions)weather.SetWeather(conditions);
                    break;
            }
        }

        void HandleRequest(Op op,FastBufferReader r)
        {
            if(op==Op.Profile)
            {
                r.ReadValueSafe(out int ack);r.ReadValueSafe(out int amount);r.ReadValueSafe(out string json,true);
                var state=JsonUtility.FromJson<GameData>(json);
                if(state==null || state.harvestCrate<0 || state.harvestCrate>8 || state.bud<0 || state.vibes<0)return;
                state.partners=null;state.harvestedField=null;
                bool changed=state.outfitChosen && (!partner.outfitChosen || partner.outfit!=state.outfit);
                partner=state;
                if(ack==serial){pendingLot=default;pendingBud=pendingGold=pendingBonus=0;}
                if(changed && g.Started)g.SaveNow();
                if(amount>0 && amount<=100000)
                {
                    g.CreditProgress(amount,"Step away from the farm!",true);
                    g.Notify();
                }
            }
            if(op!=Op.Pick || g.RaidActive || map!=null)return;
            r.ReadValueSafe(out Vector3 origin);r.ReadValueSafe(out float radius);
            r.ReadValueSafe(out int limit);r.ReadValueSafe(out Vector3 forward);
            r.ReadValueSafe(out int tool);
            r.ReadValueSafe(out int sector);
            if(sector< -1 || sector>1 || (sector!=0 && forward!=Vector3.zero))return;
            if(tool<0 || tool>8 || (forward==Vector3.zero && tool!=0))return;
            if(!(origin.sqrMagnitude<1e9f && forward.sqrMagnitude<1.1f && radius>0 && radius<=(forward==Vector3.zero?26:GameManager.HarvestRange(tool)+GameManager.ReachBonus(5)) && limit>=1 && limit<=1500))return;
            int count=g.World.HarvestBatch(origin,radius,limit,out var pos,out int gold,forward,tool,sector);
            g.Data.harvested+=count;
            int reward=g.World.HarvestBonus;
            var lot=g.World.CutLot;pendingLot.Add(lot);
            pendingBonus+=reward;
            pendingBud+=count-gold;pendingGold+=gold;serial++;
            Send(Op.Grant,w=>{w.WriteValueSafe(serial);w.WriteValueSafe(count-gold);w.WriteValueSafe(gold);w.WriteValueSafe(pos);w.WriteValueSafe(reward);w.WriteValueSafe(lot);});
            g.Notify();
        }

        void OnApplicationQuit()
        {
            if(Guest && Ready)Profile();
        }
        void OnDestroy()
        {
            if(!net)return;
            net.OnClientConnectedCallback-=Connected;
            net.OnClientDisconnectCallback-=Disconnected;
            if(net.IsListening)net.Shutdown();
        }
    }
}
