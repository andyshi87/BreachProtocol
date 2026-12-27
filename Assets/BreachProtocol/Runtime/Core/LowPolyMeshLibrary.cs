using System.Collections.Generic;
using UnityEngine;

namespace BreachProtocol
{
    /// <summary>
    /// 第三轮美术使用的低模网格缓存：倒角箱体保留切面，人体护甲与管线改用平滑法线。
    /// 网格只在运行时创建一次，退出或重开时由 RuntimeRegistry 统一释放。
    /// </summary>
    public static class LowPolyMeshLibrary
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>(8);
        private static Mesh s_BeveledCube;
        private static Mesh s_FacetedCylinder;
        private static Mesh s_TaperedPrism;
        private static Mesh s_RoundedShell;

        public static Mesh BeveledCube
        {
            get
            {
                if (!s_BeveledCube)
                    s_BeveledCube = GetOrCreate("beveled_cube", () => BuildBeveledCube(0.06f));
                return s_BeveledCube;
            }
        }

        public static Mesh FacetedCylinder
        {
            get
            {
                if (!s_FacetedCylinder)
                    s_FacetedCylinder = GetOrCreate("faceted_cylinder", () => BuildFacetedCylinder(14, 2f, 0.5f));
                return s_FacetedCylinder;
            }
        }

        /// <summary>收腰、扩胸、收肩的四段装甲棱柱，用作躯干、枪身和工业立柱。</summary>
        public static Mesh TaperedPrism
        {
            get
            {
                if (!s_TaperedPrism)
                {
                    s_TaperedPrism = GetOrCreate("tapered_prism", () => BuildLoftedPrism(12,
                        new[] { -0.5f, -0.30f, 0.10f, 0.5f },
                        new[] { 0.34f, 0.50f, 0.46f, 0.30f }));
                }
                return s_TaperedPrism;
            }
        }

        /// <summary>十六边十纬的平滑圆壳网格，用于头盔、肩甲、护膝和背包罩，减少切面与方块轮廓。</summary>
        public static Mesh RoundedShell
        {
            get
            {
                if (!s_RoundedShell)
                    s_RoundedShell = GetOrCreate("rounded_shell", () => BuildRoundedShell(16, 10));
                return s_RoundedShell;
            }
        }

        private static Mesh GetOrCreate(string key, System.Func<Mesh> factory)
        {
            if (Cache.TryGetValue(key, out Mesh mesh) && mesh)
                return mesh;
            mesh = factory();
            mesh.name = "LowPoly_" + key;
            Cache[key] = mesh;
            return mesh;
        }

