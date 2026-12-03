using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Patches the boarding-house stairwell at import (no .blend source in the repo):
// closes the 30 cm gap at the corridor end of the divider, closes the far end of the ground-floor passage under
// the second flight and puts a post under every handrail end.
// Coordinates are mesh-local; the scene places the model at RealisticSceneBuilder.BoardingOffset (x - 0.5 m).
public static class BoardingStairwell
{
    public const float DividerEnd = -2.75f, Opening = -2.45f, Landing = -5.15f;
    public const float DividerZMin = -39.25f, DividerZMax = -39.15f, Top = 10.2f, Storey = 3.4f;
    // Far end of the ground-floor passage under the second flight (scene x -5.65), set 1 cm back so it is not
    // coplanar with the landing edge (FacadeZFight); the landing slab starts at y 1.5.
    public const float UnderWallX = -5.16f, UnderZMin = -40.24f, UnderZMax = -39.22f, UnderTop = 1.56f;
    static readonly Rect Well = Rect.MinMaxRect(-6.2f, -40.25f, -2.4f, -38.25f);
    const float Post = .02f, Skirt = .01f;

    public static (bool divider, int posts) Patch(Mesh mesh, Material[] mats)
    {
        int wall = Array.FindIndex(mats, m => m != null && m.name == "M_WallPaintYellow");
        int steel = Array.FindIndex(mats, m => m != null && m.name == "M_SteelDark");
        int skirting = Array.FindIndex(mats, m => m != null && m.name == "M_SkirtingTileBrown");
        if (wall < 0 || steel < 0 || wall >= mesh.subMeshCount || steel >= mesh.subMeshCount) return (false, 0);
        var b = new Builder(mesh);
        bool divider = false;
        // The divider stops at DividerEnd while both flights run to the corridor opening.
        if (!Covered(mesh, wall))
        {
            b.Box(wall, new Vector3(DividerEnd, 0, DividerZMin), new Vector3(Opening, Top, DividerZMax), Planar);
            // Exported walls carry an 11 cm skirting, 1 cm proud, at every storey.
            if (skirting >= 0)
                for (float y = 0; y < Top - .1f; y += Storey)
                    foreach (var z in new[] { DividerZMin - Skirt, DividerZMax })
                        b.Box(skirting, new Vector3(DividerEnd, y, z), new Vector3(Opening, y + .11f, z + Skirt), Planar);
            divider = true;
        }
        // Ground floor: the passage under the second flight runs on under the landing; close it at the landing column.
        b.Box(wall, new Vector3(UnderWallX - .1f, -.05f, UnderZMin), new Vector3(UnderWallX, UnderTop, UnderZMax), Planar);
        if (skirting >= 0) b.Box(skirting, new Vector3(UnderWallX, 0, UnderZMin + .001f), new Vector3(UnderWallX + Skirt, .11f, UnderZMax - .001f), Planar);
        AddEnclosure(b, wall, false);
        int posts = 0;
        foreach (var rail in Rails(mesh, steel))
            foreach (var end in new[] { rail.low, rail.high })
            {
                float bottom = Tread(end, rail.ascendsWest) - .17f;
                if (end.y - bottom < .3f) continue;
                b.Box(steel, new Vector3(end.x - Post, bottom, end.z - Post), new Vector3(end.x + Post, end.y, end.z + Post), Planar);
                posts++;
            }
        b.Apply();
        return (divider, posts);
    }

    static void AddEnclosure(Builder builder, int wall, bool wide)
    {
        float north = wide ? -37.7f : -38.1f;
        builder.Box(wall, new Vector3(-6.25f, -.05f, -40.25f), new Vector3(-6.15f, 13.6f, north), Planar);
        builder.Box(wall, new Vector3(-6.25f, -.05f, north - .1f), new Vector3(Opening, 13.6f, north), Planar);
        builder.Box(wall, new Vector3(-6.25f, 13.45f, -40.25f), new Vector3(Opening, 13.6f, north), Planar);
    }

    internal static bool EnsureWideEnclosure(Mesh mesh, Material[] materials)
    {
        int wall = Array.FindIndex(materials, m => m != null && m.name == "M_WallPaintYellow");
        if (wall < 0) throw new InvalidOperationException("Stairwell wall material missing");
        var vertices = mesh.vertices;
        if (mesh.GetTriangles(wall).Any(i => vertices[i].x > -6.26f && vertices[i].x < -6.14f &&
            vertices[i].y > 13.55f && vertices[i].z > -37.85f)) return false;
        var builder = new Builder(mesh);
        AddEnclosure(builder, wall, true);
        builder.Apply();
        return true;
    }

    // Approximate tread height under a point of a flight: A (z > divider) climbs westwards, B climbs eastwards.
    static float Tread(Vector3 p, bool ascendsWest)
    {
        float y0 = Storey * Mathf.Floor((p.y - .5f - (ascendsWest ? 0 : Storey / 2)) / Storey);
        float run = Opening - Landing;
        return ascendsWest ? y0 + Mathf.Clamp01((Opening - p.x) / run) * Storey / 2
                           : y0 + Storey / 2 + Mathf.Clamp01((p.x - Landing) / run) * Storey / 2;
    }

    // Skips the patch if a future export already runs the divider past DividerEnd.
    static bool Covered(Mesh mesh, int sub)
    {
        var v = mesh.vertices;
        return mesh.GetTriangles(sub).Any(i => v[i].x > DividerEnd + .05f && v[i].x < Opening + .3f && v[i].z > DividerZMin - .01f && v[i].z < DividerZMax + .01f && v[i].y > 1);
    }

