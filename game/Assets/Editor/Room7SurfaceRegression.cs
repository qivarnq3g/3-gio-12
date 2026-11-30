using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using BaGio12.Gameplay;
using BaGio12.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Independent T3 checks. Never saves a scene or edits a persistent mesh.
[InitializeOnLoad]
public static class Room7SurfaceRegression
{
    const string Scene = "Assets/Scenes/Night01/NightOneRealistic.unity";
    const string Model = "Assets/Art/Models/Environment/env_room7.fbx";
    const string Pbr = "Assets/Art/MeshesPBR/-3316_824754262.asset";
    static string Evidence => Environment.GetEnvironmentVariable("THREEGIO12_T3_IMAGE_DIR") ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../.orca-team/T3/reports/test3-evidence"));
    static int failures;
    static void Check(bool ok, string text) { Debug.Log("T3 " + (ok ? "OK " : "FAIL ") + text); if (!ok) failures++; }
    static MeshFilter Room() => Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f => f.name == "env_room7" && AssetDatabase.GetAssetPath(f.sharedMesh) == Pbr);
    static string Key(Vector3 p) => $"{Mathf.RoundToInt(p.x * 100000)},{Mathf.RoundToInt(p.y * 100000)},{Mathf.RoundToInt(p.z * 100000)}";
    static string Hash(Mesh m)
    {
        using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms))
        {
            foreach (var p in m.vertices) { w.Write(p.x); w.Write(p.y); w.Write(p.z); }
            foreach (var p in m.normals) { w.Write(p.x); w.Write(p.y); w.Write(p.z); }
            foreach (var p in m.tangents) { w.Write(p.x); w.Write(p.y); w.Write(p.z); w.Write(p.w); }
            foreach (var p in m.uv) { w.Write(p.x); w.Write(p.y); }
            foreach (var p in m.uv2) { w.Write(p.x); w.Write(p.y); }
            for (int s = 0; s < m.subMeshCount; s++) foreach (int i in m.GetTriangles(s)) w.Write(i);
            w.Flush(); using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(ms.ToArray())).Replace("-", "");
        }
    }
    public static void Run()
    {
        failures = 0;
        try
        {
            EditorSceneManager.OpenScene(Scene);
            var f = Room(); var m = f.sharedMesh;
            Debug.Log($"T3 SCENE={Scene} hash={Hash(m)} vertices={m.vertexCount} wall_triangles={m.GetIndexCount(4)/3} eye={PlayerGeometry.StandingEye}");
            Check(m.vertexCount == 2276 && m.GetIndexCount(4) == 372, "expected topology");
            Check(m.triangles.All(i => i >= 0 && i < m.vertexCount), "indices in range");
            var world = m.vertices.Select(f.transform.TransformPoint).ToArray(); var ns = m.normals; var ids = m.GetTriangles(4);
            int degenerate = 0, winding = 0, newNormals = 0, inheritedNormalSlope = 0;
            for (int j = 0; j < ids.Length; j += 3)
            {
                var n = Vector3.Cross(world[ids[j+1]]-world[ids[j]],world[ids[j+2]]-world[ids[j]]);
                if (n.sqrMagnitude < 1e-14f) degenerate++;
                else
                {
                    float dot = Vector3.Dot(n.normalized, f.transform.TransformDirection(ns[ids[j]]));
                    if (dot < 0) winding++;
                    if (dot < .999f) { if (ids.Skip(j).Take(3).Any(i=>i>=2244)) newNormals++; else inheritedNormalSlope++; }
                }
            }
            Check(degenerate == 0 && winding == 0 && newNormals == 0, $"wall degenerates={degenerate} wrong_winding={winding} new_wrong_normals={newNormals} inherited_floor_slope_normals={inheritedNormalSlope}");
            OpenEdges(world, ids);
            var c = f.GetComponent<MeshCollider>(); Physics.BakeMesh(m.GetInstanceID(), false); Physics.SyncTransforms();
            Check(c && c.enabled && c.sharedMesh == m, "real room collider uses new mesh");
            bool back = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            int misses = 0, rays = 0;
            foreach (float x in new[] { -3.25f, -2.35f })
            {
                float side = x < -3 ? -1 : 1;
                foreach (float y in new[] { 12.3605f, 12.849f, 12.851f, 13f, 13.3f, 13.449f })
                foreach (float dx in new[] { .0005f, .0025f, .0045f })
                foreach (float z in new[] { -41.5f, -41.8f })
                {
                    var ray = new Ray(new Vector3(x + side*dx, y, z), z > -41.65f ? Vector3.back : Vector3.forward);
                    rays++; if (!c.Raycast(ray, out _, .4f)) misses++;
                }
                foreach (float dx in new[] { .0005f, .0025f, .0045f })
                foreach (float z in new[] { -41.695f, -41.65f, -41.605f })
                {
                    rays++; if (!c.Raycast(new Ray(new Vector3(x+side*dx,12.35f,z),Vector3.up),out var h,.02f) || Mathf.Abs(h.point.y-12.36f)>.0001f) misses++;
                }
            }
            Physics.queriesHitBackfaces = back;
            Check(misses == 0, $"real cooked collider step_and_T_rays={rays} misses={misses}");
            BackJunctions(f);
            Check(new[]{2256,2257,2258,2259,2272,2273,2274,2275}.All(i=>m.tangents[i].w==1f),"step cap tangent handedness +1");
            var door = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(x=>x.name=="env_room7_door");
            Check(door.GetComponent<MeshCollider>()?.sharedMesh==door.sharedMesh,"leaf collider retained");
            Overlaps(f, door);
        }
        catch (Exception e) { Debug.LogException(e); failures++; }
        Debug.Log($"T3_STATIC_RESULT failures={failures}"); EditorApplication.Exit(failures==0?0:1);
    }
    static void BackJunctions(MeshFilter f)
    {
        var c=f.GetComponent<MeshCollider>();int rays=0,misses=0;bool back=Physics.queriesHitBackfaces;Physics.queriesHitBackfaces=true;
        Action<Vector3,Vector3,float,string> cast=(p,d,length,label)=>
        {
            rays++;if(!c.Raycast(new Ray(p,d.normalized),out var hit,length))
            {misses++;if(misses<12)Debug.Log($"T3 BACK_MISS {label} origin={p:F6} dir={d:F3}");}
        };
        try
        {
            foreach(float x in new[]{-5.6995f,-5.6975f,-5.695f,-5.68f,-4f,-2f,-1.97f,-1.955f,-1.9505f})
            foreach(float y in new[]{10.201f,10.319f,10.321f,11.82f,12.55f,12.95f,13.446f,13.4495f})
                cast(new Vector3(x,y,-47.7f),Vector3.back,.15f,"rear face/corner/skirt edge/ceiling edge");
            foreach(float y in new[]{10.321f,11.82f,13.44f})foreach(float z in new[]{-47.7945f,-47.792f,-47.788f,-47.78f})
            {
                cast(new Vector3(-5.66f,y,z),Vector3.left,.06f,"west junction");
                cast(new Vector3(-1.99f,y,z),Vector3.right,.06f,"east junction");
            }
            foreach(float x in new[]{-5.68f,-4f,-1.97f})foreach(float z in new[]{-47.794f,-47.792f,-47.78f})
            {
                cast(new Vector3(x,10.4f,z),Vector3.down,.3f,"floor/skirt junction");
                cast(new Vector3(x,13.4f,z),Vector3.up,.1f,"ceiling junction");
            }
            foreach(float y in new[]{10.321f,11.82f,13.449f})
            {
                cast(new Vector3(-5.68f,y,-47.775f),new Vector3(-1,0,-1),.06f,"diagonal west corner");
                cast(new Vector3(-1.97f,y,-47.775f),new Vector3(1,0,-1),.06f,"diagonal east corner");
            }
        }
        finally{Physics.queriesHitBackfaces=back;}
        Check(misses==0,$"cooked real collider rear/side/floor/ceiling/skirt junction rays={rays} misses={misses}");
        var v=f.sharedMesh.vertices;
        Check(Enumerable.Range(772,4).All(i=>Mathf.Abs(v[i].z+47.795f)<.00002f),"rear face at -47.795");
        foreach(int start in new[]{1908,1932})
        {var p=Enumerable.Range(start,24).Select(i=>v[i]).ToArray();Check(Mathf.Abs(p.Max(a=>a.z)-p.Min(a=>a.z)-.003f)<.00002f&&Mathf.Abs(p.Min(a=>a.z)+47.795f)<.00002f,$"rear mold box {start} remains 3mm proud");}
    }
    static void OpenEdges(Vector3[] v, int[] ids)
    {
        var points = ids.Select(i=>v[i]).GroupBy(Key).Select(g=>g.First()).ToArray();
        var edges = new Dictionary<string,(int count,Vector3 a,Vector3 b)>();
        for(int j=0;j<ids.Length;j+=3) for(int k=0;k<3;k++)
        {
            var a=v[ids[j+k]];var b=v[ids[j+(k+1)%3]];var d=b-a;float l=d.sqrMagnitude;
            if(l<1e-14f)continue;
            var ts=new List<float>{0,1};
            foreach(var p in points)
            {float t=Vector3.Dot(p-a,d)/l;if(t>1e-5f&&t<1-1e-5f&&(p-(a+d*t)).sqrMagnitude<1e-10f)ts.Add(t);}
            var sorted=ts.OrderBy(t=>t).ToList();
            for(int q=0;q<sorted.Count-1;q++)
            {
                var p=a+d*sorted[q];var r=a+d*sorted[q+1];var ka=Key(p);var kb=Key(r);if(ka==kb)continue;
                string key=string.CompareOrdinal(ka,kb)<0?ka+"|"+kb:kb+"|"+ka;
                edges.TryGetValue(key,out var old);edges[key]=(old.count+1,p,r);
            }
        }
        var bad=edges.Values.Where(e=>e.count==1).Where(e=>
        {var p=(e.a+e.b)/2;return p.y>12.359f&&p.y<13.451f&&p.z> -41.701f&&p.z< -41.599f&&(Mathf.Abs(p.x+3.25f)<.007f||Mathf.Abs(p.x+2.35f)<.007f);}).ToList();
        foreach(var e in bad.Take(15))Debug.Log($"T3 OPEN_EDGE {e.a:F6}->{e.b:F6}");
        Check(bad.Count==0,$"geometric open edges at step/T={bad.Count} (collinear subdivision tolerance=10um)");
    }
    static List<Vector3> Eyes()
    {
        var eyes=new List<Vector3>{new Vector3(-3.27f,11.79f,-41.10f),new Vector3(-3.08f,11.82f,-43.65f)};
        for(float x=-5.5f;x< -1.6f;x+=.65f)for(float z=-40.65f;z> -47.5f;z-=.65f)
        {
            if(!Physics.Raycast(new Vector3(x,10.9f,z),Vector3.down,out var h,1.1f,PlayerGeometry.WorldMask,QueryTriggerInteraction.Ignore)||h.point.y<10f)continue;
            var feet=h.point+Vector3.up*.03f;
            if(!Physics.CheckCapsule(feet+Vector3.up*.6f,feet+Vector3.up*1.5f,.27f,PlayerGeometry.WorldMask,QueryTriggerInteraction.Ignore))eyes.Add(feet+Vector3.up*PlayerGeometry.StandingEye);
        }
        return eyes;
    }
    static string Mat(MeshFilter f,int triangle)
    {
        int i=triangle*3;var m=f.sharedMesh;var mats=f.GetComponent<MeshRenderer>().sharedMaterials;
        for(int s=0;s<m.subMeshCount;s++)if(i>=m.GetIndexStart(s)&&i<m.GetIndexStart(s)+m.GetIndexCount(s))return mats[s]?.name??"null";
        return "?";
    }
    static bool Plain(MeshFilter f,string name)
    {var m=f.GetComponent<MeshRenderer>().sharedMaterials.FirstOrDefault(x=>x&&x.name==name);return !m||m.GetTexturePropertyNames().All(p=>!m.GetTexture(p));}
    static void Overlaps(MeshFilter room,MeshFilter door)
    {
        var eyes=Eyes();var probes=new List<GameObject>();var map=new Dictionary<Collider,MeshFilter>();
        var region=new Bounds(new Vector3(-3.5f,11.5f,-43f),new Vector3(15,8,18));
        foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if(!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||!f.gameObject.activeInHierarchy||!r.bounds.Intersects(region))continue;
            var g=new GameObject("T3 geometry probe"){layer=31,hideFlags=HideFlags.DontSave};g.transform.SetParent(f.transform,false);
            var c=g.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;map[c]=f;probes.Add(g);
        }
        Physics.SyncTransforms();bool back=Physics.queriesHitBackfaces;Physics.queriesHitBackfaces=true;
        int visible=0,raw=0,cross=0,rays=0;var samples=new List<string>();
        try
        {
            var centroid=typeof(VisibleZFight).GetMethod("Centroid",BindingFlags.NonPublic|BindingFlags.Static);
            foreach(var f in new[]{room,door})
            {
                var world=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();
                foreach(var o in FacadeZFight.Find(f).Where(o=>o.area>.002f))
                {
                    raw++;if(o.sa==o.sb&&Plain(f,o.matA))continue;
                    var ia=f.sharedMesh.GetTriangles(o.sa);var ib=f.sharedMesh.GetTriangles(o.sb);
                    var a=Enumerable.Range(0,3).Select(k=>world[ia[o.a*3+k]]).ToArray();var b=Enumerable.Range(0,3).Select(k=>world[ib[o.b*3+k]]).ToArray();
                    if(Mathf.Abs(Vector3.Dot(o.normal,b[0]-a[0]))>.0001f)continue;
                    var at=(Vector3)centroid.Invoke(null,new object[]{a,b,o.normal});
                    foreach(var eye in eyes)
                    {
                        var start=at+o.normal*.01f;if(Vector3.Dot(eye-start,o.normal)<.05f)continue;
                        if(!Physics.Linecast(start,eye,1<<31,QueryTriggerInteraction.Ignore))
                        {visible++;samples.Add($"internal {f.name} {o.matA}|{o.matB} area={o.area:F6} at={at:F4} eye={eye:F3}");break;}
                    }
                }
            }
            foreach(var eye in eyes)for(int yaw=0;yaw<360;yaw+=30)foreach(int pitch in new[]{-35,0,30})
            for(int u=0;u<7;u++)for(int v=0;v<5;v++)
            {
                var dir=Quaternion.Euler(pitch,yaw,0)*new Vector3((u-3)*.22f,(v-2)*.22f,1).normalized;rays++;
                var hits=Physics.RaycastAll(eye,dir,12,1<<31,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).ToArray();
                if(hits.Length<2||Vector3.Dot(hits[0].normal,dir)>=0)continue;
                for(int k=1;k<hits.Length&&hits[k].distance-hits[0].distance<.00015f;k++)
                {
                    var a=map[hits[0].collider];var b=map[hits[k].collider];
                    if(a!=room&&a!=door&&b!=room&&b!=door)continue;
                    if(Vector3.Dot(hits[k].normal,hits[0].normal)<.995f)continue;
                    string ma=Mat(a,hits[0].triangleIndex),mb=Mat(b,hits[k].triangleIndex);if(ma==mb&&Plain(a,ma))continue;
                    cross++;if(samples.Count<20)samples.Add($"cross {a.name}/{ma}/tri{hits[0].triangleIndex}|{b.name}/{mb}/tri{hits[k].triangleIndex} gap_mm={(hits[k].distance-hits[0].distance)*1000:F6} n={hits[0].normal:F3}/{hits[k].normal:F3} at={hits[0].point:F4} eye={eye:F3}");break;
                }
            }
        }
        finally{Physics.queriesHitBackfaces=back;foreach(var p in probes)Object.DestroyImmediate(p);}
        foreach(var s in samples.Take(20))Debug.Log("T3 VISIBLE "+s);
        Check(visible==0&&cross==0,$"room7 visibility eyes={eyes.Count} raw_internal={raw} visible_internal={visible} cross_rays={rays} visible_cross={cross}");
    }
    static HashSet<string> RegionTriangles(MeshFilter f)
    {
        var m=f.sharedMesh;var v=m.vertices;var mats=f.GetComponent<MeshRenderer>().sharedMaterials;var result=new HashSet<string>();
        for(int s=0;s<m.subMeshCount;s++)
        {
            string name=mats[s]?.name??"null";
            if(!name.Contains("WallPaintOffWhite")&&!name.Contains("DoorWoodDark")&&!name.Contains("WallPlinthGray"))continue;
            var ids=m.GetTriangles(s);
            for(int j=0;j<ids.Length;j+=3)
            {
                var p=new[]{v[ids[j]],v[ids[j+1]],v[ids[j+2]]};
                bool doorway=p.Any(x=>x.x> -2.82f&&x.x< -1.78f&&x.y>12.299f&&x.z> -41.73f&&x.z< -41.57f);
                bool sill=p.Any(x=>x.y>10.99f&&x.y<11.001f&&x.x> -1.51f&&x.x< -1.22f&&x.z> -45.76f&&x.z< -44.24f);
                if(doorway||sill)result.Add(name.Replace("M_","")+":"+string.Join("|",p.Select(Key).OrderBy(x=>x)));
            }
        }return result;
    }
    static HashSet<string> BackRegionTriangles(MeshFilter f)
    {
        var m=f.sharedMesh;var v=m.vertices;var mats=f.GetComponent<MeshRenderer>().sharedMaterials;var set=new HashSet<string>();
        for(int s=0;s<m.subMeshCount;s++)
        {
            string name=mats[s]?.name??"null";
            if(!name.Contains("WallPaintOffWhite")&&!name.Contains("WallMoldStain"))continue;
            // PBR converts slot 11 MoldStain to White. Preserve its role, not its display material name.
            string role=s==11?"Mold":"Wall";var ids=m.GetTriangles(s);
            for(int j=0;j<ids.Length;j+=3)
            {
                var p=new[]{v[ids[j]],v[ids[j+1]],v[ids[j+2]]};
                if(p.All(a=>a.z< -47.79f))set.Add(role+":"+string.Join("|",p.Select(Key).OrderBy(k=>k)));
            }
        }
        return set;
    }
    public static void ImportRun()
    {
        failures=0;try
        {
            EditorSceneManager.OpenScene(Scene);var pbr=Room();var before=Hash(pbr.sharedMesh);
            AssetDatabase.ImportAsset(Model,ImportAssetOptions.ForceUpdate);
            var root=AssetDatabase.LoadAssetAtPath<GameObject>(Model);var source=root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="env_room7");
            var a=RegionTriangles(source);var b=RegionTriangles(pbr);int missing=b.Except(a).Count(),extra=a.Except(b).Count();
            Check(missing==0&&extra==0,$"source/PBR local geometry wall/wood/sill region source={a.Count} pbr={b.Count} missing={missing} extra={extra}; excludes UV2 atlas and lower floor polish");
            foreach(var k in b.Except(a).Take(4))Debug.Log("T3 SOURCE_MISSING "+k);
            var sa=BackRegionTriangles(source);var sb=BackRegionTriangles(pbr);
            string sourceMold=source.GetComponent<MeshRenderer>().sharedMaterials[11].name,pbrMold=pbr.GetComponent<MeshRenderer>().sharedMaterials[11].name;
            Check(sourceMold.Contains("WallMoldStain")&&pbrMold.Contains("WallPaintOffWhite"),$"back mold material mapping FBX={sourceMold} PBR={pbrMold}");
            Check(sa.Count>30&&sa.SetEquals(sb),$"source/PBR back wall+mold triangles source={sa.Count} pbr={sb.Count} missing={sb.Except(sa).Count()} extra={sa.Except(sb).Count()}; role-normalized geometry, excludes UV2 atlas");
            foreach(var k in sb.Except(sa).Take(5))Debug.Log("T3 BACK_SOURCE_MISSING "+k);
            Debug.Log($"T3 PBR_FULL_ATTRIBUTE_HASH before_clone={before}");
            var g=new GameObject("T3 transient PBR clone"){hideFlags=HideFlags.DontSave};g.transform.SetPositionAndRotation(pbr.transform.position,pbr.transform.rotation);g.transform.localScale=pbr.transform.lossyScale;
            var f=g.AddComponent<MeshFilter>();f.sharedMesh=Object.Instantiate(pbr.sharedMesh);g.AddComponent<MeshRenderer>().sharedMaterials=pbr.GetComponent<MeshRenderer>().sharedMaterials;
            var trim=typeof(Room7ZFight).GetMethod("TrimDoorFrameHeader",BindingFlags.NonPublic|BindingFlags.Static);
            for(int i=1;i<=2;i++){var h=Hash(f.sharedMesh);int n=Room7ZFight.RecedeWalls(f)+(int)trim.Invoke(null,new object[]{f});Check(n==0&&h==Hash(f.sharedMesh),$"clone patch round={i} moved={n} vertices={f.sharedMesh.vertexCount} wall_tris={f.sharedMesh.GetIndexCount(4)/3}");}
            Object.DestroyImmediate(f.sharedMesh);Object.DestroyImmediate(g);Check(before==Hash(pbr.sharedMesh),"persistent PBR unchanged during import/clone checks hash="+Hash(pbr.sharedMesh));
        }catch(Exception e){Debug.LogException(e);failures++;}
        Debug.Log($"T3_IMPORT_RESULT failures={failures}");EditorApplication.Exit(failures==0?0:1);
    }
    static NightOneDirector story;static NightRoomDoor roomDoor;static Mesh leafMesh;static Vector3 closedPos;static Quaternion closedRot;static int stage,frame,shot;static bool opened,contact;static double next,deadline;static List<(string name,Vector3 eye,Quaternion rot)> shots;
    static Room7SurfaceRegression(){if(SessionState.GetBool("T3Play",false))EditorApplication.playModeStateChanged+=Changed;}
    public static void PlayRun()
    {
        EditorSceneManager.OpenScene(Scene);SessionState.SetBool("T3Play",true);EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange s)
    {
        if(s!=PlayModeStateChange.EnteredPlayMode)return;
        failures=0;stage=0;shot=0;frame=0;opened=false;deadline=EditorApplication.timeSinceStartup+180;next=EditorApplication.timeSinceStartup+3;
        Application.runInBackground=true;EditorApplication.update+=Tick;
    }
    static void Capture(string name,Vector3 eye,Quaternion rotation)
    {
        var cam=story.player.eyes;var oldPos=cam.transform.position;var oldRot=cam.transform.rotation;var oldTarget=cam.targetTexture;
        cam.transform.SetPositionAndRotation(eye,rotation);var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();
        try
        {
            RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
            var active=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();RenderTexture.active=active;
            Directory.CreateDirectory(Evidence);File.WriteAllBytes(Path.Combine(Evidence,name+".png"),tex.EncodeToPNG());Object.DestroyImmediate(tex);
            Debug.Log($"T3 GPU_IMAGE {name}.png eye={eye:F5} rotation={rotation.eulerAngles:F3} fov={cam.fieldOfView} device={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType}");
        }
        finally{cam.targetTexture=oldTarget;cam.transform.SetPositionAndRotation(oldPos,oldRot);rt.Release();Object.DestroyImmediate(rt);}
    }
    static void CaptureBackDetails(string state)
    {
        var eye=new Vector3(-3.08f,11.82f,-43.65f);int sample=0;
        foreach(float dx in new[]{0f,0f,-.025f,.025f})Capture($"rear_{state}_{sample++}_{dx:F3}",eye+Vector3.right*dx,Quaternion.Euler(0,180,0));
        foreach(var target in new[]{("west_corner",new Vector3(-5.70f,12f,-47.795f)),("east_corner",new Vector3(-1.95f,12f,-47.795f)),("rear_skirt",new Vector3(-3.4f,10.32f,-47.79f)),("rear_ceiling",new Vector3(-3.4f,13.45f,-47.79f)),("rear_mold",new Vector3(-2.4f,13f,-47.792f))})
        foreach(float dx in new[]{0f,.025f})
        {var e=eye+Vector3.right*dx;Capture($"{target.Item1}_{state}_{dx:F3}",e,Quaternion.LookRotation(target.Item2-e));}
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.timeSinceStartup<next)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("T3 Play timeout");
            switch(stage)
            {
                case 0:
                    story=Object.FindFirstObjectByType<NightOneDirector>();roomDoor=Object.FindFirstObjectByType<NightRoomDoor>();
                    story.player.ResumeControl();foreach(var o in story.observers)o.enabled=false;
                    closedPos=roomDoor.leaf.position;closedRot=roomDoor.leaf.rotation;leafMesh=roomDoor.leaf.GetComponent<MeshFilter>().sharedMesh;
                    Check(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,"GPU available "+SystemInfo.graphicsDeviceName);
                    Check(!roomDoor.GetComponent<Collider>().isTrigger,"door initially physically locked");
                    Check(roomDoor.leaf.GetComponent<MeshCollider>()?.enabled==true,"leaf collider enabled");
                    // Story fixture stops at Exploration; opening itself must go through the real interaction.
                    story.State.stage=NightStage.Exploration;story.State.hasNganPhone=true;story.Act(NightAction.Gate);
                    Check(story.State.helpedLien,"real gate action accepted");
                    story.player.Teleport(new Vector3(-2.8f,10.22f,-41.05f),180);story.player.RestoreView(13,false);
                    shots=new List<(string,Vector3,Quaternion)>();
                    foreach(var state in new[]{"closed","open"})
                    {
                        foreach(var p in new[]{("photo4",new Vector3(-3.27f,11.79f,-41.10f),Quaternion.Euler(13,122,0)),("photo7",new Vector3(-3.08f,11.82f,-43.65f),Quaternion.Euler(29,144,0))})
                        {int view=0;foreach(float dx in new[]{0f,0f,-.025f,.025f})shots.Add(($"{p.Item1}_{state}_{view++}_{dx:F3}",p.Item2+Vector3.right*dx,p.Item3));}
                        foreach(var p in new[]{("upper_out",new Vector3(-2.8f,11.79f,-41.05f)),("upper_in",new Vector3(-2.8f,11.82f,-42.5f))})
                        foreach(float dx in new[]{0f,.025f}){var eye=p.Item2+Vector3.right*dx;shots.Add(($"{p.Item1}_{state}_{dx:F3}",eye,Quaternion.LookRotation(new Vector3(-2.8f,12.95f,-41.65f)-eye)));}
                    }
                    Capture("warmup_not_evidence",new Vector3(-3.27f,11.79f,-41.10f),Quaternion.Euler(13,122,0));
                    stage=1;next=EditorApplication.timeSinceStartup+1;break;
                case 1:
                    if(shot==12&&!opened)
                    {
                        CaptureBackDetails("closed");
                        roomDoor.GetComponent<NightInteraction>().HandleInput(story.player,true,true);
                        Check(story.State.stage==NightStage.Room,"real Room interaction transitions to Room");opened=true;stage=2;next=EditorApplication.timeSinceStartup+.8;break;
                    }
                    if(shot>=shots.Count){stage=3;break;}
                    var s=shots[shot++];Capture(s.name,s.eye,s.rot);next=EditorApplication.timeSinceStartup+.2;break;
                case 2:
                    var expect=roomDoor.hinge+Quaternion.AngleAxis(roomDoor.openAngle,Vector3.up)*(closedPos-roomDoor.hinge);
                    Check(Vector3.Distance(roomDoor.leaf.position,expect)<.001f&&Quaternion.Angle(roomDoor.leaf.rotation,Quaternion.AngleAxis(roomDoor.openAngle,Vector3.up)*closedRot)<.01f,"actual leaf rotated around hinge");
                    Check(roomDoor.leaf.GetComponent<MeshFilter>().sharedMesh==leafMesh&&leafMesh.subMeshCount==3&&roomDoor.leaf.GetComponent<MeshRenderer>().sharedMaterials.Length==3,"leaf/wood/handle submeshes remain on same moving transform");
                    Check(roomDoor.GetComponent<Collider>().isTrigger,"real interaction collider becomes trigger");
                    stage=4;frame=0;story.player.Teleport(new Vector3(-2.8f,10.22f,-41.05f),180);next=EditorApplication.timeSinceStartup+.1;break;
                case 4:
                    story.player.ResumeControl();story.player.GetComponent<CharacterController>().Move(new Vector3(0,-.01f,-.025f));frame++;
                    if(frame>=50)
                    {
                        var body=story.player.GetComponent<CharacterController>();
                        Check(body.bounds.max.z< -41.71f&&story.player.transform.position.y>10f&&story.InRoom,$"walk through opened door feet={story.player.transform.position:F4} capsule_back_z={body.bounds.max.z:F5} InRoom={story.InRoom}; whole capsule beyond room-side wall plane -41.70");
                        stage=1;next=EditorApplication.timeSinceStartup+.2;
                    }break;
                case 3:
                    CaptureBackDetails("open");
                    roomDoor.SetFollowupLocked(true);stage=5;next=EditorApplication.timeSinceStartup+.8;break;
                case 5:
                    Check(Vector3.Distance(roomDoor.leaf.position,closedPos)<.001f&&Quaternion.Angle(roomDoor.leaf.rotation,closedRot)<.01f,"real followup lock closes leaf");
                    Check(!roomDoor.GetComponent<Collider>().isTrigger,"closed door blocks again");
                    Physics.SyncTransforms();Check(Physics.Raycast(new Vector3(-2.8f,10.9f,-41.05f),Vector3.back,out var floorOrDoor,1f,PlayerGeometry.WorldMask,QueryTriggerInteraction.Ignore),"closed door ray blocked");
                    stage=6;frame=0;contact=false;story.player.Teleport(new Vector3(-4.5f,10.23f,-47.1f),180);next=EditorApplication.timeSinceStartup+.1;break;
                case 6:
                    story.player.ResumeControl();var rearBody=story.player.GetComponent<CharacterController>();
                    contact|=(rearBody.Move(new Vector3(0,-.01f,-.04f))&CollisionFlags.Sides)!=0;frame++;
                    if(frame>=30)
                    {
                        Check(contact&&rearBody.bounds.min.z> -47.81f&&story.player.transform.position.z< -47.35f&&story.player.transform.position.y>10.1f,$"actual rear wall collision contact={contact} feet={story.player.transform.position:F5} capsule_front_z={rearBody.bounds.min.z:F5}");
                        stage=7;frame=0;contact=false;story.player.Teleport(new Vector3(-5.3f,10.23f,-47.3f),225);
                    }break;
                case 7:
                    story.player.ResumeControl();var cornerBody=story.player.GetComponent<CharacterController>();
                    contact|=(cornerBody.Move(new Vector3(-.025f,-.01f,-.025f))&CollisionFlags.Sides)!=0;frame++;
                    if(frame>=30)
                    {
                        Check(contact&&cornerBody.bounds.min.x> -5.72f&&cornerBody.bounds.min.z> -47.82f&&story.player.transform.position.y>10.1f,$"actual west/rear corner collision contact={contact} feet={story.player.transform.position:F5} capsule_min={cornerBody.bounds.min:F5}");
                        Debug.Log($"T3_PLAY_RESULT failures={failures} images={shot} scene={Scene}");Finish();
                    }break;
            }
        }catch(Exception e){Debug.LogException(e);failures++;Finish();}
    }
    static void Finish(){SessionState.SetBool("T3Play",false);EditorApplication.update-=Tick;EditorApplication.Exit(failures==0?0:1);}
}
