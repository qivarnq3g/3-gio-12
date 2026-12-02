using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Room 7 has its own shell and PBR mesh copy, separate from the boarding house.
public sealed class Room7ZFight : AssetPostprocessor
{
    const string ModelPath = "Assets/Art/Models/Environment/env_room7.fbx";
    const string PreviewScene = "Assets/Scenes/RealisticPreview.unity";
    const string NightScene = "Assets/Scenes/Night01/NightOneRealistic.unity";

    // Run after BoardingHouseZFight has closed the existing floor gaps.
    public override int GetPostprocessOrder() => 1;

    public override uint GetVersion() => 1;

    internal static bool HandlesOverlap(FacadeZFight.Overlap overlap) =>
        MatchPair(overlap, "WallPaintOffWhite", "DoorWoodDark") ||
        MatchPair(overlap, "WallPaintOffWhite", "WallPlinthGray") ||
        MatchPair(overlap, "DoorWoodDark", "DoorWoodDark");

    void OnPostprocessModel(GameObject root)
    {
        if (assetPath != ModelPath) return;
        int moved = 0;
        foreach (var f in root.GetComponentsInChildren<MeshFilter>())
            if (f.name == "env_room7" && f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null)
                moved += RecedeWalls(f) + TrimDoorFrameHeader(f);
        Debug.Log($"ROOM7_SURFACES_IMPORT wall_vertices={moved}");
    }

    public static int RecedeWalls(MeshFilter f) =>
        RecedeDoorJambs(f) + RecedeWindowSill(f) + RecedeBackWall(f);

    static bool MatchPair(FacadeZFight.Overlap o, string a, string b) =>
        (o.matA.Contains(a) && o.matB.Contains(b)) || (o.matB.Contains(a) && o.matA.Contains(b));

    static int RecedeWindowSill(MeshFilter f)
    {
        // The window wall's top coincides with the stone sill at y=11. Keep the sill.
        var mesh = f.sharedMesh;
        var before = mesh.vertices;
        int moved = FacadeZFight.RecedeLosers(f,
            m => m.Contains("WallPaintOffWhite") ? 0 : 1, BoardingHouseZFight.Depth, 4,
            o => MatchPair(o, "WallPaintOffWhite", "WallPlinthGray"));
        if (moved == 0) return 0;

        // Carry the displacement across FBX hard edges and UV seams to keep
        // adjoining white-wall faces joined to the recessed sill face.
        var after = mesh.vertices;
        var offsets = new Dictionary<Vector3Int, Vector3>();
        for (int i = 0; i < before.Length; i++)
            if ((after[i] - before[i]).sqrMagnitude > 1e-12f)
                offsets[Vector3Int.RoundToInt(before[i] * 10000)] = after[i] - before[i];
        var wallVerts = new HashSet<int>();
        var mats = f.GetComponent<MeshRenderer>().sharedMaterials;
        for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
            if (mats[s] != null && mats[s].name.Contains("WallPaintOffWhite"))
                foreach (var i in mesh.GetTriangles(s)) wallVerts.Add(i);
        int total = 0;
        foreach (var i in wallVerts)
            if (offsets.TryGetValue(Vector3Int.RoundToInt(before[i] * 10000), out var offset))
            {
                after[i] = before[i] + offset;
                total++;
            }
        mesh.vertices = after;
        mesh.RecalculateBounds();
        return total;
    }

