using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    // One bit per original field index. Draw a projection of the same plant
    // beyond mesh range, never a continuous green plane over harvested cells.
    internal sealed class DistantRows
    {
        const int Tile = 25;
        const int Across = FarmWorld.PlantsPerRow / Tile;
        const int Down = FarmWorld.CropRows / Tile;
        internal const int Scale=5, Width=FarmWorld.PlantsPerRow/Scale, Height=FarmWorld.CropRows/Scale;
        internal readonly byte[] cover = new byte[Width*Height];
        internal int Revision { get; private set; }
        internal int Remaining { get; private set; }
        static int Patch(int index) => index / (FarmWorld.PlantsPerRow*Scale) * Width
            + index % FarmWorld.PlantsPerRow / Scale;

        internal bool FindStanding(Vector3 eye,out Vector3 target)
        {
            int index=NearestAvailable(eye,null);
            target=index<0?default:new Vector3((index%FarmWorld.PlantsPerRow-(FarmWorld.PlantsPerRow-1)*.5f)*MillionPlantFieldRenderer.SpacingX,
                0,FarmWorld.RowStart+index/FarmWorld.PlantsPerRow*MillionPlantFieldRenderer.SpacingZ);
            return index>=0;
        }

        // Visit concentric tile borders. The closest edge of the unvisited
        // rectangle bounds every remaining root, even when starting off-field.
        internal int NearestAvailable(Vector3 eye,System.Collections.Generic.HashSet<int> reserved)
        {
            const float dx=MillionPlantFieldRenderer.SpacingX,dz=MillionPlantFieldRenderer.SpacingZ;
            const int cols=FarmWorld.PlantsPerRow;
            float x=eye.x/dx+(cols-1)*.5f,z=(eye.z-FarmWorld.RowStart)/dz;
            int cx=Mathf.Clamp(Mathf.FloorToInt(x/Tile),0,Across-1);
            int cz=Mathf.Clamp(Mathf.FloorToInt(z/Tile),0,Down-1);
            float best=float.PositiveInfinity;
            int found=-1;
            void Search(int c,int r)
            {
                if(c<0 || c>=Across || r<0 || r>=Down || occupied[r*Across+c]==0)return;
                int col=c*Tile,row=r*Tile;
                float u=(x-Mathf.Clamp(x,col,col+Tile-1))*dx;
                float v=(z-Mathf.Clamp(z,row,row+Tile-1))*dz;
                if(u*u+v*v>=best)return;
                for(int j=row;j<row+Tile;j++)
                {
                    float gap=(j-z)*dz;
                    if(gap*gap>=best)continue;
                    for(int k=col;k<col+Tile;k++)
                    {
                        int id=j*cols+k;
                        if((alive[id>>5]&(1u<<(id&31)))==0)continue;
                        float side=(k-x)*dx;
                        float distance=gap*gap+side*side;
                        if(distance>=best || (reserved!=null && reserved.Contains(id)))continue;
                        best=distance;found=id;
                    }
                }
            }
            for(int n=0;n<Mathf.Max(Across,Down);n++)
            {
                int left=cx-n,right=cx+n,low=cz-n,high=cz+n;
                for(int c=Mathf.Max(0,left);c<=Mathf.Min(Across-1,right);c++)
                {
                    Search(c,low);
                    if(n>0)Search(c,high);
                }
                for(int r=Mathf.Max(0,low+1);r<=Mathf.Min(Down-1,high-1);r++)
                {
                    Search(left,r);Search(right,r);
                }
                float edge=float.PositiveInfinity;
                if(left>0)edge=Mathf.Min(edge,(x-left*Tile+1)*dx);
                if(right<Across-1)edge=Mathf.Min(edge,((right+1)*Tile-x)*dx);
                if(low>0)edge=Mathf.Min(edge,(z-low*Tile+1)*dz);
                if(high<Down-1)edge=Mathf.Min(edge,((high+1)*Tile-z)*dz);
                if(edge*edge>=best)break;
            }
            return found;
        }

        readonly uint[] alive = new uint[(GameData.Goal+31)/32];
        readonly int[] occupied = new int[Across*Down];
        readonly Vector4[] tiles = new Vector4[Across*Down];
        readonly Vector4[] ordered = new Vector4[Across*Down];
        readonly int[] buckets = new int[128];
        readonly int[] depthBin = new int[Across*Down];
        readonly ComputeBuffer living = new((GameData.Goal+31)/32,4);
        readonly ComputeBuffer visible = new(Across*Down,16);
        readonly Material projection;
        readonly GraphicsBuffer corners=new(GraphicsBuffer.Target.Index,Tile*Tile*6,sizeof(ushort));
        readonly RenderTexture atlas;
        readonly CommandBuffer draw = new() { name="Distant standing crop" };
        Camera attached;
        int submitted=-1;
        bool changed=true;
        int count;

        static int Block(int index) => index / (FarmWorld.PlantsPerRow*Tile) * Across
            + index % FarmWorld.PlantsPerRow / Tile;

        public DistantRows(FarmWorld world,float meshRange)
        {
            for(int i=0;i<GameData.Goal;i++)
            {
                if(world.IsHarvested(i)) continue;
                alive[i>>5]|=1u<<(i&31);
                occupied[Block(i)]++;
                Remaining++;
                cover[Patch(i)]++;
            }
            // Each plant has four distinct corners. Share two across the diagonal.
            var indices=new ushort[Tile*Tile*6];
            for(int i=0;i<Tile*Tile;i++)
            {
                int j=i*6,v=i*4;
                indices[j]=indices[j+3]=(ushort)v;
                indices[j+1]=(ushort)(v+1);
                indices[j+2]=indices[j+4]=(ushort)(v+2);
                indices[j+5]=(ushort)(v+3);
            }
            corners.SetData(indices);
            projection=new Material(Resources.Load<Shader>("Shaders/DistantRows"));
            projection.SetBuffer("_Living",living);
            projection.SetBuffer("_Tiles",visible);
            projection.SetVector("_Grid",new Vector4(MillionPlantFieldRenderer.SpacingX,
                MillionPlantFieldRenderer.SpacingZ,FarmWorld.RowStart,meshRange));
            projection.SetVector("_Layout",new Vector4(FarmWorld.PlantsPerRow,Tile,MillionPlantFieldRenderer.TransitionWidth,2.16f));
            atlas=new RenderTexture(1024,1024,0,RenderTextureFormat.ARGB32)
            {
                name="Sixteen views of the field mesh",useMipMap=true,autoGenerateMips=false,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            projection.mainTexture=atlas;
        }

        // Capture unlit tissue once from the real submeshes. RowLight follows the live sky.
        // Orthographic views cover eight headings and two elevations.
        void Capture(Mesh mesh,Material[] finishes)
        {
            var subject=new GameObject("Crop reference",typeof(MeshFilter),typeof(MeshRenderer));
            var cameraObject=new GameObject("Crop projection camera",typeof(Camera));
            var source=new Material[finishes.Length];
            var image=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            try
            {
                atlas.Create();
                subject.layer=31;
                subject.transform.position=new Vector3(0,1600,0);
                subject.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=subject.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                for(int i=0;i<source.Length;i++)
                    source[i]=new Material(finishes[i]) { enableInstancing=false };
                renderer.sharedMaterials=source;
                var camera=cameraObject.GetComponent<Camera>();
                camera.enabled=false;
                camera.orthographic=true;
                camera.orthographicSize=1.08f;
                camera.aspect=1;
                camera.nearClipPlane=40;
                camera.farClipPlane=48;
                camera.cullingMask=1<<31;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=Color.clear;
                camera.allowHDR=false;
                camera.allowMSAA=false;
                camera.targetTexture=image;
                for(int i=0;i<16;i++)
                {
                    Quaternion view=Quaternion.Euler(i<8 ? 0 : 28,(i%8)*45,0);
                    camera.transform.SetPositionAndRotation(subject.transform.position+Vector3.up*.86f-view*Vector3.forward*44,view);
                    camera.Render();
                    Graphics.CopyTexture(image,0,0,0,0,256,256,atlas,0,0,i%4*256,i/4*256);
                }
                atlas.GenerateMips();
                camera.targetTexture=null;
            }
            finally
            {
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(image);
                subject.SetActive(false);
                Object.Destroy(subject);
                Object.Destroy(cameraObject);
                foreach(var m in source) if(m) Object.Destroy(m);
            }
        }

        public void Cut(int index)
        {
            alive[index>>5]&=~(1u<<(index&31));
            occupied[Block(index)]--;
            Remaining--;
            cover[Patch(index)]--;
            Revision++;
            changed=true;
        }

        public void Cull(Plane[] planes,MillionPlantFieldRenderer.PlantGrid roots,Camera camera)
        {
            count=0;
            System.Array.Clear(buckets,0,buckets.Length);
            Vector3 forward=camera.transform.forward;
            Vector3 extent=new((Tile-1)*MillionPlantFieldRenderer.SpacingX,0,(Tile-1)*MillionPlantFieldRenderer.SpacingZ);
            var bounds=new Bounds(default,extent+new Vector3(3,3,3));
            var eye=camera.transform.position;
            float distance=camera.farClipPlane;
            float dx=Tile*MillionPlantFieldRenderer.SpacingX, dz=Tile*MillionPlantFieldRenderer.SpacingZ;
            int x=Mathf.FloorToInt((eye.x+FarmWorld.FieldWidth*.5f)/dx);
            int z=Mathf.FloorToInt((eye.z-FarmWorld.RowStart)/dz);
            int rx=Mathf.CeilToInt(distance/dx)+1, rz=Mathf.CeilToInt(distance/dz)+1;
            for(int row=Mathf.Max(0,z-rz);row<=Mathf.Min(Down-1,z+rz);row++)
            for(int col=Mathf.Max(0,x-rx);col<=Mathf.Min(Across-1,x+rx);col++)
            {
                int i=row*Across+col;
                if(occupied[i]==0) continue;
                int first=i/Across*Tile*FarmWorld.PlantsPerRow+i%Across*Tile;
                Vector4 root=roots[first];
                bounds.center=(Vector3)root+extent*.5f+Vector3.up*.86f;
                if(!GeometryUtility.TestPlanesAABB(planes,bounds)) continue;
                // Full plot IDs exceed float precision. Tile origins are multiples of Tile.
                // Draw nearest tiles first so depth rejects hidden leaves before texture sampling.
                int bin=Mathf.Clamp((int)(Vector3.Dot(bounds.center-eye,forward)*.125f),0,buckets.Length-1);
                depthBin[count]=bin;
                buckets[bin]++;
                tiles[count++]=new Vector4(root.x,root.z,first/Tile,root.y);
            }
            for(int i=1;i<buckets.Length;i++)buckets[i]+=buckets[i-1];
            for(int i=count-1;i>=0;i--)ordered[--buckets[depthBin[i]]]=tiles[i];
            if(count>0)visible.SetData(ordered,0,0,count);
        }

        public void Draw(Camera view,Mesh mesh,Material[] finishes)
        {
            if (attached!=view)
            {
                if (attached) attached.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha,draw);
                attached=view;
                attached.AddCommandBuffer(CameraEvent.BeforeForwardAlpha,draw);
            }
            if (submitted!=count)
            {
                submitted=count;
                draw.Clear();
                if(count>0) draw.DrawProcedural(corners,Matrix4x4.identity,projection,0,MeshTopology.Triangles,6*Tile*Tile,count);
            }
            if(count==0)return;
            if(!atlas.IsCreated()) Capture(mesh,finishes);
            if(changed)
            {
                living.SetData(alive);
                changed=false;
            }
        }

        public void Dispose()
        {
            if(attached) attached.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha,draw);
            draw.Release();
            corners.Release();
            visible.Release();
            living.Release();
            atlas.Release();
            Object.Destroy(atlas);
            Object.Destroy(projection);
        }
    }
}
