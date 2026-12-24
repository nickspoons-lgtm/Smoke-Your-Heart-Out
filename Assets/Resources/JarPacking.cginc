// Each piece shares a single index and a safe drop height inside its jar.
// The mesh stays rigid through the fall, including the small rebound.
float4 _Packing;
void SettleStock(inout float4 position,float2 piece)
{
    if(_Packing.w<.5)return;
    if(piece.x>=_Packing.x){position.xyz=0;return;}
    if(piece.x<_Packing.y)return;
    float order=(piece.x-_Packing.y)/max(1,_Packing.x-_Packing.y-1);
    float age=_Time.y-_Packing.z-order*.21;
    if(age<0){position.xyz=0;return;}
    float h=max(0,piece.y);
    float t=age/(.105+.152*sqrt(h));
    float bounce=saturate((t-1)*2.8);
    position.y+=h*(max(0,1-t*t)+.079*4*bounce*(1-bounce));
    float a=(1-saturate(t))*(.4+.6*sin(piece.x*9.1));
    position.xz=mul(float2x2(cos(a),-sin(a),sin(a),cos(a)),position.xz);
}
