using System.Collections.Generic;
using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class GardenBarrow : MonoBehaviour
    {
        readonly List<Object> owned=new();

        internal static GardenBarrow Park(Transform parent,Vector3 position)
        {
            var cart=new GameObject("Orchard wheelbarrow").AddComponent<GardenBarrow>();
            cart.transform.SetParent(parent,false);
            cart.transform.localPosition=position;
            cart.transform.localRotation=Quaternion.Euler(0,-39,0);
            cart.home=cart.transform.position;
            cart.Assemble();
            cart.contacts=cart.GetComponents<Collider>();
            return cart;
        }

        Vector3 home;
        Collider[] contacts;
        Transform tireRoot;
        readonly List<Transform> budLoad=new(), jointLoad=new();
        bool moving;
        public bool Near(Vector3 p)=>(p-home).sqrMagnitude<6.76f;
        public void Toggle(GameManager game)
        {
            var d=game.Data;
            if(game.World.Pickup.Driving)return;
            if(d.hauling<2)
            {
                game.HUD.Toast(game.Data.hauling==0?"Buy the bucket at the barn ledger first.":"Press F beside the wheelbarrow to buy it.");
                return;
            }
            if(!d.pushingBarrow && !Near(game.Player.transform.position))
            {
                game.HUD.Toast("Find the teal wheelbarrow beside the barn.");
                return;
            }
            if(d.pushingBarrow && (d.bud+d.goldenBud>GameManager.CrateSize(d.harvestCrate)+game.BucketBonus ||
                d.joints+d.goldenJoints>GameManager.CaseSize(d.jointCase)+game.BucketBonus))
            {
                game.HUD.Toast("Use the extra bud and joints before returning the wheelbarrow.");
                return;
            }
            d.pushingBarrow=!d.pushingBarrow;
            game.Notify();
            game.HUD.Toast(d.pushingBarrow?"Wheelbarrow ready. Double crate and case capacity.":"Wheelbarrow returned to the barn.");
            Follow(game);
        }

        void LateUpdate()
        {
            var game=GameManager.Instance;
            if(game && game.Player && game.Data!=null)Follow(game);
        }
        void Follow(GameManager game)
        {
            var d=game.Data;
            if(!d.pushingBarrow && !moving)return;
            if(moving!=d.pushingBarrow)
            {
                moving=d.pushingBarrow;
                foreach(var c in contacts)c.enabled=!moving;
            }
            if(!moving)transform.SetPositionAndRotation(home,Quaternion.Euler(0,-39,0));
            else
            {
                var player=game.Player.transform;
                Vector3 direction=player.forward;
                Vector3 target=player.position+direction*1.59f;
                if(game.InsideShop || game.World.Pickup.Driving)target=home;
                float travel=Vector3.Dot(target-transform.position,direction);
                tireRoot.Rotate(Vector3.up,-travel/.24f*Mathf.Rad2Deg,Space.Self);
                transform.SetPositionAndRotation(target,target==home?Quaternion.Euler(0,-39,0):player.rotation*Quaternion.Euler(0,-90,0));
            }
            void Load(List<Transform> cargo,int amount,int limit)
            {
                int count=moving?Mathf.CeilToInt(cargo.Count*(float)amount/limit):0;
                for(int i=0;i<cargo.Count;i++)
                    if(cargo[i].gameObject.activeSelf!=(i<count))cargo[i].gameObject.SetActive(i<count);
            }
            Load(budLoad,d.bud+d.goldenBud,game.HarvestCapacity);
            Load(jointLoad,d.joints+d.goldenJoints,game.JointCapacity);
        }

        void Assemble()
        {
            // The yard contact pass uses these shapes too. Leave the handle ends open.
            var body=gameObject.AddComponent<BoxCollider>();
            body.center=new(0,.58f,0);
            body.size=new(1.09f,.60f,.76f);
            var wheelContact=gameObject.AddComponent<BoxCollider>();
            wheelContact.center=new(.692f,.24f,0);
            wheelContact.size=new(.39f,.48f,.147f);
            var teal=FarmWorld.PbrMat(new Color(.052f,.49f,.46f),"equipment_enamel",.22f,.12f,Vector2.one);
            var steel=FarmWorld.Mat(new Color(.18f,.23f,.25f),.46f);
            var rubber=FarmWorld.Mat(new Color(.052f,.042f,.068f));
            var cream=FarmWorld.Mat(new Color(.92f,.73f,.42f),.23f);
            var lacquer=FarmWorld.Mat(new Color(.53f,.12f,.052f),.2f);
            owned.AddRange(new Object[]{teal,steel,rubber,cream,lacquer});
            // Fold the sheet over the lip, then descend to the floor of the pan.
            owned.Add(Shell(transform,"Enamel tray",teal,
                new Ring(.485f,-.39f,.26f,.238f,.115f),
                new Ring(.51f,-.465f,.325f,.303f,.145f),
                new Ring(.553f,-.48f,.383f,.337f,.16f),
                new Ring(.81f,-.575f,.667f,.441f,.225f),
                new Ring(.845f,-.592f,.705f,.457f,.246f),
                new Ring(.855f,-.61f,.726f,.476f,.258f),
                new Ring(.873f,-.61f,.726f,.476f,.258f),
                new Ring(.885f,-.595f,.71f,.46f,.246f),
                new Ring(.874f,-.574f,.687f,.443f,.232f),
                new Ring(.56f,-.455f,.368f,.318f,.16f),
                new Ring(.535f,-.42f,.315f,.283f,.12f),
                new Ring(.519f,-.368f,.25f,.22f,.105f)));
            var tire=ProceduralArt.BuildLatheMesh("Barrow tire",new Vector2[]{
                new(.125f,-.049f),new(.159f,-.065f),new(.203f,-.067f),new(.231f,-.046f),
                new(.24f,-.025f),new(.24f,.025f),new(.231f,.046f),new(.203f,.067f),
                new(.159f,.065f),new(.125f,.049f)},40);
            owned.Add(tire);
            Vector3 axle=new(.692f,.24f,0);
            var wheel=new GameObject("Pneumatic tire",typeof(MeshFilter),typeof(MeshRenderer));
            tireRoot=wheel.transform;
            var leaf=FarmWorld.PbrMat(new Color(.86f,1,.59f),"plant_bud",0,.003f,new(3,2));
            Mesh cluster=null;
            owned.Add(leaf);
            for(int i=0;i<12;i++)
            {
                float x=-.275f+i%4*.178f;
                var bud=PrimitivePart(transform,PrimitiveType.Sphere,"Bud",new(x,.678f+i/4*.114f,-.142f),new(.236f,.247f,.268f),leaf);
                var filter=bud.GetComponent<MeshFilter>();
                if(!cluster)
                {
                    cluster=Instantiate(filter.sharedMesh);
                    var points=cluster.vertices;
                    for(int j=0;j<points.Length;j++)
                    {
                        var q=points[j];
                        float noise=Mathf.Sin(21*q.x+5*q.y)*Mathf.Cos(14*q.z+6*q.y);
                        points[j]=q*(1+.22f*noise+.12f*Mathf.Sin(35*q.y+9*q.z));
                    }
                    cluster.vertices=points;
                    cluster.RecalculateNormals();
                    cluster.RecalculateBounds();
                    owned.Add(cluster);
                }
                filter.sharedMesh=cluster;
                bud.localRotation=Quaternion.Euler(i*27,0,i*31);
                var roll=new GameObject("Conical roll",typeof(MeshFilter),typeof(MeshRenderer)).transform;
                roll.SetParent(transform,false);
                roll.localPosition=new(x,.625f+i/4*.096f,.163f);
                roll.localScale=new(.69f,.29f,.69f);
                roll.GetComponent<MeshFilter>().sharedMesh=ProceduralArt.JointMesh;
                roll.GetComponent<MeshRenderer>().sharedMaterial=cream;
                PrimitivePart(roll,PrimitiveType.Cylinder,"Filter",new(0,-.43f,0),new(.053f,.086f,.053f),lacquer);
                PrimitivePart(roll,PrimitiveType.Cylinder,"Packed tip",new(0,.496f,0),new(.101f,.004f,.101f),leaf);
                roll.localRotation=Quaternion.Euler(90,i%3*4,0);
                bud.gameObject.SetActive(false);
                roll.gameObject.SetActive(false);
                budLoad.Add(bud);
                jointLoad.Add(roll);
            }
            wheel.transform.SetParent(transform,false);
            wheel.transform.localPosition=axle;
            wheel.transform.localRotation=Quaternion.Euler(90,0,0);
            wheel.GetComponent<MeshFilter>().sharedMesh=tire;
            wheel.GetComponent<MeshRenderer>().sharedMaterial=rubber;
            void Rod(string name,Vector3 a,Vector3 b,float diameter,Material mat)
            {
                PrimitivePart(transform,PrimitiveType.Cylinder,name,(a+b)*.5f,
                    new(diameter,(b-a).magnitude*.5f,diameter),mat).localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            }
            void Hub(string name,float width,float size,Material finish) =>
                Rod(name,axle-Vector3.forward*width,axle+Vector3.forward*width,size,finish);
            Hub("Rim",.057f,.275f,cream);
            Hub("Stamped hub",.065f,.215f,lacquer);
            Hub("Bearing",.097f,.088f,steel);
            Hub("Axle nut",.148f,.051f,cream);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Vector3 grip=new(-1.37f,.735f,sign*.374f);
                Vector3 fork=axle+Vector3.forward*(sign*.107f);
                Vector3 foot=new(-.534f,.029f,sign*.31f);
                var stand=gameObject.AddComponent<BoxCollider>();
                stand.center=foot+Vector3.up*.132f;
                stand.size=new(.14f,.32f,.058f);
                Vector3 rail=Vector3.Lerp(fork,grip,.55f);
                Rod("Chassis",fork,grip,.059f,steel);
                Rod("Grip",Vector3.Lerp(grip,fork,.115f),grip,.082f,lacquer);
                Rod("Ferrule",Vector3.Lerp(grip,fork,.13f),Vector3.Lerp(grip,fork,.115f),.077f,cream);
                Rod("Stand",rail,foot,.052f,steel);
                Rod("Brace",foot,Vector3.Lerp(fork,grip,.31f),.041f,steel);
                Rod("Foot",foot-Vector3.right*.073f,foot+Vector3.right*.073f,.059f,rubber);
                Rod("Tray support",Vector3.Lerp(fork,grip,.23f),new(.246f,.51f,sign*.17f),.06f,steel);
                for(int j=0;j<3;j++)
                    PrimitivePart(transform,PrimitiveType.Sphere,"Rivet",new(-.268f+j*.253f,.704f,sign*.398f),
                        new(.044f,.044f,.037f),cream);
            }
        }

        void OnDestroy()
        {
            foreach(var item in owned) Destroy(item);
        }
    }
}