    static int RecedeDoorJambs(MeshFilter f)
    {
        var overlaps = FacadeZFight.Find(f).FindAll(o => MatchPair(o, "WallPaintOffWhite", "DoorWoodDark"));
        if (overlaps.Count == 0) return 0;

        var tr = f.transform;
        var mesh = f.sharedMesh;
        var r = f.GetComponent<MeshRenderer>();
        var mats = r.sharedMaterials;

        var wallSubmeshes = new List<int>();
        var woodTrisList = new List<int[]>();
        for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
        {
            if (mats[s] == null) continue;
            if (mats[s].name.Contains("WallPaintOffWhite")) wallSubmeshes.Add(s);
            else if (mats[s].name.Contains("DoorWoodDark")) woodTrisList.Add(mesh.GetTriangles(s));
        }

        // Group jamb overlaps by plane (normal + plane offset) so each jamb side
        // is split at the exact top of its wood door-frame column.
        var groups = new Dictionary<(int, int, int, int), (Vector3 n, float d, Bounds overlapWhere)>();
        var initialVerts = mesh.vertices;
        foreach (var o in overlaps)
        {
            var wallSub = o.matA.Contains("WallPaintOffWhite") ? o.sa : o.sb;
            var wallTri = o.matA.Contains("WallPaintOffWhite") ? o.a : o.b;
            var tris = mesh.GetTriangles(wallSub);
            var n = o.normal.normalized;
            float d = Vector3.Dot(n, tr.TransformPoint(initialVerts[tris[wallTri * 3]]));
            var key = (Mathf.RoundToInt(n.x * 100), Mathf.RoundToInt(n.y * 100), Mathf.RoundToInt(n.z * 100), Mathf.RoundToInt(d * 200));
            if (!groups.TryGetValue(key, out var g))
                groups[key] = (n, d, o.where);
            else
            {
                var b = g.overlapWhere;
                b.Encapsulate(o.where);
                groups[key] = (g.n, g.d, b);
            }
        }

        int totalChanged = 0;
        foreach (var g in groups.Values)
        {
            var n = g.n;
            float d = g.d;
            var vertsArr = mesh.vertices;
            var worldArr = new Vector3[vertsArr.Length];
            for (int i = 0; i < vertsArr.Length; i++) worldArr[i] = tr.TransformPoint(vertsArr[i]);

            // Determine the vertical wood column's Y/Z bounds on this jamb plane.
            float woodMaxY = float.MinValue, woodMinZ = float.MaxValue, woodMaxZ = float.MinValue;
            foreach (var wtris in woodTrisList)
            {
                for (int i = 0; i < wtris.Length; i += 3)
                {
                    Vector3 a = worldArr[wtris[i]], b = worldArr[wtris[i + 1]], c = worldArr[wtris[i + 2]];
                    var cr = Vector3.Cross(b - a, c - a);
                    if (cr.sqrMagnitude < 1e-12f || Vector3.Dot(cr.normalized, n) < 0.99f) continue;
                    if (Mathf.Abs(Vector3.Dot(n, a) - d) > 1e-3f) continue;
                    float minZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                    float maxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                    if (maxZ < g.overlapWhere.min.z - 0.05f || minZ > g.overlapWhere.max.z + 0.05f) continue;
                    woodMaxY = Mathf.Max(woodMaxY, Mathf.Max(a.y, Mathf.Max(b.y, c.y)));
                    woodMinZ = Mathf.Min(woodMinZ, minZ);
                    woodMaxZ = Mathf.Max(woodMaxZ, maxZ);
                }
            }
            if (woodMaxY == float.MinValue) continue;

            // Split only vertical wall quads that cross woodMaxY and touch this jamb plane.
            totalChanged += SplitCrossingQuads(mesh, tr, wallSubmeshes, n, d, woodMaxY, woodMinZ, woodMaxZ);

            // Refresh vertex buffer after splits and recede only vertices at y <= woodMaxY
            // belonging to lower/bottom wall faces (leaving upper/transom wall intact).
            var verts = new List<Vector3>(mesh.vertices);
            var normals = new List<Vector3>(mesh.normals);
            var tangents = new List<Vector4>(mesh.tangents);
            var uv = new List<Vector2>(mesh.uv);
            var uv2 = new List<Vector2>(mesh.uv2);
            bool hasNormals = normals.Count == verts.Count;
            bool hasTangents = tangents.Count == verts.Count;
            bool hasUv = uv.Count == verts.Count;
            bool hasUv2 = uv2.Count == verts.Count;

            var world = new Vector3[verts.Count];
            for (int i = 0; i < verts.Count; i++) world[i] = tr.TransformPoint(verts[i]);

            float jambMinZ = float.MaxValue, jambMaxZ = float.MinValue;
            Vector2 capUv2Min = Vector2.zero, capUv2Max = Vector2.zero;
            bool foundJambFace = false;
            var recedeVerts = new HashSet<int>();
            int capSubmesh = wallSubmeshes[0];

            foreach (int s in wallSubmeshes)
            {
                var tris = mesh.GetTriangles(s);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                    Vector3 p0 = world[i0], p1 = world[i1], p2 = world[i2];
                    float maxY = Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y));
                    if (maxY > woodMaxY + 1e-4f) continue;

                    bool triTouches = false;
                    for (int k = 0; k < 3; k++)
                    {
                        var pk = world[tris[i + k]];
                        if (Mathf.Abs(Vector3.Dot(n, pk) - d) < 1e-3f &&
                            pk.z >= woodMinZ - 1e-3f && pk.z <= woodMaxZ + 1e-3f)
                        {
                            recedeVerts.Add(tris[i + k]);
                            triTouches = true;
                        }
                    }

                    if (!triTouches) continue;
                    var cr = Vector3.Cross(p1 - p0, p2 - p0);
                    if (cr.sqrMagnitude > 1e-12f && Vector3.Dot(cr.normalized, n) > 0.99f &&
                        Mathf.Abs(maxY - woodMaxY) < 1e-3f)
                    {
                        capSubmesh = s;
                        foundJambFace = true;
                        for (int k = 0; k < 3; k++)
                        {
                            int vk = tris[i + k];
                            var pk = world[vk];
                            if (Mathf.Abs(pk.y - woodMaxY) > 1e-3f) continue;
                            if (pk.z < jambMinZ) { jambMinZ = pk.z; if (hasUv2) capUv2Min = uv2[vk]; }
                            if (pk.z > jambMaxZ) { jambMaxZ = pk.z; if (hasUv2) capUv2Max = uv2[vk]; }
                        }
                    }
                }
            }

            if (recedeVerts.Count == 0) continue;

            float origX = 0f;
            foreach (int v in recedeVerts)
            {
                origX = world[v].x;
                world[v] -= n * BoardingHouseZFight.Depth;
                verts[v] = tr.InverseTransformPoint(world[v]);
                totalChanged++;
            }

            // Close the 5 mm step underneath the upper wall at y = woodMaxY so the wall remains watertight.
            if (foundJambFace && jambMaxZ > jambMinZ + 1e-4f && Mathf.Abs(n.x) > 0.9f)
            {
                float recededX = origX - n.x * BoardingHouseZFight.Depth;
                float minX = Mathf.Min(origX, recededX), maxX = Mathf.Max(origX, recededX);
                var c0 = new Vector3(maxX, woodMaxY, jambMinZ);
                var c1 = new Vector3(maxX, woodMaxY, jambMaxZ);
                var c2 = new Vector3(minX, woodMaxY, jambMaxZ);
                var c3 = new Vector3(minX, woodMaxY, jambMinZ);
                var capPos = new[] { c0, c1, c2, c3 };
                var capUv2 = new[] { capUv2Min, capUv2Max, capUv2Max, capUv2Min };
                int baseIdx = verts.Count;
                for (int k = 0; k < 4; k++)
                {
                    var lp = tr.InverseTransformPoint(capPos[k]);
                    verts.Add(lp);
                    if (hasNormals) normals.Add(tr.InverseTransformDirection(Vector3.down));
                    if (hasTangents) tangents.Add(new Vector4(1f, 0f, 0f, 1f));
                    if (hasUv) uv.Add(new Vector2(lp.x, lp.z));
                    if (hasUv2) uv2.Add(capUv2[k]);
                }
                var capTris = new List<int>(mesh.GetTriangles(capSubmesh));
                capTris.Add(baseIdx); capTris.Add(baseIdx + 1); capTris.Add(baseIdx + 2);
                capTris.Add(baseIdx); capTris.Add(baseIdx + 2); capTris.Add(baseIdx + 3);

                mesh.vertices = verts.ToArray();
                if (hasNormals) mesh.normals = normals.ToArray();
                if (hasTangents) mesh.tangents = tangents.ToArray();
                if (hasUv) mesh.uv = uv.ToArray();
                if (hasUv2) mesh.uv2 = uv2.ToArray();
                mesh.SetTriangles(capTris, capSubmesh);
            }
            else
            {
                mesh.vertices = verts.ToArray();
            }
            mesh.RecalculateBounds();
        }
        return totalChanged;
    }

    static int RecedeBackWall(MeshFilter f)
    {
        // Room 7's south interior wall coincides at z = -47.80 with env_boarding_house's
        // M_WallPaintYellow plane. Pull the interior back wall and its 3 mm plaster patches
        // inward (+Z) by BoardingHouseZFight.Depth while keeping ceiling/side-wall bounds fixed.
        var tr = f.transform;
        var mesh = f.sharedMesh;
        var r = f.GetComponent<MeshRenderer>();
        var mats = r.sharedMaterials;

        var verts = mesh.vertices;
        var world = new Vector3[verts.Length];
        for (int i = 0; i < verts.Length; i++) world[i] = tr.TransformPoint(verts[i]);

        float origBackZ = float.MaxValue;
        for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
        {
            if (mats[s] == null || !mats[s].name.Contains("CeilingWhite")) continue;
            foreach (int i in mesh.GetTriangles(s))
                origBackZ = Mathf.Min(origBackZ, world[i].z);
        }
        if (origBackZ == float.MaxValue) return 0;

        var wallSubmeshes = new List<int>();
        var patchSubmeshes = new List<int>();
        for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
        {
            if (mats[s] == null) continue;
            if (mats[s].name.Contains("WallPaintOffWhite"))
            {
                wallSubmeshes.Add(s);
                patchSubmeshes.Add(s);
            }
            else if (mats[s].name.Contains("WallMoldStain"))
            {
                patchSubmeshes.Add(s);
            }
        }

        // Locate the wide +Z interior back wall face closest to origBackZ.
        float faceZ = float.MaxValue;
        foreach (int s in wallSubmeshes)
        {
            var tris = mesh.GetTriangles(s);
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = world[tris[i]], b = world[tris[i + 1]], c = world[tris[i + 2]];
                var cr = Vector3.Cross(b - a, c - a);
                if (cr.sqrMagnitude < 1e-12f || cr.normalized.z < 0.99f) continue;
                float spanX = Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                float spanY = Mathf.Max(a.y, Mathf.Max(b.y, c.y)) - Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                if (spanX > 2f && spanY > 2f && a.z < faceZ) faceZ = a.z;
            }
        }
        if (faceZ == float.MaxValue || Mathf.Abs(faceZ - origBackZ) > 1e-3f) return 0;

        float depth = BoardingHouseZFight.Depth;
        var moveWallVerts = new HashSet<int>();
        var patchBounds = new List<(float minX, float maxX, float minY, float maxY)>();
        var patchCandidates = new List<(int i0, int i1, int i2, float minX, float maxX, float minY, float maxY, float minZ, float maxZ, float nz)>();

        foreach (int s in patchSubmeshes)
        {
            bool isWallSub = wallSubmeshes.Contains(s);
            var tris = mesh.GetTriangles(s);
            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                Vector3 a = world[i0], b = world[i1], c = world[i2];
                float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                float maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float minY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                float maxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                float minZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                float maxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                var cr = Vector3.Cross(b - a, c - a);
                float nz = cr.sqrMagnitude > 1e-12f ? cr.normalized.z : 0f;

                if (isWallSub)
                {
                    // Back-wall box triangles: either have thickness behind faceZ (sides/top/bottom caps)
                    // or form the wide interior +Z face itself. Excludes side-wall south end caps (minZ == faceZ).
                    bool isBackWallInterior = nz > 0.99f && maxX - minX > 2f && maxY - minY > 2f && Mathf.Abs(maxZ - faceZ) < 1e-4f;
                    bool isBackWallDepthCap = minZ < faceZ - 1e-3f && maxZ <= faceZ + 1e-4f;
                    if (isBackWallInterior || isBackWallDepthCap)
                    {
                        if (a.z >= faceZ - 1e-4f) moveWallVerts.Add(i0);
                        if (b.z >= faceZ - 1e-4f) moveWallVerts.Add(i1);
                        if (c.z >= faceZ - 1e-4f) moveWallVerts.Add(i2);
                        continue;
                    }
                }

                // Thin 3 mm plaster/mold patches sitting directly on the back wall (z in [faceZ, faceZ + depth)).
                if (minZ >= faceZ - 1e-4f && maxZ < faceZ + depth - 1e-4f)
                {
                    patchCandidates.Add((i0, i1, i2, minX, maxX, minY, maxY, minZ, maxZ, nz));
                    if (maxZ > faceZ + 1e-4f && nz > 0.99f)
                        patchBounds.Add((minX, maxX, minY, maxY));
                }
            }
        }

        foreach (var pc in patchCandidates)
        {
            if (pc.maxZ > faceZ + 1e-4f ||
                (pc.nz < -0.99f && patchBounds.Exists(pb =>
                    pc.minX >= pb.minX - 1e-4f && pc.maxX <= pb.maxX + 1e-4f &&
                    pc.minY >= pb.minY - 1e-4f && pc.maxY <= pb.maxY + 1e-4f)))
            {
                moveWallVerts.Add(pc.i0);
                moveWallVerts.Add(pc.i1);
                moveWallVerts.Add(pc.i2);
            }
        }

        if (moveWallVerts.Count == 0) return 0;
        foreach (int v in moveWallVerts)
        {
            world[v].z += depth;
            verts[v] = tr.InverseTransformPoint(world[v]);
        }
        mesh.vertices = verts;
        mesh.RecalculateBounds();
        return moveWallVerts.Count;
    }

    static int SplitCrossingQuads(Mesh mesh, Transform tr, List<int> wallSubmeshes,
        Vector3 n, float d, float cutY, float woodMinZ, float woodMaxZ)
    {
        var verts = new List<Vector3>(mesh.vertices);
        var normals = new List<Vector3>(mesh.normals);
        var tangents = new List<Vector4>(mesh.tangents);
        var uv = new List<Vector2>(mesh.uv);
        var uv2 = new List<Vector2>(mesh.uv2);
        bool hasNormals = normals.Count == verts.Count;
        bool hasTangents = tangents.Count == verts.Count;
        bool hasUv = uv.Count == verts.Count;
        bool hasUv2 = uv2.Count == verts.Count;

        var world = new List<Vector3>(verts.Count);
        for (int i = 0; i < verts.Count; i++) world.Add(tr.TransformPoint(verts[i]));

        int LerpVertex(int a, int b, float t)
        {
            int idx = verts.Count;
            verts.Add(Vector3.Lerp(verts[a], verts[b], t));
            world.Add(tr.TransformPoint(verts[idx]));
            if (hasNormals) normals.Add(Vector3.Lerp(normals[a], normals[b], t).normalized);
            if (hasTangents)
            {
                var ta = tangents[a]; var tb = tangents[b];
                var tv = Vector3.Lerp(new Vector3(ta.x, ta.y, ta.z), new Vector3(tb.x, tb.y, tb.z), t).normalized;
                tangents.Add(new Vector4(tv.x, tv.y, tv.z, ta.w));
            }
            if (hasUv) uv.Add(Vector2.Lerp(uv[a], uv[b], t));
            if (hasUv2) uv2.Add(Vector2.Lerp(uv2[a], uv2[b], t));
            return idx;
        }

        int splits = 0;
        var updatedSubTris = new Dictionary<int, List<int>>();
        foreach (int s in wallSubmeshes)
        {
            var tris = mesh.GetTriangles(s);
            int triCount = tris.Length / 3;
            var crossing = new bool[triCount];
            int crossingCount = 0;

            for (int t = 0; t < triCount; t++)
            {
                int i0 = tris[t * 3], i1 = tris[t * 3 + 1], i2 = tris[t * 3 + 2];
                Vector3 p0 = world[i0], p1 = world[i1], p2 = world[i2];
                float minY = Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y));
                float maxY = Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y));
                if (minY >= cutY - 1e-3f || maxY <= cutY + 1e-3f) continue;

                bool touches = false;
                foreach (var p in new[] { p0, p1, p2 })
                    if (Mathf.Abs(Vector3.Dot(n, p) - d) < 1e-3f && p.z >= woodMinZ - 1e-3f && p.z <= woodMaxZ + 1e-3f)
                    { touches = true; break; }
                if (touches) { crossing[t] = true; crossingCount++; }
            }
            if (crossingCount == 0) continue;

            var consumed = new bool[triCount];
            var outTris = new List<int>(tris.Length + crossingCount * 6);

            for (int tA = 0; tA < triCount; tA++)
            {
                if (consumed[tA]) continue;
                int a0 = tris[tA * 3], a1 = tris[tA * 3 + 1], a2 = tris[tA * 3 + 2];
                if (!crossing[tA]) { outTris.Add(a0); outTris.Add(a1); outTris.Add(a2); continue; }

                // Pair adjacent coplanar triangles into a vertical quad so the split
                // adds a single clean horizontal edge without diagonal mid-edge vertices.
                var nA = Vector3.Cross(world[a1] - world[a0], world[a2] - world[a0]).normalized;
                int partner = -1;
                for (int tB = tA + 1; tB < triCount; tB++)
                {
                    if (consumed[tB] || !crossing[tB]) continue;
                    int b0 = tris[tB * 3], b1 = tris[tB * 3 + 1], b2 = tris[tB * 3 + 2];
                    var set = new HashSet<int> { a0, a1, a2, b0, b1, b2 };
                    if (set.Count != 4) continue;
                    var nB = Vector3.Cross(world[b1] - world[b0], world[b2] - world[b0]).normalized;
                    if (Vector3.Dot(nA, nB) < 0.999f) continue;
                    partner = tB;
                    break;
                }

                if (partner >= 0)
                {
                    var qVerts = new HashSet<int>
                    {
                        a0, a1, a2,
                        tris[partner * 3], tris[partner * 3 + 1], tris[partner * 3 + 2]
                    };
                    var list = new List<int>(qVerts);
                    list.Sort((u, v) => world[u].y.CompareTo(world[v].y));
                    int lo0 = list[0], lo1 = list[1], hi0 = list[2], hi1 = list[3];
                    if (Mathf.Abs(world[lo0].y - world[lo1].y) < 1e-4f &&
                        Mathf.Abs(world[hi0].y - world[hi1].y) < 1e-4f)
                    {
                        // Match hi0 directly above lo0 in X/Z.
                        float d00 = (new Vector2(world[lo0].x - world[hi0].x, world[lo0].z - world[hi0].z)).sqrMagnitude;
                        float d01 = (new Vector2(world[lo0].x - world[hi1].x, world[lo0].z - world[hi1].z)).sqrMagnitude;
                        if (d01 < d00) { int tmp = hi0; hi0 = hi1; hi1 = tmp; }
                        if ((new Vector2(world[lo0].x - world[hi0].x, world[lo0].z - world[hi0].z)).sqrMagnitude < 1e-6f &&
                            (new Vector2(world[lo1].x - world[hi1].x, world[lo1].z - world[hi1].z)).sqrMagnitude < 1e-6f)
                        {
                            if (Vector3.Dot(Vector3.Cross(world[lo1] - world[lo0], world[hi0] - world[lo0]), nA) < 0f)
                            {
                                int tLo = lo0; lo0 = lo1; lo1 = tLo;
                                int tHi = hi0; hi0 = hi1; hi1 = tHi;
                            }
                            float frac = (cutY - world[lo0].y) / (world[hi0].y - world[lo0].y);
                            int m0Lo = LerpVertex(lo0, hi0, frac);
                            int m1Lo = LerpVertex(lo1, hi1, frac);
                            int m0Hi = LerpVertex(lo0, hi0, frac);
                            int m1Hi = LerpVertex(lo1, hi1, frac);

                            outTris.Add(lo0); outTris.Add(lo1); outTris.Add(m1Lo);
                            outTris.Add(lo0); outTris.Add(m1Lo); outTris.Add(m0Lo);
                            outTris.Add(m0Hi); outTris.Add(m1Hi); outTris.Add(hi1);
                            outTris.Add(m0Hi); outTris.Add(hi1); outTris.Add(hi0);
                            consumed[tA] = true;
                            consumed[partner] = true;
                            splits++;
                            continue;
                        }
                    }
                }

                // Fallback: single-triangle split across y = cutY.
                var triIdx = new[] { a0, a1, a2 };
                int above = 0;
                foreach (int v in triIdx) if (world[v].y > cutY) above++;
                int lonePos = -1;
                for (int k = 0; k < 3; k++)
                    if ((above == 1 && world[triIdx[k]].y > cutY) || (above == 2 && world[triIdx[k]].y <= cutY))
                    { lonePos = k; break; }
                int vl = triIdx[lonePos], vb = triIdx[(lonePos + 1) % 3], vc = triIdx[(lonePos + 2) % 3];
                float fb = (cutY - world[vl].y) / (world[vb].y - world[vl].y);
                float fc = (cutY - world[vl].y) / (world[vc].y - world[vl].y);
                int mbLo = LerpVertex(vl, vb, fb), mcLo = LerpVertex(vl, vc, fc);
                int mbHi = LerpVertex(vl, vb, fb), mcHi = LerpVertex(vl, vc, fc);
                if (above == 1)
                {
                    outTris.Add(vl); outTris.Add(mbHi); outTris.Add(mcHi);
                    outTris.Add(mbLo); outTris.Add(vb); outTris.Add(vc);
                    outTris.Add(mbLo); outTris.Add(vc); outTris.Add(mcLo);
                }
                else
                {
                    outTris.Add(vl); outTris.Add(mbLo); outTris.Add(mcLo);
                    outTris.Add(mbHi); outTris.Add(vb); outTris.Add(vc);
                    outTris.Add(mbHi); outTris.Add(vc); outTris.Add(mcHi);
                }
                consumed[tA] = true;
                splits++;
            }
            updatedSubTris[s] = outTris;
        }

        if (splits == 0) return 0;
        mesh.vertices = verts.ToArray();
        if (hasNormals) mesh.normals = normals.ToArray();
        if (hasTangents) mesh.tangents = tangents.ToArray();
        if (hasUv) mesh.uv = uv.ToArray();
        if (hasUv2) mesh.uv2 = uv2.ToArray();
        foreach (var kv in updatedSubTris) mesh.SetTriangles(kv.Value, kv.Key);
        mesh.RecalculateBounds();
        return splits;
    }

    static int TrimDoorFrameHeader(MeshFilter f)
    {
        var overlaps = FacadeZFight.Find(f).FindAll(o =>
            o.matA.Contains("DoorWoodDark") && o.matB.Contains("DoorWoodDark") &&
            Mathf.Abs(o.normal.z) > 0.9f);
        if (overlaps.Count == 0) return 0;

        var tr = f.transform;
        var mesh = f.sharedMesh;
        var verts = mesh.vertices;
        var world = new Vector3[verts.Length];
        for (int i = 0; i < verts.Length; i++) world[i] = tr.TransformPoint(verts[i]);

        // Identify the wide horizontal header triangles overlapping the vertical jamb posts.
        var r = f.GetComponent<MeshRenderer>();
        var mats = r.sharedMaterials;
        var woodTris = new List<int[]>();
        for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
            if (mats[s] != null && mats[s].name.Contains("DoorWoodDark"))
                woodTris.Add(mesh.GetTriangles(s));

        // Find the Y band of the overlapping horizontal header and the inner X bounds of the two vertical jambs.
        float headerMinY = float.MaxValue, headerMaxY = float.MinValue;
        float leftOuterMaxX = float.MaxValue, rightOuterMinX = float.MinValue;
        float midX = 0f;
        foreach (var o in overlaps) midX += o.where.center.x;
        midX /= overlaps.Count;

        foreach (var tris in woodTris)
        {
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = world[tris[i]], b = world[tris[i + 1]], c = world[tris[i + 2]];
                float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                float maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float minY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                float maxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                float spanX = maxX - minX, spanY = maxY - minY;
                if (spanX > 0.5f && spanY > 0.02f && spanY < 0.2f &&
                    overlaps.Exists(o => o.where.center.y >= minY - 0.002f && o.where.center.y <= maxY + 0.002f))
                {
                    headerMinY = Mathf.Min(headerMinY, minY);
                    headerMaxY = Mathf.Max(headerMaxY, maxY);
                }
                else if (spanY > 1.5f && spanX > 0.02f && spanX < 0.2f)
                {
                    if (maxX < midX) leftOuterMaxX = Mathf.Min(leftOuterMaxX, maxX);
                    if (minX > midX) rightOuterMinX = Mathf.Max(rightOuterMinX, minX);
                }
            }
        }
        if (headerMinY > headerMaxY || leftOuterMaxX >= rightOuterMinX) return 0;

        var headerVerts = new HashSet<int>();
        foreach (var tris in woodTris)
        {
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = world[tris[i]], b = world[tris[i + 1]], c = world[tris[i + 2]];
                float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                float maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float minY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                float maxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                float minZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                float maxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                if (minY >= headerMinY - 0.001f && maxY <= headerMaxY + 0.001f &&
                    (maxY - minY > 0.01f || maxX - minX > 0.5f) &&
                    overlaps.Exists(o => minZ <= o.where.max.z + 0.002f && maxZ >= o.where.min.z - 0.002f))
                {
                    headerVerts.Add(tris[i]);
                    headerVerts.Add(tris[i + 1]);
                    headerVerts.Add(tris[i + 2]);
                }
            }
        }

        int moved = 0;
        foreach (var v in headerVerts)
        {
            var w = world[v];
            if (w.x < leftOuterMaxX - 1e-4f) { w.x = leftOuterMaxX; verts[v] = tr.InverseTransformPoint(w); moved++; }
            else if (w.x > rightOuterMinX + 1e-4f) { w.x = rightOuterMinX; verts[v] = tr.InverseTransformPoint(w); moved++; }
        }
        if (moved == 0) return 0;
        mesh.vertices = verts;
        mesh.RecalculateBounds();
        return moved;
    }

    public static void Patch()
    {
        int code = 1;
        try
        {
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);
            var patched = new HashSet<Mesh>();
            int moved = 0;
            foreach (var scene in new[] { PreviewScene, NightScene })
            {
                EditorSceneManager.OpenScene(scene);
                foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {
                    if (f.name != "env_room7" || f.sharedMesh == null ||
                        f.GetComponent<MeshRenderer>() == null ||
                        !AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith("Assets/Art/MeshesPBR/") ||
                        !patched.Add(f.sharedMesh)) continue;
                    int count = RecedeWalls(f) + TrimDoorFrameHeader(f);
                    if (count == 0) continue;
                    moved += count;
                    EditorUtility.SetDirty(f.sharedMesh);
                    var collider = f.GetComponent<MeshCollider>();
                    if (collider != null) { collider.sharedMesh = null; collider.sharedMesh = f.sharedMesh; }
                    Debug.Log($"ROOM7_SURFACES_PATCH mesh={AssetDatabase.GetAssetPath(f.sharedMesh)} vertices={count}");
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"ROOM7_SURFACES_SAVED meshes={patched.Count} vertices={moved}");
            code = 0;
        }
        catch (System.Exception e) { Debug.LogException(e); }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
