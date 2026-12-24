using UnityEngine;

namespace SmokeYourHeartOut
{
    // The paper bends around its long axis. Both faces have separate normals.
    internal sealed class RollingSheet
    {
        const int Rows = 24, Columns = 12, Face = (Rows + 1) * (Columns + 1);
        readonly Vector3[] vertices = new Vector3[Face * 2];
        readonly Vector3[] normals = new Vector3[Face * 2];
        readonly Mesh sheet = new() { name = "Creased rolling paper" };
        readonly Mesh filling = new() { name = "Flower flakes" };
        readonly MeshRenderer paper;
        readonly Transform flakes;
        public Transform Root => paper.transform;

        static MeshRenderer Part(Transform parent, Mesh mesh, Material material)
        {
            var obj = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        public RollingSheet(Transform parent, Material stock)
        {
            paper = Part(parent, sheet, stock);
            var flower = FarmWorld.Mat(new Color(.94f,1f,.66f), 0,
                Resources.Load<Texture2D>("Textures/Generated/plant_bud/plant_bud_basecolor"),
                scale: Vector2.one);
            flakes = Part(Root, filling, flower).transform;
            BuildFlakes();
            var uv = new Vector2[Face * 2];
            var triangles = new int[Rows * Columns * 12];
            int k = 0;
            for (int side = 0; side < 2; side++)
            for (int j = 0; j <= Rows; j++)
            for (int i = 0; i <= Columns; i++)
            {
                int a = side * Face + j * (Columns + 1) + i;
                uv[a] = new Vector2((float)i / Columns, (float)j / Rows);
                if (i == Columns || j == Rows) continue;
                int b = a + 1, c = a + Columns + 1, d = c + 1;
                if (side == 0) (b,c) = (c,b);
                triangles[k++] = a; triangles[k++] = b; triangles[k++] = c;
                triangles[k++] = c; triangles[k++] = b; triangles[k++] = d;
            }
            sheet.MarkDynamic();
            Bend(0, 0, stock);
            sheet.uv = uv;
            sheet.triangles = triangles;
            sheet.bounds = new Bounds(Vector3.zero, new Vector3(.3f,.13f,.14f));
            Root.gameObject.SetActive(false);
        }

        void BuildFlakes()
        {
            var rng = new System.Random(8753);
            float Noise() => (float)rng.NextDouble() - .5f;
            const int count = 94;
            var points = new Vector3[count * 6];
            var uv = new Vector2[points.Length];
            var indices = new int[24 * count];
            int k = 0;
            for (int i = 0; i < count; i++)
            {
                int v = i * 6;
                float x = Noise() * .2f;
                var center = new Vector3(x, .013f + Noise() * .011f, Noise() * .023f);
                var spin = Quaternion.Euler(Noise()*90, Noise()*160, Noise()*80);
                var size = new Vector3(.014f,.009f,.008f) * (1f + Noise()*.9f);
                points[v] = center + spin * Vector3.up * size.y;
                points[v+1] = center - spin * Vector3.up * size.y;
                var offset = new Vector2(.5f + Noise()*.64f, .5f + Noise()*.64f);
                uv[v] = offset + Vector2.up * .13f; uv[v+1] = offset - Vector2.up * .13f;
                for (int j = 0; j < 4; j++)
                {
                    int a = v + 2 + j, b = v + 2 + (j + 1) % 4;
                    var axis = Quaternion.Euler(0,90*j,0) * Vector3.right;
                    points[a] = center + spin * Vector3.Scale(size, axis);
                    uv[a] = offset + new Vector2(axis.x,axis.z) * .15f;
                    indices[k++] = v; indices[k++] = a; indices[k++] = b;
                    indices[k++] = v+1; indices[k++] = b; indices[k++] = a;
                }
            }
            filling.vertices = points; filling.uv = uv; filling.triangles = indices;
            filling.RecalculateNormals();
        }

        public void Tint(Color tone)=>flakes.GetComponent<Renderer>().sharedMaterial.color=
            tone.a>0?tone:new Color(.94f,1,.66f);

        public void Bend(float wrap, float rock, Material stock)
        {
            if (paper.sharedMaterial != stock) paper.sharedMaterial = stock;
            flakes.localScale = new Vector3(1, 1f - .8f*wrap, 1f - .83f*wrap);
            flakes.localPosition = Vector3.up * (.0068f * wrap);
            for (int i = 0; i <= Columns; i++)
            {
                float x = (float)i / Columns;
                float fold = Mathf.Clamp01(wrap + .25f*wrap*(1-wrap)*(x-.5f));
                float arc = Mathf.Lerp(1.9f, 6.65f, fold);
                float radius = Mathf.Lerp(.1f, .078f - x*.022f, fold) / arc;
                for (int j = 0; j <= Rows; j++)
                {
                    int index = j*(Columns+1)+i;
                    float t = (float)j / Rows - .5f;
                    float angle = t*arc + rock*.14f*(1-fold);
                    float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
                    // Fine diagonal pressure folds follow each thumb as the paper closes.
                    float tuck = Mathf.Sin(51*x+3*t+rock*.74f);
                    float crease = (.0016f - .0013f*fold)*Mathf.Sin(i*3.2f+j*.23f)
                                 + .0013f*tuck*Mathf.Abs(t)*(1-fold);
                    float r = radius + crease + .001f*t;
                    vertices[index] = vertices[index+Face] = new Vector3((x-.5f)*.253f, radius-r*c, r*s);
                    normals[index] = new Vector3(0,c,-s);
                    normals[index+Face] = -normals[index];
                }
            }
            sheet.vertices = vertices;
            sheet.normals = normals;
        }

        public void Dispose()
        {
            Object.Destroy(sheet);
            Object.Destroy(filling);
            Object.Destroy(flakes.GetComponent<Renderer>().sharedMaterial);
        }
    }
}