    // Same mapping as the exported walls: 1 UV unit per metre, projected along the face normal
    // (z faces use (x, y), x faces use (y, z), floors and tops use (x, z)).
    static Vector2 Planar(Vector3 p, Vector3 n) =>
        Mathf.Abs(n.z) > .5f ? new Vector2(p.x, p.y) : Mathf.Abs(n.x) > .5f ? new Vector2(p.y, p.z) : new Vector2(p.x, p.z);

    public struct Rail { public Vector3 low, high; public bool ascendsWest; }

    // Each handrail is one connected steel tube running diagonally the length of a flight.
    public static List<Rail> Rails(Mesh mesh, int sub, Rect? searchArea = null)
    {
        var well = searchArea ?? Well;
        var v = mesh.vertices; var tris = mesh.GetTriangles(sub);
        var parent = new Dictionary<int, int>();
        var key = new Dictionary<Vector3Int, int>();
        int Id(int i) { var k = Vector3Int.RoundToInt(v[i] * 1000); if (!key.TryGetValue(k, out var id)) { id = key[k] = key.Count; parent[id] = id; } return id; }
        int Find(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
        var members = new Dictionary<int, List<int>>();
        for (int t = 0; t < tris.Length; t += 3)
        {
            var c = (v[tris[t]] + v[tris[t + 1]] + v[tris[t + 2]]) / 3;
            if (!well.Contains(new Vector2(c.x, c.z))) continue;
            int a = Find(Id(tris[t]));
            for (int k = 1; k < 3; k++) { int r = Find(Id(tris[t + k])); if (r != a) parent[r] = a; }
        }
        for (int t = 0; t < tris.Length; t += 3)
        {
            var c = (v[tris[t]] + v[tris[t + 1]] + v[tris[t + 2]]) / 3;
            if (!well.Contains(new Vector2(c.x, c.z))) continue;
            for (int k = 0; k < 3; k++) { int r = Find(Id(tris[t + k])); if (!members.TryGetValue(r, out var l)) members[r] = l = new List<int>(); l.Add(tris[t + k]); }
        }
        var rails = new List<Rail>();
        foreach (var l in members.Values)
        {
            float minX = l.Min(i => v[i].x), maxX = l.Max(i => v[i].x), minY = l.Min(i => v[i].y), maxY = l.Max(i => v[i].y);
            if (maxX - minX < 2 || maxY - minY < 1) continue;
            Vector3 West() { var e = l.Where(i => v[i].x < minX + .05f).Select(i => v[i]).ToList(); return e.Aggregate(Vector3.zero, (s, p) => s + p) / e.Count; }
            Vector3 East() { var e = l.Where(i => v[i].x > maxX - .05f).Select(i => v[i]).ToList(); return e.Aggregate(Vector3.zero, (s, p) => s + p) / e.Count; }
            Vector3 w = West(), e2 = East();
            bool ascendsWest = w.y > e2.y;
            rails.Add(new Rail { low = ascendsWest ? e2 : w, high = ascendsWest ? w : e2, ascendsWest = ascendsWest });
        }
        return rails;
    }

    sealed class Builder
    {
        readonly Mesh mesh;
        readonly List<Vector3> pos = new List<Vector3>(), nrm = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Color> col = new List<Color>();
        readonly Dictionary<int, List<int>> added = new Dictionary<int, List<int>>();
        public Builder(Mesh m) { mesh = m; m.GetVertices(pos); m.GetNormals(nrm); m.GetUVs(0, uv); m.GetColors(col); }

        public void Box(int sub, Vector3 min, Vector3 max, Func<Vector3, Vector3, Vector2> map)
        {
            if (!added.TryGetValue(sub, out var t)) added[sub] = t = new List<int>();
            var c = (min + max) / 2;
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 a = Mathf.Abs(n.y) > .5f ? Vector3.right : Vector3.up, bb = Vector3.Cross(n, a);
                var ext = (max - min) / 2; var center = c + Vector3.Scale(n, ext);
                var corners = new[] { -a - bb, a - bb, a + bb, -a + bb }.Select(k => center + Vector3.Scale(k, ext)).ToArray();
                int start = pos.Count;
                foreach (var p in corners) { pos.Add(p); nrm.Add(n); if (uv.Count > 0) uv.Add(map(p, n)); if (col.Count > 0) col.Add(Color.white); }
                // Winding chosen so the face points along n (Unity: clockwise when viewed from the front).
                bool front = Vector3.Dot(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]), n) > 0;
                if (front) t.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                else t.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            }
        }

        public void Apply()
        {
            if (added.Count == 0) return;
            bool tangents = mesh.tangents.Length > 0;
            var subs = Enumerable.Range(0, mesh.subMeshCount).Select(s => mesh.GetTriangles(s).ToList()).ToArray();
            foreach (var kv in added) subs[kv.Key].AddRange(kv.Value);
            if (pos.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos); mesh.SetNormals(nrm);
            if (uv.Count == pos.Count) mesh.SetUVs(0, uv);
            if (col.Count == pos.Count) mesh.SetColors(col);
            for (int s = 0; s < subs.Length; s++) mesh.SetTriangles(subs[s], s);
            if (tangents) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }
    }
}
