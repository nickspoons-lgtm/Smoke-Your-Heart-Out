using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        Text connection,team;
        void CoopMenu(Transform title,Button play)
        {
            if(!FarmCoop.Enabled)
            {
                var host=CreateButton("Host farm",title,"Host co-op",new(.582f,.148f),new(.763f,.23f),Pine,Palette.Cream,27);
                var join=CreateButton("Join farm",title,"Join co-op",new(.779f,.148f),new(.96f,.23f),Pine,Palette.Cream,27);
                TitleOrnament.Plate(host,true);
                TitleOrnament.Plate(join,true);
                host.onClick.AddListener(()=>GameBootstrap.SwitchFarm(false));
                join.onClick.AddListener(()=>GameBootstrap.SwitchFarm(true));
                return;
            }
            var panel=CreatePanel("Local farm",title,Pine,new(.573f,.251f),new(.954f,.731f),default,default).transform;
            Text Label(string caption,int size,Color ink,float y)
            {
                var line=FieldText(panel,caption,size,ink,.06f,y,.94f,y+.116f);
                line.text=caption;
                return line;
            }
            Label(FarmCoop.Guest?"Join a farm":"Your co-op farm",41,Palette.Cream,.83f);
            Label("Friends can bet your vibes at the casino",24,Ochre,.714f);
            connection=Label("Starting...",23,Palette.Cream,.035f);
            if(!FarmCoop.Guest)
            {
                play.GetComponentInChildren<Text>().text="Enter farm";
                Label("Share your address and code with a friend.",23,Palette.Cream,.561f);
                Label("Shared field and smoke goal",25,Ochre,.355f);
                Label("Separate storage and upgrades   /   LAN",23,Palette.Cream,.234f);
            }
            else
            {
                play.gameObject.SetActive(false);
                InputField Entry(string caption,float y,int count)
                {
                    var box=CreatePanel(caption,panel,Palette.Cream,new(.43f,y),new(.94f,y+.113f),default,default);
                    var input=box.AddComponent<InputField>();
                    input.textComponent=CreateText(caption,box.transform,"",26,Pine,TextAnchor.MiddleLeft,FontStyle.Bold,new(.045f,0),new(.98f,1));
                    input.characterLimit=count;
                    Label(caption,24,Palette.Cream,y);
                    return input;
                }
                var address=Entry("Host address",.56f,15);
                var code=Entry("Farm code",.403f,6);
                code.contentType=InputField.ContentType.IntegerNumber;
                var connect=CreateButton("Connect",panel,"Join farm",new(.43f,.194f),new(.94f,.337f),Ochre,Pine,27);
                connect.onClick.AddListener(()=>GameManager.Instance.Coop.Join(address.text,code.text));
            }
            team=FieldText(_canvas.transform,"Co-op",24,Palette.Cream,.30f,.854f,.70f,.901f,TextAnchor.MiddleCenter);
        }

        void RefreshCoop(GameManager game)
        {
            var link=game.Coop;
            connection.text=FarmCoop.Guest || link.Closed ? link.Status:"Address and code     "+link.Invite;
            team.text=link.Closed?link.Status:!game.Started?"":!FarmCoop.Guest && (PauseOpen || !link.ConnectedToPartner)?
                "Invite    "+link.Invite:ShopOpen?"":$"Co-op    /    You smoked {game.Data.personalSmoked:N0}";
        }
    }
}
