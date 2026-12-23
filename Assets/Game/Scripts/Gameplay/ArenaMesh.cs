using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Semicolon.Games.BattleArena
{
    // One vertex-painted mesh per moving part or static set. All dimensions are in metres.
    internal sealed class ArenaMesh
    {
        public static readonly Color Night = Paint(0x11172e), Steel = Paint(0x354462),
            Ice = Paint(0xe8eef8), Grey = Paint(0x98b0ca), Purple = Paint(0x57318c),
            Orange = Paint(0xff6624), Cyan = Paint(0x12edff, .5f), Gold = Paint(0xff9c32, .5f),
            Pearl = Paint(0xfff5cd, .5f), Blue = Paint(0x076aa8), Lilac = Paint(0xad71ff, .5f);

        public static Color Paint(int hex, float a = 1)
        {
            Color c = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            c = c.linear;
            c.a = a;
            return c;
        }

        readonly List<Vector3> points = new();
        readonly List<Color32> colors = new();
        readonly List<int> triangles = new();
        public Vector3 offset;
        public Quaternion frame = Quaternion.identity;

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 center)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a - center) < 0) (b, d) = (d, b);
            int i = points.Count;
            points.Add(offset + frame * a); points.Add(offset + frame * b);
            points.Add(offset + frame * c); points.Add(offset + frame * d);
            for (int j = 0; j < 4; j++) colors.Add(color);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        // Octagonal cross section, with optional sloping sides and bevels on both caps.
        public void Plate(Vector3 p, Vector3 size, Color color, float cut = .19f, float taper = 1,
            float bevel = .09f, Quaternion rotation = default)
        {
            if (rotation == default) rotation = Quaternion.identity;
            float x = size.x * .5f, y = size.y * .5f, z = size.z * .5f;
            float edge = Mathf.Min(x, z) * cut;
            float lip = Mathf.Min(x, y, z) * bevel;
            Vector3[] Ring(float h, float scale, float inset)
            {
                float w = x * scale - inset, l = z * scale - inset;
                float e = Mathf.Min(edge, Mathf.Min(w, l) * .92f);
                Vector3 V(float u, float v) => p + rotation * new Vector3(u, h, v);
                return new[]{V(-w+e,l),V(w-e,l),V(w,l-e),V(w,-l+e),
                    V(w-e,-l),V(-w+e,-l),V(-w,-l+e),V(-w,l-e)};
            }
            void Join(Vector3[] lo, Vector3[] hi)
            {
                for (int j = 0; j < 8; j++) { int k = (j + 1) % 8; Face(lo[j], lo[k], hi[k], hi[j], color, p); }
            }
            void Cap(Vector3[] r)
            {
                Face(r[0], r[1], r[2], r[3], color, p);
                Face(r[0], r[3], r[4], r[7], color, p);
                Face(r[4], r[5], r[6], r[7], color, p);
            }
            var bottom = Ring(-y, taper, lip);
            var top = Ring(y, 1, lip);
            Cap(bottom); Cap(top);
            if (lip > 0)
            {
                var a = Ring(-y + lip, taper, 0); var b = Ring(y - lip, 1, 0);
                Join(bottom, a); Join(a, b); Join(b, top);
            }
            else Join(bottom, top);
        }

        public void Box(Vector3 p, Vector3 size, Color c, Quaternion q = default)
            => Plate(p, size, c, .04f, 1, 0, q);

        public void Beam(Vector3 a, Vector3 b, float w, float depth, Color c)
            => Box((a + b) * .5f, new(w, (b - a).magnitude, depth), c, Quaternion.FromToRotation(Vector3.up, b - a));

        public void Arc(Vector3 p, float r, float width, Color color, float start = 0, float sweep = 360, Quaternion tilt = default)
        {
            if (tilt == default) tilt = Quaternion.identity;
            int segments = Mathf.Max(2, Mathf.CeilToInt(sweep / 5));
            Vector3 At(int i, float radius)
            {
                float t = (start + sweep * i / segments) * Mathf.Deg2Rad;
                return p + tilt * new Vector3(Mathf.Cos(t) * radius, 0, Mathf.Sin(t) * radius);
            }
            for (int i = 0; i < segments; i++)
                Face(At(i, r), At(i + 1, r), At(i + 1, r - width), At(i, r - width), color, p - tilt * Vector3.up);
        }

        public Transform Bake(Transform parent, string name, Material material, bool cast = true)
        {
            var node = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            node.transform.SetParent(parent, false);
            Mesh mesh = new Mesh { name = name };
            if (points.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.UploadMeshData(true);
            node.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return node.transform;
        }
    }
}
