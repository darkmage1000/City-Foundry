using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityFoundry
{
    // A few batched, vertex-coloured meshes keep the map independent of lighting and textures.
    internal sealed class MapMesh
    {
        readonly List<Vector3> vertices = new();
        readonly List<Color32> colors = new();
        readonly List<int> indices = new();
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        public bool Visible { set { if (renderer.enabled!=value) renderer.enabled=value; } }

        static Material shadow;
        internal static void Sunlight(Material palette)
        {
            shadow=new Material(palette) { name="Projected city shadows",renderQueue=2460 };
            shadow.EnableKeyword("FOUNDRY_SHADOW");
            shadow.SetInt("_DepthWrite",0);
            shadow.SetInt("_SourceBlend",(int)BlendMode.SrcAlpha);
            shadow.SetInt("_DestBlend",(int)BlendMode.OneMinusSrcAlpha);
            shadow.SetInt("_Compare",(int)CompareFunction.NotEqual);
            shadow.SetInt("_Operation",(int)StencilOp.Replace);
        }
        internal static void ResetSun()
        {
            if (shadow!=null) Object.Destroy(shadow);
            shadow=null;
        }
        public MapMesh(Transform parent, string name, Material material,bool casts=false)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = obj.AddComponent<MeshRenderer>();
            // The same batched geometry is projected once after the opaque map.
            if (casts && shadow!=null) renderer.sharedMaterials=new[]{material,shadow};
            else renderer.sharedMaterial=material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Clear()
        {
            vertices.Clear();
            colors.Clear();
            indices.Clear();
        }

        public void Apply()
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        public void Dispose() => Object.Destroy(mesh);

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int first = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
            indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int first = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i = 0; i < 4; i++) colors.Add(color);
            indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
            indices.Add(first); indices.Add(first + 2); indices.Add(first + 3);
        }

        public void Strip(Vector3 a, Vector3 b, float width, Color color)
        {
            Vector3 edge = Vector3.Cross(Vector3.up, b - a).normalized * (width * .5f);
            Quad(a - edge, a + edge, b + edge, b - edge, color);
        }

        public void Disc(Vector3 center, float radius, Color color, int sides = 16)
        {
            Vector3 last = center + Vector3.right * radius;
            for (int i = 1; i <= sides; i++)
            {
                float angle = i * (2 * Mathf.PI / sides);
                Vector3 next = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                Triangle(center, last, next, color);
                last = next;
            }
        }

        // Opaque map materials reserve zero vertex alpha for powered windows after dusk.
        public static Color WindowTint(int rgb,BuildingLot lot)
        {
            Color color=Tint(rgb);
            if ((lot.Supply&Supply.Power)!=0) color.a=0;
            return color;
        }
        // Map palette channels are carried in unused alpha on the opaque pass.
        public static Color Palette(int rgb,float channel)
        {
            var c=Tint(rgb); c.a=channel; return c;
        }
        public static Color Tint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
