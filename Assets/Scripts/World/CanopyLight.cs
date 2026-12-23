using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    // A fixed sunset makes the height of the first sunlit surface reusable between frames.
    // Collect off-camera casters too, so looking around never changes a row's shadow.
    internal sealed class CanopyLight
    {
        const int Size = 20;
        const int Resolution = 2048;
        readonly RenderTexture height, stamp;
        readonly CommandBuffer draw = new() { name = "Sunset canopy height" };
        readonly Material caster;
        readonly ComputeBuffer origins = new(1024,16);
        readonly Vector4[] batch = new Vector4[1024];
        Vector2 center;
        bool dirty = true;

        public CanopyLight()
        {
            caster = new Material(Resources.Load<Shader>("Shaders/CanopyHeight"));
            caster.enableInstancing = true;
            caster.SetBuffer("_Roots",origins);
            stamp = new RenderTexture(256,1152,0,RenderTextureFormat.R8,RenderTextureReadWrite.Linear)
            {
                name = "Projected leaf silhouette", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point
            };
            caster.SetTexture("_Stamp",stamp);
            height = new RenderTexture(Resolution,Resolution,0,RenderTextureFormat.R8,RenderTextureReadWrite.Linear)
            {
                name = "Local crop shade", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
        }

        public void Remove(Vector4 root)
        {
            if (Mathf.Abs(root.x-center.x)<14 && Mathf.Abs(root.z-center.y)<21) dirty=true;
        }

        public void Refresh(Vector3 eye, Mesh mesh, MillionPlantFieldRenderer.PlantGrid plants, int columns, float firstZ)
        {
            Vector2 focus = new(eye.x,eye.z);
            if (!dirty && height.IsCreated() && (focus-center).sqrMagnitude<4) return;
            float step = Size/(float)Resolution;
            center = new(Mathf.Round(eye.x/step)*step,Mathf.Round(eye.z/step)*step);
            dirty = false;
            float dz = MillionPlantFieldRenderer.SpacingZ, dx = MillionPlantFieldRenderer.SpacingX;
            int row = Mathf.RoundToInt((eye.z-firstZ)/dz);
            int col = Mathf.RoundToInt(eye.x/dx+(columns-1)*.5f);
            int count=0;
            // Light comes from +Z, slightly east. Allow nine metres for the top flowers.
            for(int r=Mathf.Max(0,row-12); r<=Mathf.Min(plants.Length/columns-1,row+20); r++)
            for(int c=Mathf.Max(0,col-13); c<=Mathf.Min(columns-1,col+16); c++)
            {
                Vector4 root = plants[r*columns+c];
                if (root.w>0) batch[count++] = root;
            }
            draw.Clear();
            // All plants use the exact same mesh. Project once, then composite
            // one narrow sun-aligned rectangle per living root on cache misses.
            if (!stamp.IsCreated())
            {
                stamp.Create();
                draw.SetRenderTarget(stamp);
                draw.ClearRenderTarget(false,true,Color.black);
                for(int i=0;i<mesh.subMeshCount;i++)
                    draw.DrawMesh(mesh,Matrix4x4.identity,caster,i,0);
            }
            draw.SetRenderTarget(height);
            draw.ClearRenderTarget(false,true,Color.black);
            draw.SetGlobalVector("_CanopyArea",new Vector4(center.x,center.y,1f/Size,1f/Resolution));
            if (count>0)
            {
                origins.SetData(batch,0,0,count);
                draw.DrawProcedural(Matrix4x4.identity,caster,1,MeshTopology.Triangles,6,count);
            }
            Graphics.ExecuteCommandBuffer(draw);
            Shader.SetGlobalTexture("_CanopyHeight",height);
        }

        public void Dispose()
        {
            Shader.SetGlobalVector("_CanopyArea",Vector4.zero);
            Shader.SetGlobalTexture("_CanopyHeight",Texture2D.blackTexture);
            draw.Release();
            origins.Release();
            stamp.Release();
            Object.Destroy(stamp);
            height.Release();
            Object.Destroy(height);
            Object.Destroy(caster);
        }
    }
}
