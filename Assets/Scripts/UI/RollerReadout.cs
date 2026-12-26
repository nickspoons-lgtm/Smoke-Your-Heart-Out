using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        Text hopperCount,trayCount,rollerState;
        RollingBench rollerBench;

        void BuildRollerReadout(Transform hud)
        {
            _rollerReadout=new GameObject("Roller readout",typeof(RectTransform));
            var root=(RectTransform)_rollerReadout.transform;
            root.SetParent(hud,false);
            SetRect(root,Vector2.zero,Vector2.one,default,default);
            _rollerShade=FieldIllustration.Add(root,-10,new(0,.64f),new(.348f,.887f));
            _rollerArt=FieldIllustration.Add(root,22,new(.019f,.735f),new(.086f,.826f));
            _rollerStatus=FieldText(root,"Roller title",26,Palette.Cream,.025f,.828f,.167f,.866f);
            _rollerStatus.text="Auto roller";
            _rollerSwitch=FieldText(root,"Roller power",24,Palette.Gold,.16f,.828f,.268f,.866f,TextAnchor.MiddleRight);
            _hopperLabel=FieldText(root,"Hopper",21,Palette.Cream,.092f,.791f,.176f,.824f);
            _trayLabel=FieldText(root,"Tray",21,Palette.Cream,.092f,.744f,.176f,.777f);
            _hopperLabel.text="Bud hopper";
            _trayLabel.text="Joint tray";
            hopperCount=FieldText(root,"Bud in hopper",21,Palette.Cream,.176f,.791f,.268f,.824f,TextAnchor.MiddleRight);
            trayCount=FieldText(root,"Joints in tray",21,Palette.Cream,.176f,.744f,.268f,.777f,TextAnchor.MiddleRight);
            _hopperMeter=FieldIllustration.Add(root,-6,new(.092f,.786f),new(.268f,.793f));
            _hopperMeter.color=Palette.LeafLight;
            _trayMeter=FieldIllustration.Add(root,-6,new(.092f,.739f),new(.268f,.746f));
            _trayMeter.color=Palette.Cream;
            rollerState=FieldText(root,"Roller activity",20,Palette.Gold,.014f,.699f,.091f,.737f,TextAnchor.MiddleCenter);
            _reserveStatus=FieldText(root,"Keep in backpack",20,Palette.Cream,.092f,.699f,.277f,.737f);
            _transferLabel=FieldText(root,"Transfers",21,Palette.Cream,.025f,.664f,.297f,.701f);
            _rollerKeys=FieldText(root,"Roller controls",22,Palette.Gold,.025f,.628f,.297f,.665f);
            _rollerReadout.SetActive(false);
        }

        void AnimateRoller(GameManager game)
        {
            int cap=Mathf.Max(game.RollerCapacity,1);
            if(!rollerBench)rollerBench=game.World.GetComponent<RollingBench>();
            _rollerArt.Roller(game.AutoProgress,rollerBench?rollerBench.WheelPhase:0,(game.RollerSupply*6+cap-1)/cap,
                (game.TrayLoad*4+cap-1)/cap,!game.Data.rollerOff,game.RollerRunning);
        }

        void RefreshRoller(GameManager game,bool near)
        {
            var data=game.Data;
            bool installed=data.autoRoller>0;
            if(_rollerReadout.activeSelf!=installed)_rollerReadout.SetActive(installed);
            if(!installed)return;
            int cap=game.RollerCapacity,bud=game.RollerSupply,joints=game.TrayLoad;
            bool paused=data.rollerOff;
            bool caseFull=data.joints+data.goldenJoints>=game.JointCapacity && joints>0;
            _rollerSwitch.text=paused?"[V]  Turn on":"[V]  Turn off";
            _rollerSwitch.color=paused?Palette.LeafLight:Palette.Gold;
            rollerState.text=paused?"Paused":joints>=cap?"Tray full":bud==0?"No bud":"Rolling";
            rollerState.color=game.RollerRunning?Palette.LeafLight:Palette.Gold;
            hopperCount.text=$"{bud:N0} / {cap:N0}";
            trayCount.text=$"{joints:N0} / {cap:N0}";
            _hopperMeter.Meter(bud,cap,bud>=cap);
            _trayMeter.Meter(joints,cap,joints>=cap);
            _reserveStatus.text=data.autoRoller<2?"":game.ReserveLabel=="None"?"[C]  Keep 0 bud in bag":
                $"[C]  Keep {game.ReservedBud:N0} bud in bag ({game.ReserveLabel})";
            bool automatic=data.autoRoller>=7;
            _transferLabel.text=caseFull?"Joint case full":!automatic || paused?"":
               data.autoRoller==7?"Auto-load on":"Auto-load and collection on";
            if(data.autoRoller<2 && caseFull)
            {
                _reserveStatus.text="Joint case full";
                _transferLabel.text="";
            }
            _rollerKeys.text=near?"[X]  Load bud      [Z]  Collect joints":"";
            if(FarmInput.Pad)
            {
                _rollerSwitch.text=_rollerSwitch.text.Replace("[V]","[Down]");
                _reserveStatus.text=_reserveStatus.text.Replace("[C]","[LS + Down]");
                _rollerKeys.text=near?"Right  Load bud    Left  Collect joints":"";
            }
            float y=_transferLabel.text==""?.664f:.628f;
            _rollerKeys.rectTransform.anchorMin=new(.025f,y);
            _rollerKeys.rectTransform.anchorMax=new(.297f,y+.036f);
            _rollerShade.rectTransform.anchorMin=new(0,y+(near?-.04f:0));
            AnimateRoller(game);
        }
    }
}
