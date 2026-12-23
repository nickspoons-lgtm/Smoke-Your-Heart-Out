using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    // One shared 180 m ten-row mesh for the entire field. Close details are batched by
    // patch and follow the same ground profile, independent of harvest state.
    public sealed class WorkedEarth : MonoBehaviour
    {
        const int Rows = 10;
        const float Step = MillionPlantFieldRenderer.SpacingZ;
        const float HalfWidth = Step*.5f;
        const int Sections = 8;
        const int Length = 480;
        const float Stride = .375f;
        const float Patch = 12;
        const float Depth = Rows * Step;
        Mesh _ridges, _farRidges;
        readonly List<MeshFilter> _sections = new();
        readonly Mesh[] _patches = new Mesh[4];
        readonly MeshFilter[] _visible = new MeshFilter[25];
        int _lastX = int.MinValue, _lastZ = int.MinValue;
        Material _debris;

        static float Profile(int row, float x, float side)
        {
            float phase = x * (2*Mathf.PI/Patch);
            float rough = Mathf.PerlinNoise(7+Mathf.Cos(phase)*1.9f+side*.69f,row*3.85f+Mathf.Sin(phase)*1.9f);
            float lean = .12f*Mathf.Sin(phase*3+row*4.72f);
            float crest = Mathf.Clamp01(1-Mathf.Abs(side+lean)*1.05f);
            float shape = Mathf.SmoothStep(0,1,Mathf.Clamp01(crest*1.26f));
            float crumb = Mathf.PerlinNoise(4+Mathf.Cos(phase)*6+side*2,row*5+Mathf.Sin(phase)*6);
            return -.016f+shape*(.067f+.14f*rough)+crest*(crumb-.38f)*.084f;
        }

        static Mesh BuildRows(int length)
        {
            int stride = Sections+1;
            Vector3[] points = new Vector3[Rows*(length+1)*stride];
            Vector2[] uv = new Vector2[points.Length];
            var faces = new List<int>(Rows*length*Sections*6);
            for(int row=0;row<Rows;row++)
            for(int column=0;column<=length;column++)
            for(int section=0;section<=Sections;section++)
            {
                float x = (column-length/2)*(Length*Stride/length);
                float side = section*2f/Sections-1;
                float z = row*Step + side*HalfWidth;
                int i = (row*(length+1)+column)*stride + section;
                points[i] = new(x,Profile(row,x,side),z);
                uv[i] = new(x,z);
                if(column==length || section==Sections) continue;
                faces.Add(i); faces.Add(i+1); faces.Add(i+stride);
                faces.Add(i+stride); faces.Add(i+1); faces.Add(i+stride+1);
            }
            Mesh mesh = new Mesh { name="Ploughed earth "+length, vertices=points, uv=uv };
            mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public void Initialize(Material soil)
        {
            _ridges = BuildRows(Length);
            _farRidges = BuildRows(6);
            // Reuse furrows inside the camera range instead of building 21,000 sections.
            for(int row=0;row<190;row++)
            for(int segment=0;segment<13;segment++)
            {
                var batch = new GameObject($"Furrows {row} / {segment}",typeof(MeshFilter),typeof(MeshRenderer));
                batch.transform.SetParent(transform,false);
                batch.SetActive(false);
                var filter = batch.GetComponent<MeshFilter>();
                filter.sharedMesh = _farRidges;
                _sections.Add(filter);
                var surface = batch.GetComponent<MeshRenderer>();
                surface.sharedMaterial = soil;
                surface.shadowCastingMode = ShadowCastingMode.Off;
            }
            _debris = new Material(Resources.Load<Shader>("EarthDetails")) {name="Stubble and gravel"};
            for(int i=0;i<_patches.Length;i++) _patches[i] = Scatter(7919+i*457);
            for(int i=0;i<_visible.Length;i++)
            {
                var go = new GameObject("Field litter",typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(transform,false);
                _visible[i] = go.GetComponent<MeshFilter>();
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = _debris;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                go.SetActive(false);
            }
        }

        static Mesh Scatter(int seed)
        {
            var random = new System.Random(seed);
            float Range(float low,float high) => Mathf.Lerp(low,high,(float)random.NextDouble());
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c, Color tint)
            {
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
                colors.Add(tint); colors.Add(tint); colors.Add(tint);
            }
            for(int i=0;i<1100;i++)
            {
                int row = random.Next(Rows);
                float x = Range(0,Patch);
                float side = Range(-.93f,.93f);
                float s = (side+1)*Sections*.5f;
                float lo = Mathf.Floor(s)*2/Sections-1;
                float left = Mathf.Floor(x/Stride)*Stride;
                float dx = (x-left)/Stride, dz = s-Mathf.Floor(s);
                float hi = lo+2f/Sections;
                // Barycentric height on the exact triangle under the detail.
                float b = Profile(row,left,hi), c = Profile(row,left+Stride,lo);
                float y = dx+dz<1 ? Profile(row,left,lo)*(1-dx-dz)+c*dx+b*dz :
                    Profile(row,left+Stride,hi)*(dx+dz-1)+b*(1-dx)+c*(1-dz);
                Vector3 p = new(x,y-.005f,row*Step+side*HalfWidth);
                float a = Range(0,6.283f);
                Vector3 f = new(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 r = Vector3.Cross(Vector3.up,f);
                Vector3 up = Vector3.up;
                if(i<740)
                {
                    float size = Range(.017f,.061f);
                    Color clay = i%5==0 ? new Color(.54f,.49f,.42f) : new Color(.53f,.305f,.19f);
                    clay *= Range(.54f,1.38f);
                    Vector3 peak = p + up*(size*.62f+.009f) + f*size*.17f;
                    Vector3 Edge(float angle) => p + size*(f*Mathf.Cos(angle)+r*Mathf.Sin(angle)*.71f+up*.34f);
                    for(int j=0;j<6;j++)
                    {
                        Vector3 e = Edge(j*Mathf.PI/3), next = Edge((j+1)*Mathf.PI/3);
                        Vector3 down = up*(size+.016f);
                        Face(peak,e,next,clay*Range(.79f,1.16f));
                        Face(e,e-down,next,clay*.81f);
                        Face(next,e-down,next-down,clay*.81f);
                    }
                }
                else if(i<1000)
                {
                    float len = Range(.036f,.105f);
                    Color straw = Color.Lerp(new Color(.46f,.23f,.072f),new Color(.94f,.67f,.29f),Range(0,1));
                    Vector3 mid = p+up*.028f;
                    Face(p-f*len,mid-r*.009f,mid+r*.009f,straw);
                    Face(p+f*len,mid+r*.009f,mid-r*.009f,straw*.84f);
                }
                else if(i<1050)
                {
                    Color leaf = Color.Lerp(new Color(.68f,.21f,.032f),new Color(1,.72f,.09f),Range(0,1));
                    for(int k=-2;k<=2;k++)
                    {
                        Vector3 dir = f*Mathf.Cos(k*.5f)+r*Mathf.Sin(k*.5f);
                        Vector3 w = Vector3.Cross(dir,up)*.018f;
                        Vector3 mid = p+dir*.053f+up*.023f;
                        Vector3 tip = p+dir*(.143f-.026f*Mathf.Abs(k))+up*.021f;
                        Face(p,mid+w,tip,leaf);
                        Face(p,tip,mid-w,leaf*.74f);
                    }
                }
                else
                {
                    // Five narrow blades per volunteer tuft, olive at the base and lime at the tips.
                    for(int j=-2;j<=2;j++)
                    {
                        Vector3 dir = f*Mathf.Cos(j*1.26f)+r*Mathf.Sin(j*1.26f);
                        Vector3 w = Vector3.Cross(dir,up)*.013f;
                        Vector3 bend = p+dir*.025f+up*.043f;
                        Vector3 tip = p+dir*Range(.055f,.12f)+up*Range(.036f,.105f);
                        Color blade = Color.Lerp(new Color(.25f,.43f,.08f), new Color(.67f,.68f,.15f),Range(0,1));
                        Face(p,bend-w,bend+w,blade*.67f);
                        Face(bend+w,bend-w,tip,blade);
                    }
                }
            }
            var mesh = new Mesh {name="Pebbles, straw and field grass"};
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        void LateUpdate()
        {
            Camera eye = Camera.main;
            if(!eye || !_debris) return;
            Vector3 pos = eye.transform.position;
            int cx = Mathf.FloorToInt(pos.x/Patch);
            int cz = Mathf.FloorToInt((pos.z-FarmWorld.RowStart)/Depth);
            if(cx==_lastX && cz==_lastZ) return;
            _lastX=cx; _lastZ=cz;
            // Only the along-row tessellation changes. The row spacing and all
            // edge samples match, and even the coarse strip has a sculpted crest.
            int used=0;
            int center=Mathf.FloorToInt(pos.x/(Length*Stride));
            int half=Mathf.CeilToInt(FarmWorld.FieldWidth/(2*Length*Stride));
            for(int row=Mathf.Max(0,cz-94);row<=Mathf.Min(FarmWorld.CropRows/Rows-1,cz+94);row++)
            for(int segment=Mathf.Max(-half,center-6);segment<=Mathf.Min(half-1,center+6);segment++)
            {
                var section=_sections[used++];
                section.transform.localPosition=new((segment+.5f)*Length*Stride,0,FarmWorld.RowStart+row*Depth);
                if(!section.gameObject.activeSelf)section.gameObject.SetActive(true);
                var delta = pos-section.transform.position;
                bool near = Mathf.Abs(delta.x)<Length*Stride*.5f+70 && Mathf.Abs(delta.z-Depth*.5f)<Depth*.5f+70;
                Mesh wanted = near ? _ridges : _farRidges;
                if(section.sharedMesh!=wanted) section.sharedMesh=wanted;
            }
            while(used<_sections.Count && _sections[used].gameObject.activeSelf)
                _sections[used++].gameObject.SetActive(false);
            int index=0;
            for(int z=Mathf.Max(0,cz-2);z<=Mathf.Min(FarmWorld.CropRows/Rows-1,cz+2);z++)
            for(int x=cx-2;x<=cx+2;x++)
            {
                if(Mathf.Abs((x+.5f)*Patch)>FarmWorld.FieldWidth*.5f) continue;
                var origin = new Vector3(x*Patch,0,z*Depth+FarmWorld.RowStart);
                MeshFilter patch = _visible[index++];
                patch.transform.localPosition=origin;
                patch.sharedMesh = _patches[(x*17^z*31)&3];
                patch.gameObject.SetActive(true);
            }
            while(index<_visible.Length) _visible[index++].gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            Destroy(_ridges);
            Destroy(_farRidges);
            Destroy(_debris);
            foreach(var mesh in _patches) Destroy(mesh);
        }
    }
}
