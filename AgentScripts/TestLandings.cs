using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.Paused || g.Player.enabled)throw new System.Exception("Pause preview");
var c=g.Player.GetComponent<CharacterController>();
var pos=c.transform.position;
var heights=new System.Collections.Generic.List<float>();
try
{
    Physics.SyncTransforms();
    foreach(var target in new Vector3[]{new(-33,8,-22),new(-42.4f,6,-23),new(-36,11.8f,-17.55f),new(-61,6,-25),new(-58.51f,7,-21.5f),new(-61,3.5f,-18.5f),new(-36,5,-59),new(-36,5,-62.5f)})
    {
        c.enabled=false;
        c.transform.position=new Vector3(target.x,16,target.z);
        c.enabled=true;
        for(int i=0;i<210;i++)
        {
            var flags=c.Move(Vector3.down*.09f);
            if((flags&CollisionFlags.Below)!=0)break;
        }
        for(int i=0;i<60;i++)c.Move(Vector3.down*.017f);
        if(!c.isGrounded || c.transform.position.y<target.y)throw new System.Exception("Missed "+target+" landed "+c.transform.position);
        heights.Add(c.transform.position.y);
    }
}
finally{c.enabled=false;c.transform.position=pos;}
string.Join(", ",heights)