        private static Mesh BuildBeveledCube(float bevel)
        {
            List<Vector3> vertices = new List<Vector3>(128);
            List<Vector3> normals = new List<Vector3>(128);
            List<Vector2> uvs = new List<Vector2>(128);
            List<int> triangles = new List<int>(192);
            float h = 0.5f;
            float i = Mathf.Clamp(0.5f - bevel, 0.05f, 0.45f);

            // 六个主平面。
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(h, -i, -i), new Vector3(h, i, -i), new Vector3(h, i, i), new Vector3(h, -i, i),
                Vector3.right);
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(-h, -i, -i), new Vector3(-h, i, -i), new Vector3(-h, i, i), new Vector3(-h, -i, i),
                Vector3.left);
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(-i, h, -i), new Vector3(i, h, -i), new Vector3(i, h, i), new Vector3(-i, h, i),
                Vector3.up);
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(-i, -h, -i), new Vector3(i, -h, -i), new Vector3(i, -h, i), new Vector3(-i, -h, i),
                Vector3.down);
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(-i, -i, h), new Vector3(i, -i, h), new Vector3(i, i, h), new Vector3(-i, i, h),
                Vector3.forward);
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(-i, -i, -h), new Vector3(i, -i, -h), new Vector3(i, i, -h), new Vector3(-i, i, -h),
                Vector3.back);

            // 十二条 45 度倒角边。
            for (int axis = 0; axis < 3; axis++)
            {
                int otherA = (axis + 1) % 3;
                int otherB = (axis + 2) % 3;
                for (int signA = -1; signA <= 1; signA += 2)
                {
                    for (int signB = -1; signB <= 1; signB += 2)
                    {
                        Vector3 a = BevelVertex(axis, -i, otherA, signA * h, otherB, signB * i);
                        Vector3 b = BevelVertex(axis, i, otherA, signA * h, otherB, signB * i);
                        Vector3 c = BevelVertex(axis, i, otherA, signA * i, otherB, signB * h);
                        Vector3 d = BevelVertex(axis, -i, otherA, signA * i, otherB, signB * h);
                        Vector3 normal = Vector3.zero;
                        normal[otherA] = signA;
                        normal[otherB] = signB;
                        AddQuad(vertices, normals, uvs, triangles, a, b, c, d, normal.normalized);
                    }
                }
            }

            // 八个角部三角切面。
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 px = new Vector3(sx * h, sy * i, sz * i);
                        Vector3 py = new Vector3(sx * i, sy * h, sz * i);
                        Vector3 pz = new Vector3(sx * i, sy * i, sz * h);
                        AddTriangle(vertices, normals, uvs, triangles, px, py, pz,
                            new Vector3(sx, sy, sz).normalized);
                    }
                }
            }

            return Finish(vertices, normals, uvs, triangles);
        }

        private static Mesh BuildFacetedCylinder(int sides, float height, float radius)
        {
            List<Vector3> vertices = new List<Vector3>(sides * 24);
            List<Vector3> normals = new List<Vector3>(sides * 24);
            List<Vector2> uvs = new List<Vector2>(sides * 24);
            List<int> triangles = new List<int>(sides * 18);
            float half = height * 0.5f;
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Vector3 n0 = new Vector3(p0.x, 0f, p0.z).normalized;
                Vector3 n1 = new Vector3(p1.x, 0f, p1.z).normalized;
                AddSmoothQuad(vertices, normals, uvs, triangles,
                    p0 + Vector3.down * half, p0 + Vector3.up * half,
                    p1 + Vector3.up * half, p1 + Vector3.down * half,
                    n0, n0, n1, n1);
                AddTriangle(vertices, normals, uvs, triangles,
                    Vector3.up * half, p0 + Vector3.up * half, p1 + Vector3.up * half, Vector3.up);
                AddTriangle(vertices, normals, uvs, triangles,
                    Vector3.down * half, p0 + Vector3.down * half, p1 + Vector3.down * half, Vector3.down);
            }
            return Finish(vertices, normals, uvs, triangles);
        }

        private static Mesh BuildLoftedPrism(int sides, float[] heights, float[] radii)
        {
            List<Vector3> vertices = new List<Vector3>(sides * heights.Length * 6);
            List<Vector3> normals = new List<Vector3>(sides * heights.Length * 6);
            List<Vector2> uvs = new List<Vector2>(sides * heights.Length * 6);
            List<int> triangles = new List<int>(sides * heights.Length * 12);
            for (int ring = 0; ring < heights.Length - 1; ring++)
            {
                float y0 = heights[ring];
                float y1 = heights[ring + 1];
                float r0 = radii[ring];
                float r1 = radii[ring + 1];
                float slope = (r0 - r1) / Mathf.Max(0.0001f, y1 - y0);
                for (int i = 0; i < sides; i++)
                {
                    float a0 = (i / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                    Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    Vector3 p00 = d0 * r0 + Vector3.up * y0;
                    Vector3 p01 = d0 * r1 + Vector3.up * y1;
                    Vector3 p11 = d1 * r1 + Vector3.up * y1;
                    Vector3 p10 = d1 * r0 + Vector3.up * y0;
                    Vector3 normal0 = new Vector3(d0.x, slope, d0.z).normalized;
                    Vector3 normal1 = new Vector3(d1.x, slope, d1.z).normalized;
                    AddSmoothQuad(vertices, normals, uvs, triangles, p00, p01, p11, p10,
                        normal0, normal1, normal1, normal0);
                }
            }

            float bottomY = heights[0];
            float topY = heights[heights.Length - 1];
            float bottomRadius = radii[0];
            float topRadius = radii[radii.Length - 1];
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 b0 = new Vector3(Mathf.Cos(a0) * bottomRadius, bottomY, Mathf.Sin(a0) * bottomRadius);
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * bottomRadius, bottomY, Mathf.Sin(a1) * bottomRadius);
                Vector3 t0 = new Vector3(Mathf.Cos(a0) * topRadius, topY, Mathf.Sin(a0) * topRadius);
                Vector3 t1 = new Vector3(Mathf.Cos(a1) * topRadius, topY, Mathf.Sin(a1) * topRadius);
                AddTriangle(vertices, normals, uvs, triangles,
                    new Vector3(0f, bottomY, 0f), b1, b0, Vector3.down);
                AddTriangle(vertices, normals, uvs, triangles,
                    new Vector3(0f, topY, 0f), t0, t1, Vector3.up);
            }
            return Finish(vertices, normals, uvs, triangles);
        }

        private static Mesh BuildRoundedShell(int sides, int latitudeRings)
        {
            List<Vector3> vertices = new List<Vector3>(sides * latitudeRings * 8);
            List<Vector3> normals = new List<Vector3>(sides * latitudeRings * 8);
            List<Vector2> uvs = new List<Vector2>(sides * latitudeRings * 8);
            List<int> triangles = new List<int>(sides * latitudeRings * 12);
            for (int lat = 0; lat < latitudeRings - 1; lat++)
            {
                float v0 = -0.5f + lat / (float)(latitudeRings - 1);
                float v1 = -0.5f + (lat + 1) / (float)(latitudeRings - 1);
                float phi0 = v0 * Mathf.PI;
                float phi1 = v1 * Mathf.PI;
                for (int lon = 0; lon < sides; lon++)
                {
                    float theta0 = (lon / (float)sides) * Mathf.PI * 2f;
                    float theta1 = ((lon + 1) / (float)sides) * Mathf.PI * 2f;
                    Vector3 p00 = SpherePoint(phi0, theta0);
                    Vector3 p01 = SpherePoint(phi1, theta0);
                    Vector3 p11 = SpherePoint(phi1, theta1);
                    Vector3 p10 = SpherePoint(phi0, theta1);
                    AddSmoothQuad(vertices, normals, uvs, triangles, p00, p01, p11, p10,
                        p00.normalized, p01.normalized, p11.normalized, p10.normalized);
                }
            }
            return Finish(vertices, normals, uvs, triangles);
        }

        private static Vector3 SpherePoint(float latitude, float longitude)
        {
            float ring = Mathf.Cos(latitude) * 0.5f;
            return new Vector3(Mathf.Cos(longitude) * ring, Mathf.Sin(latitude) * 0.5f,
                Mathf.Sin(longitude) * ring);
        }

        private static Vector3 BevelVertex(int axis, float axisValue, int otherA, float valueA, int otherB, float valueB)
        {
            Vector3 value = Vector3.zero;
            value[axis] = axisValue;
            value[otherA] = valueA;
            value[otherB] = valueB;
            return value;
        }

        private static void AddQuad(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
            List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f)
            {
                Vector3 temp = b;
                b = d;
                d = temp;
            }
            int start = vertices.Count;
            AddVertex(vertices, normals, uvs, a, normal);
            AddVertex(vertices, normals, uvs, b, normal);
            AddVertex(vertices, normals, uvs, c, normal);
            AddVertex(vertices, normals, uvs, d, normal);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        private static void AddSmoothQuad(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
            List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector3 normalA, Vector3 normalB, Vector3 normalC, Vector3 normalD)
        {
            Vector3 averageNormal = (normalA + normalB + normalC + normalD).normalized;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), averageNormal) < 0f)
            {
                Vector3 tempPosition = b;
                b = d;
                d = tempPosition;
                Vector3 tempNormal = normalB;
                normalB = normalD;
                normalD = tempNormal;
            }
            int start = vertices.Count;
            AddVertex(vertices, normals, uvs, a, normalA.normalized);
            AddVertex(vertices, normals, uvs, b, normalB.normalized);
            AddVertex(vertices, normals, uvs, c, normalC.normalized);
            AddVertex(vertices, normals, uvs, d, normalD.normalized);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        private static void AddTriangle(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
            List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f)
            {
                Vector3 temp = b;
                b = c;
                c = temp;
            }
            int start = vertices.Count;
            AddVertex(vertices, normals, uvs, a, normal);
            AddVertex(vertices, normals, uvs, b, normal);
            AddVertex(vertices, normals, uvs, c, normal);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        private static void AddVertex(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
            Vector3 position, Vector3 normal)
        {
            vertices.Add(position);
            normals.Add(normal);
            float absX = Mathf.Abs(normal.x);
            float absY = Mathf.Abs(normal.y);
            float absZ = Mathf.Abs(normal.z);
            if (absX >= absY && absX >= absZ)
                uvs.Add(new Vector2(position.z + 0.5f, position.y + 0.5f));
            else if (absY >= absX && absY >= absZ)
                uvs.Add(new Vector2(position.x + 0.5f, position.z + 0.5f));
            else
                uvs.Add(new Vector2(position.x + 0.5f, position.y + 0.5f));
        }

        private static Mesh Finish(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
            List<int> triangles)
        {
            Mesh mesh = new Mesh { name = "LowPolyProcedural" };
            if (vertices.Count > 65000)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static void ClearCache()
        {
            foreach (KeyValuePair<string, Mesh> pair in Cache)
                if (pair.Value)
                    Object.Destroy(pair.Value);
            Cache.Clear();
            s_BeveledCube = null;
            s_FacetedCylinder = null;
            s_TaperedPrism = null;
            s_RoundedShell = null;
        }
    }
}
