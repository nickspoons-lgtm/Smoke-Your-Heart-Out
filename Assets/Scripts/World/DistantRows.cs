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
        static int Patch(int index) => index / (FarmWorld.PlantsPerRow*Scale) * Width
            + index % FarmWorld.PlantsPerRow / Scale;

        // The nearest remaining root can be in a different row or across a large
        // cleared area. Visit the closest occupied block first, then only blocks
        // whose lower distance bound beats the best actual root so far.
        internal bool FindStanding(Vector3 eye, out Vector3 target)
        {
            const float dx=MillionPlantFieldRenderer.SpacingX, dz=MillionPlantFieldRenderer.SpacingZ;
            const int columns=FarmWorld.PlantsPerRow;
            float x=eye.x/dx+(columns-1)*.5f, z=(eye.z-FarmWorld.RowStart)/dz;
            float Bound(int i)
            {
                int c=i%Across*Tile, r=i/Across*Tile;
                float u=(x-Mathf.Clamp(x,c,c+Tile-1))*dx, v=(z-Mathf.Clamp(z,r,r+Tile-1))*dz;
                return u*u+v*v;
            }
            int first=-1, index=-1;
            float best=float.PositiveInfinity;
            for(int i=0;i<occupied.Length;i++)
            {
                if(occupied[i]==0) continue;
                float d=Bound(i);
                if(d<best) { first=i; best=d; }
            }
            target=default;
            if(first<0) return false;
            best=float.PositiveInfinity;
            for(int j=-1;j<occupied.Length;j++)
            {
                int tile=j<0?first:j;
                if(j==first || occupied[tile]==0 || Bound(tile)>best) continue;
                int start=tile/Across*Tile*columns+tile%Across*Tile;
                for(int row=0;row<Tile;row++)
                for(int col=0;col<Tile;col++)
                {
                    int i=start+row*columns+col;
                    if((alive[i>>5]&(1u<<(i&31)))==0) continue;
                    float u=(i%columns-x)*dx, v=(i/columns-z)*dz, d=u*u+v*v;
                    if(d<best) { best=d; index=i; }
                }
            }
            if(index<0) return false;
            target=new Vector3((index%columns-(columns-1)*.5f)*dx,0,FarmWorld.RowStart+index/columns*dz);
            return true;
        }

        readonly uint[] alive = new uint[(GameData.Goal+31)/32];
        readonly int[] occupied = new int[Across*Down];
        readonly Vector4[] tiles = new Vector4[Across*Down];
        readonly ComputeBuffer living = new((GameData.Goal+31)/32,4);
        readonly ComputeBuffer visible = new(Across*Down,16);
        readonly Material projection;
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
                cover[Patch(i)]++;
            }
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

        // Capture once with the real submeshes and lighting, before post processing.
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
            cover[Patch(index)]--;
            Revision++;
            changed=true;
        }

        public void Cull(Plane[] planes,MillionPlantFieldRenderer.PlantGrid roots,Camera camera)
        {
            count=0;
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
                tiles[count++]=new Vector4(root.x,root.z,first/Tile,root.y);
            }
            if(count>0)visible.SetData(tiles,0,0,count);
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
                if(count>0) draw.DrawProcedural(Matrix4x4.identity,projection,0,MeshTopology.Triangles,6*Tile*Tile,count);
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
            visible.Release();
            living.Release();
            atlas.Release();
            Object.Destroy(atlas);
            Object.Destroy(projection);
        }
    }
}
