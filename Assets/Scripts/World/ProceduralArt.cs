using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public static class ProceduralArt
    {
        private static Mesh _plantMesh;
        internal static Mesh CloseFlowers { get; private set; }
        private static Mesh _roundedBoxMesh;
        private static Mesh _jointMesh;
        private static Sprite _roundedSprite;
        private static Sprite _ticketSprite;
        private static Texture2D _softParticle;
        private static Texture2D _rainTexture;
        private static Texture2D _leafParticle;
        private static readonly Dictionary<string, Texture2D> LoadedTextures = new();

        public static Mesh PlantMesh => _plantMesh != null ? _plantMesh : _plantMesh = BuildPlantMesh();
        public static Mesh RoundedBoxMesh => _roundedBoxMesh != null ? _roundedBoxMesh : _roundedBoxMesh = BuildRoundedBoxMesh();
        public static Mesh JointMesh => _jointMesh != null ? _jointMesh : _jointMesh = BuildLatheMesh("Hand Rolled Tapered Joint", new[]
        {
            new Vector2(0,-.52f),new Vector2(.025f,-.515f),new Vector2(.026f,-.346f),
            new Vector2(.029f,-.30f),new Vector2(.043f,.018f),new Vector2(.061f,.427f),
            new Vector2(.062f,.466f),new Vector2(.059f,.492f),new Vector2(0,.496f)
        }, 40);


        internal static Mesh BuildLatheMesh(string meshName, Vector2[] profile, int sides)
        {
            int rings = profile.Length;
            Vector3[] vertices = new Vector3[rings * sides];
            Vector3[] normals = new Vector3[vertices.Length];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[(rings - 1) * sides * 6];
            for (int ring = 0; ring < rings; ring++)
            {
                Vector2 previous = profile[Mathf.Max(0, ring - 1)];
                Vector2 next = profile[Mathf.Min(rings - 1, ring + 1)];
                Vector2 tangent = (next - previous).normalized;
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * Mathf.PI * 2f / sides;
                    Vector3 radial = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    int index = ring * sides + side;
                    vertices[index] = radial * profile[ring].x + Vector3.up * profile[ring].y;
                    normals[index] = (radial * tangent.y + Vector3.up * -tangent.x).normalized;
                    uv[index] = new Vector2(side / (float)sides, ring / (float)(rings - 1));
                }
            }
            int triangle = 0;
            for (int ring = 0; ring < rings - 1; ring++)
            for (int side = 0; side < sides; side++)
            {
                int a = ring * sides + side;
                int b = ring * sides + (side + 1) % sides;
                int c = a + sides;
                int d = b + sides;
                triangles[triangle++] = a; triangles[triangle++] = c; triangles[triangle++] = b;
                triangles[triangle++] = b; triangles[triangle++] = c; triangles[triangle++] = d;
            }
            Mesh mesh = new() { name = meshName, vertices = vertices, normals = normals, uv = uv, triangles = triangles };
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }

        public static Texture2D LoadTexture(string resourcePath)
        {
            if (LoadedTextures.TryGetValue(resourcePath, out Texture2D cached)) return cached;
            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture != null) LoadedTextures[resourcePath] = texture;
            return texture;
        }

        public static Sprite RoundedSprite
        {
            get
            {
                if (_roundedSprite != null) return _roundedSprite;
                const int size = 48;
                const float radius = 11f;
                Texture2D texture = new(size, size, TextureFormat.RGBA32, false) { name = "Rounded UI Panel", filterMode = FilterMode.Bilinear };
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x - (size - 1) * .5f) - ((size - 1) * .5f - radius), 0f);
                    float dy = Mathf.Max(Mathf.Abs(y - (size - 1) * .5f) - ((size - 1) * .5f - radius), 0f);
                    float alpha = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                    texture.SetPixel(x, y, Palette.WithAlpha(Palette.WhiteModulator, alpha));
                }
                texture.Apply();
                _roundedSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
                _roundedSprite.name = "Rounded UI Sprite";
                return _roundedSprite;
            }
        }

        public static Sprite TicketSprite
        {
            get
            {
                if (_ticketSprite != null) return _ticketSprite;
                const int size = 64, cut = 8;
                Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
                {
                    name = "Screen Printed Evidence Ticket",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int left = x, right = size - 1 - x, bottom = y, top = size - 1 - y;
                    bool clipped = left + bottom < cut || right + bottom < cut || left + top < cut || right + top < cut;
                    bool nick = (x == 0 || x == size - 1 || y == 0 || y == size - 1) && ((x * 17 + y * 29) % 13 == 0);
                    float alpha = clipped || nick ? 0f : 1f;
                    texture.SetPixel(x, y, Palette.WithAlpha(Palette.WhiteModulator, alpha));
                }
                texture.Apply();
                _ticketSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
                _ticketSprite.name = "Clipped Evidence Ticket UI Sprite";
                return _ticketSprite;
            }
        }

        public static Texture2D SoftParticleTexture
        {
            get
            {
                if (_softParticle != null) return _softParticle;
                const int size = 64;
                _softParticle = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Soft Smoke Puff", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f);
                    float wobble = Mathf.Sin(p.x * 8f) * Mathf.Sin(p.y * 7f) * .035f;
                    float a = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(p.magnitude + wobble));
                    a *= a;
                    _softParticle.SetPixel(x, y, Palette.WithAlpha(Palette.WhiteModulator, a));
                }
                _softParticle.Apply();
                return _softParticle;
            }
        }

        public static Texture2D RainTexture
        {
            get
            {
                if (_rainTexture != null) return _rainTexture;
                const int width = 16, height = 64;
                _rainTexture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "Painted Rain Streak", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float horizontal = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs((x + .5f) / width * 2f - 1f)), 8f);
                    float vertical = Mathf.Sin((y + .5f) / height * Mathf.PI);
                    _rainTexture.SetPixel(x, y, Palette.WithAlpha(Palette.WhiteModulator, horizontal * vertical * .86f));
                }
                _rainTexture.Apply();
                return _rainTexture;
            }
        }

        public static Texture2D LeafParticleTexture
        {
            get
            {
                if (_leafParticle != null) return _leafParticle;
                const int size = 64;
                _leafParticle = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Leaf Confetti", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = (x + .5f) / size * 2f - 1f;
                    float py = (y + .5f) / size * 2f - 1f;
                      float t = py*.5f+.5f;
                      float blade = Mathf.Abs(px-.14f*Mathf.Sin(t*Mathf.PI));
                      float width = Mathf.Sin(t*Mathf.PI)*(.35f+.095f*Mathf.Repeat(t*7,1));
                      float alpha = Mathf.SmoothStep(0,1,Mathf.Clamp01((width-blade)*24f+.5f));
                      float vein = Mathf.Abs(Mathf.Repeat(t*7-blade*3,1)-.5f);
                      float value = blade<.027f || vein<.08f ? 1f : .66f+.22f*t;
                      _leafParticle.SetPixel(x,y,new Color(value,value,value,alpha));
                }
                _leafParticle.Apply();
                return _leafParticle;
            }
        }

        public static Texture2D PaintedTexture(string name, Color baseColor, Color fleck, int seed, bool veins = false)
        {
            const int size = 64;
            Texture2D texture = new(size, size, TextureFormat.RGB24, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, anisoLevel = 1 };
            var random = new System.Random(seed);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float broad = Mathf.PerlinNoise((x + seed * 13) * .075f, (y + seed * 7) * .075f) - .5f;
                float fine = (float)random.NextDouble() - .5f;
                Color color = Color.Lerp(baseColor * .78f, baseColor * 1.12f, Mathf.Clamp01(.55f + broad * .55f + fine * .12f));
                if (veins && (Mathf.Abs(x - size / 2) < 2 || ((x + y * 2) % 29 == 0))) color = Color.Lerp(color, fleck, .35f);
                else if (random.NextDouble() < .035) color = Color.Lerp(color, fleck, .45f);
                texture.SetPixel(x, y, color);
            }
            texture.Apply(true);
            return texture;
        }

        private static Mesh BuildPlantMesh()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var stemTriangles = new List<int>();
            var leafTriangles = new List<int>();
            var budTriangles = new List<int>();
            var heads = new FlowerHeads();
            void Flower(Vector3 center,float scale)
            {
                AddBudCluster(vertices,normals,uv,budTriangles,center,scale);
                heads.Add(center,scale);
            }

            AddBranch(vertices, normals, uv, stemTriangles, new Vector3(0, -.14f, 0), new Vector3(0, 1.56f, 0), .025f, .009f, 7);
            for (int level = 0; level < 7; level++)
            {
                float y = .35f + level * .175f;
                float reach = .46f - level * .018f;
                float yaw = level * 53f;
                for (int arm = 0; arm < 3; arm++)
                {
                    // Stagger the nodes within each whorl. All instances still share this one mesh.
                    float phase = level * 2.4f + arm * 2.0944f;
                    float armYaw = yaw + arm * 120f + 12f * Mathf.Sin(phase);
                    float radians = armYaw * Mathf.Deg2Rad;
                    Vector3 node = Vector3.up * (y - .035f + .034f*Mathf.Sin(phase));
                    float slope = .33f + level*.023f + .15f*Mathf.Cos(phase);
                    Vector3 direction = new(Mathf.Sin(radians), slope, Mathf.Cos(radians));
                    Vector3 branchEnd = node + direction * (reach * (.59f+.08f*Mathf.Sin(phase)));
                    AddBranch(vertices, normals, uv, stemTriangles, node, branchEnd, .009f, .004f, 5);
                    AddPalmLeaf(vertices, normals, uv, stemTriangles, leafTriangles, branchEnd, armYaw+17f*Mathf.Cos(phase),
                        reach*(1.05f+.055f*Mathf.Sin(phase*1.6f)), .23f*Mathf.Cos(phase*2.1f)+.033f*(level-3));
                    if (level >= 4) Flower(branchEnd + Vector3.up * .024f, (.044f + level * .005f)*(1+.17f*Mathf.Cos(phase)));
                }
            }
            Flower(new Vector3(0, 1.56f, 0), .115f);
            Flower(new Vector3(0, 1.4f, 0), .085f);
            for(int fan=0;fan<4;fan++)
                AddPalmLeaf(vertices, normals, uv, stemTriangles, leafTriangles, new Vector3(0, 1.47f+fan*.016f, 0), fan*97f, .205f);
            AddPalmLeaf(vertices, normals, uv, stemTriangles, leafTriangles, new Vector3(0, 1.36f, 0), 18f, .32f);
            AddPalmLeaf(vertices, normals, uv, stemTriangles, leafTriangles, new Vector3(0, 1.3f, 0), 146f, .29f);

            Mesh mesh = new() { name = "Botanical Cannabis Plant Rebuilt From Scratch", indexFormat = IndexFormat.UInt32, subMeshCount = 3 };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv);
            mesh.SetTriangles(stemTriangles, 0); mesh.SetTriangles(leafTriangles, 1); mesh.SetTriangles(budTriangles, 2);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            CloseFlowers=heads.Bake();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static Mesh BuildRoundedBoxMesh()
        {
            const int segments = 5;
            const float half = .5f, radius = .14f, inner = half - radius;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            Vector3[] faceNormals = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
            Vector3[] faceU = { Vector3.right, Vector3.left, Vector3.back, Vector3.forward, Vector3.right, Vector3.right };
            Vector3[] faceV = { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.back, Vector3.forward };

            for (int face = 0; face < faceNormals.Length; face++)
            {
                int start = vertices.Count;
                for (int y = 0; y <= segments; y++)
                for (int x = 0; x <= segments; x++)
                {
                    float px = x / (float)segments - .5f;
                    float py = y / (float)segments - .5f;
                    Vector3 cube = faceNormals[face] * half + faceU[face] * px + faceV[face] * py;
                    Vector3 core = new(Mathf.Clamp(cube.x, -inner, inner), Mathf.Clamp(cube.y, -inner, inner), Mathf.Clamp(cube.z, -inner, inner));
                    Vector3 delta = cube - core;
                    Vector3 normal = delta.sqrMagnitude > .00001f ? delta.normalized : faceNormals[face];
                    vertices.Add(core + normal * radius);
                    normals.Add(normal);
                    uv.Add(new Vector2(x / (float)segments, y / (float)segments));
                }
                int row = segments + 1;
                for (int y = 0; y < segments; y++)
                for (int x = 0; x < segments; x++)
                {
                    int a = start + y * row + x, b = a + 1, c = a + row, d = c + 1;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(b); triangles.Add(d); triangles.Add(c);
                }
            }

            Mesh mesh = new() { name = "Shared Beveled Cartoon Box" };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            // Keep CPU data for runtime castings, including the workshop built in Start.
            return mesh;
        }

        private static void AddPrism(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 center, float radius, float halfHeight, int sides)
        {
            int start = v.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                Vector3 normal = new(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(center + normal * radius + Vector3.down * halfHeight); n.Add(normal); uv.Add(new Vector2(i / (float)sides, 0));
                v.Add(center + normal * radius * .72f + Vector3.up * halfHeight); n.Add(normal); uv.Add(new Vector2(i / (float)sides, 1));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = start + i * 2, b = start + ((i + 1) % sides) * 2;
                t.Add(a); t.Add(a + 1); t.Add(b + 1); t.Add(a); t.Add(b + 1); t.Add(b);
            }
        }

        private static void AddBranch(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 startPoint, Vector3 endPoint, float startRadius, float endRadius, int sides)
        {
            Vector3 axis = (endPoint - startPoint).normalized;
            Vector3 tangent = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized;
            Vector3 bitangent = Vector3.Cross(axis, tangent).normalized;
            int start = v.Count;
            for (int i = 0; i < sides; i++)
            {
                float angle = i / (float)sides * Mathf.PI * 2f;
                Vector3 normal = tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle);
                v.Add(startPoint + normal * startRadius); n.Add(normal); uv.Add(new Vector2(i / (float)sides, 0));
                v.Add(endPoint + normal * endRadius); n.Add(normal); uv.Add(new Vector2(i / (float)sides, 1));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = start + i * 2, b = start + ((i + 1) % sides) * 2;
                t.Add(a); t.Add(a + 1); t.Add(b + 1); t.Add(a); t.Add(b + 1); t.Add(b);
            }
        }

        internal static Mesh MakeClipping()
        {
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var uv=new List<Vector2>();
            var triangles=new List<int>();
            AddBotanicalLeaflet(vertices,normals,uv,triangles,-Vector3.forward*.5f,
                Vector3.forward,Vector3.right*1.45f,1,0);
            var mesh=new Mesh { name="Fresh serrated leaflet" };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
            return mesh;
        }

        private static void AddPalmLeaf(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> stemTriangles, List<int> leafTriangles, Vector3 center, float yaw, float size, float pitch=0)
        {
            for (int leaflet = -3; leaflet <= 3; leaflet++)
            {
                float angle = (yaw + leaflet * 20f) * Mathf.Deg2Rad;
                float length = size * (1f - Mathf.Abs(leaflet) * .085f);
                Vector3 forward = new(Mathf.Sin(angle), .115f + pitch + .14f * Mathf.Sin(yaw * Mathf.Deg2Rad + leaflet*.45f) - Mathf.Abs(leaflet) * .061f, Mathf.Cos(angle));
                Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
                Vector3 root = center;
                AddBotanicalLeaflet(v, n, uv, leafTriangles, root, forward, side, length, leaflet);
            }
        }

        private static Vector3 LeafPoint(Vector3 root, Vector3 forward, float length, float progress, int leaflet)
        {
            float arch = Mathf.Sin(progress * Mathf.PI) * length * .13f;
            float droop = progress * progress * length * (.09f + Mathf.Abs(leaflet) * .02f);
            float twist = Mathf.Sin(progress * Mathf.PI * 1.35f + leaflet * .7f) * length * .032f * progress;
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            return root + forward * (length * progress) + Vector3.up * (arch - droop) + side * twist;
        }

        private static void AddBotanicalLeaflet(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> triangles,
            Vector3 root, Vector3 forward, Vector3 side, float length, int leaflet)
        {
            const int segments = 18;
            const int across = 3;
            int topStart = v.Count;

            for (int segment = 0; segment <= segments; segment++)
            {
                float progress = segment / (float)segments;
                // Widest below the middle, with a long, tapered terminal tooth.
                float body = Mathf.Pow(Mathf.Max(0, Mathf.Sin(progress * Mathf.PI)), .86f)
                             * Mathf.Lerp(1.24f, .71f, progress);
                float serration = segment % 2 == 0 ? .79f : 1.15f;
                float halfWidth = Mathf.Max(.0006f, length * .098f * body * serration);
                Vector3 mid = LeafPoint(root, forward, length, progress, leaflet);
                Vector3 tangent = (LeafPoint(root, forward, length, Mathf.Min(1f, progress + .025f), leaflet) -
                                   LeafPoint(root, forward, length, Mathf.Max(0f, progress - .025f), leaflet)).normalized;
                Vector3 baseNormal = Vector3.Cross(side, tangent).normalized;
                if (baseNormal.y < 0f) baseNormal = -baseNormal;
                for (int column = 0; column < across; column++)
                {
                    float horizontal = column / (float)(across - 1) * 2f - 1f;
                    float ridge = (1f - Mathf.Abs(horizontal)) * halfWidth * .16f;
                    float bank = .36f * Mathf.Sin(leaflet*1.62f + progress*3.8f) * progress;
                    float cup = horizontal * halfWidth * (bank - horizontal*.09f);
                    // Rake each tooth towards the tip. The centre line stays smooth.
                    float edge = Mathf.Abs(horizontal);
                    float ripple = Mathf.Sin(segment*1.24f + leaflet*2.1f + horizontal);
                    float rake = (segment%2 == 0 ? -.012f : .027f) * length * body * edge;
                    Vector3 point = mid + tangent*rake + side * (horizontal * halfWidth * (1+.07f*ripple))
                                   + baseNormal * (ridge + cup + edge*halfWidth*.095f*ripple);
                    Vector3 normal = (baseNormal + side * (horizontal * .43f - bank - .07f*ripple)).normalized;
                    v.Add(point);
                    n.Add(normal);
                    uv.Add(new Vector2(column / (float)(across - 1), progress));
                }
            }

            // The field uses a two-sided shader. One folded sheet avoids coincident
            // undersides fighting for depth when leaves are only a few pixels wide.
            for (int segment = 0; segment < segments; segment++)
            for (int column = 0; column < across - 1; column++)
            {
                int a = topStart + segment * across + column, b = a+1, c = a+across, d = c+1;
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(b); triangles.Add(c); triangles.Add(d);
            }
        }

        internal static void AddBudCluster(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 center, float size)
        {
            size *= .625f;
            AddBud(v, n, uv, t, center, size);
            // Separate overlapping calyxes wrap the central flower in a spiral.
            for (int i=0; i<16; i++)
            {
                float h=i/15f, theta=i*2.39996f+center.y*5;
                Vector3 outwards=new(Mathf.Cos(theta),0,Mathf.Sin(theta));
                Vector3 side=Vector3.Cross(Vector3.up,outwards);
                float width=size*(.41f-.20f*h+.047f*Mathf.Sin(i*7.51f));
                Vector3 root=center+Vector3.up*size*(h*1.93f-.95f)+outwards*size*(.086f+.18f*Mathf.Sin(h*Mathf.PI));
                Vector3 belly=root+outwards*size*(.52f-.24f*h)+Vector3.up*size*.24f;
                Vector3 crown=belly+Vector3.up*size*(.40f-.18f*h)+side*width*.25f;
                Vector3 point=crown+outwards*width*(.22f-.43f*h)+Vector3.up*width*.47f;
                int k=v.Count;
                // Reserve alternate V bands for the shader to select a different patch per calyx.
                float band = 2 * (i + 1);
                void Node(Vector3 p,Vector3 normal,float u,float y)
                {
                    v.Add(p); n.Add(normal.normalized); uv.Add(new(u,y+band));
                }
                Node(root,outwards-Vector3.up*.7f,.5f,0);
                Node(belly-side*width,outwards-side,.06f,.36f);
                Node(belly+outwards*width*.76f,outwards,.5f,.39f);
                Node(belly+side*width,outwards+side,.94f,.36f);
                Node(crown-side*width*.79f,outwards-side*.72f+Vector3.up*.41f,.19f,.76f);
                Node(crown+side*width*.79f,outwards+side*.72f+Vector3.up*.41f,.81f,.76f);
                Node(point,outwards+Vector3.up*.86f,.5f,1);
                void Face(int a,int b,int c) {t.Add(k+a); t.Add(k+b); t.Add(k+c);}
                Face(0,1,2);Face(0,2,3);Face(1,4,2);Face(2,4,5);Face(2,5,3);Face(4,6,5);

                // Small folded leaves cup the flower at the base and middle.
                if(i==1 || i==3 || i==6 || i==8 || i==10)
                {
                    Vector3 rib=belly+outwards*size*.52f+Vector3.up*size*.42f;
                    Vector3 apex=rib+outwards*size*(.69f-.32f*h)+Vector3.up*size*(.16f+.43f*h)+side*size*.21f;
                    Node(rib-side*width,outwards+Vector3.up,4,.38f);
                    Node(rib+Vector3.up*.28f*width,outwards+Vector3.up,4.5f,.43f);
                    Node(rib+side*width,outwards+Vector3.up,5,.38f);
                    Node(apex,Vector3.up,4.5f,1);
                    Node(belly,outwards,4.5f,0);
                    Face(11,7,8);Face(11,8,9);Face(7,10,8);Face(8,10,9);
                }
                // Spend the hidden inner ring's triangles on the visible curled styles.
                if (i%2==0 && size<.055f) continue;
                k=v.Count;
                Vector3 start=Vector3.Lerp(crown,point,.64f);
                Vector3 bend=point+(outwards*.74f+Vector3.up*.37f+side*.25f)*width;
                Vector3 end=bend+width*(side*(.62f*Mathf.Cos(theta*4))+
                    Vector3.up*(.56f+.56f*Mathf.Sin(theta*5))+outwards*.11f);
                Vector3 edge=(side+Vector3.up*.36f)*width*.096f;
                for(int j=0;j<3;j++)
                {
                    float u=j/3f;
                    Vector3 curl=Vector3.Lerp(Vector3.Lerp(start,bend,u),Vector3.Lerp(bend,end,u),u);
                    Vector3 span=edge*(1-.81f*u);
                    Node(curl-span,outwards,2,u);
                    Node(curl+span,outwards,3,u);
                }
                Node(end,outwards,2.5f,1);
                Face(0,2,1);Face(1,2,3);Face(2,4,3);Face(3,4,5);Face(4,6,5);
            }
        }

        private static void AddBud(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 center, float size)
        {
            const int sides = 6;
            float[] heights = { -.68f, -.32f, .17f, .58f, .91f };
            float[] radii = { .065f, .83f, 1f, .76f, .055f };
            int start = v.Count;
            for (int ring = 0; ring < heights.Length; ring++)
            for (int side = 0; side < sides; side++)
            {
                float angle = (side / (float)sides) * Mathf.PI * 2f + ring * .13f;
                Vector3 radial = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float lobe = .62f + .105f * Mathf.Sin(side * 2.6f + ring * 1.7f);
                v.Add(center + radial * (radii[ring] * size * lobe) + Vector3.up * (heights[ring] * size * 1.44f));
                n.Add((radial + Vector3.up * (heights[ring]*1.26f)).normalized);
                uv.Add(new Vector2(side / (float)sides, ring / (float)(heights.Length - 1)));
            }
            for (int ring = 0; ring < heights.Length - 1; ring++)
            for (int side = 0; side < sides; side++)
            {
                int a = start + ring * sides + side;
                int b = start + ring * sides + (side + 1) % sides;
                int c = start + (ring + 1) * sides + side;
                int d = start + (ring + 1) * sides + (side + 1) % sides;
                t.Add(a); t.Add(c); t.Add(d); t.Add(a); t.Add(d); t.Add(b);
            }
        }
    }
}
