using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

public static class HarvestFarmBuilder
{
    const string Folder = "Assets/Scenery/HarvestFarm";
    static Transform group;
    static Mesh gem, cone;
    static Material wood, trim, cream, soil, lawn, leaf, gold, pine, stone, sand, red, pumpkin, glass, dark, water, foam, pink, white;
    static Material[] tiles, grass, rocks;

    static Vector3 P(float x, float y, float z) => new Vector3(x,y,z);
    static float R(float a, float b) => Random.Range(a,b);

    [MenuItem("Tools/Kitchen Story/Build Harvest Farm")]
    public static void Build()
    {
        const string path = "Assets/Scenes/HarvestFarm.unity";
        if (!Application.isBatchMode)
        {
            if (System.IO.File.Exists(path) && !EditorUtility.DisplayDialog("Build Harvest Farm", "Replace the existing HarvestFarm scene?", "Replace", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        }
        var previousRandom = Random.state;
        try
        {
            Random.InitState(632);
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Scenery", "HarvestFarm");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Palette();
            gem = Shape("Faceted stone", 9, new[] {0f,.77f,1f,.68f,0f}, new[] {-.5f,-.34f,-.04f,.33f,.5f});
            cone = Shape("Pine bough", 10, new[] {0f,1f,.72f,.31f,0f}, new[] {-.5f,-.46f,-.22f,.19f,.5f});
            Landscape();
            Cottage();
            Garden();
            Lighting();
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
        }
        finally { Random.state = previousRandom; }
    }

    static void Palette()
    {
        wood=M("Honey oak","A76A3D"); trim=M("Dark oak","68412C"); cream=M("Lime plaster","F5D7A2");
        soil=M("Garden soil","634131"); lawn=M("Meadow","91A952"); leaf=M("Orchard green","899D3C");
        gold=M("Sunlit foliage","C1BC4D"); pine=M("Fir green","466B48"); stone=M("Warm limestone","BCA58E");
        sand=M("Dusty path","D5B076"); red=M("Apple red","D54D2B"); pumpkin=M("Pumpkin","EF8C29");
        glass=M("Amber window","FFC157", .65f); dark=M("Iron","403431"); water=M("Lake turquoise","439EA9",.10f);
        foam=M("Water glints","AEE5E4",.18f); pink=M("Orchard blossom","EBA0A4"); white=M("Ivory","FFF0D6");
        tiles=new[] { M("Tile salmon","DE784C"), M("Tile terracotta","C75D37"), M("Tile ochre","E88C54"), M("Tile burnt orange","B95835") };
        grass=new[] { lawn, M("Meadow gold","A9B35A"), M("Meadow moss","80964A"), M("Meadow lime","99AB50") };
        rocks=new[] { stone, M("Rose granite","A89180"), M("Pale rock","D3BFA5") };
    }

    static Material M(string title, string hex, float glow=0)
    {
        string path = "Assets/Materials/HarvestFarm/"+title+".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material,path);
        }
        ColorUtility.TryParseHtmlString("#"+hex,out Color color);
        material.color=color;
        material.SetFloat("_Glossiness", title=="Lake turquoise" ? .65f : .12f);
        if(glow>0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor",color*glow);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static Mesh Shape(string title, int sides, float[] radii, float[] heights)
    {
        var verts = new List<Vector3>();
        Vector3 Point(int ring,int i)
        {
            float a=(i+(ring%2)*.35f)*Mathf.PI*2/sides;
            return P(Mathf.Cos(a)*radii[ring],heights[ring],Mathf.Sin(a)*radii[ring]);
        }
        for(int j=0;j<radii.Length-1;j++)
        for(int i=0;i<sides;i++)
        {
            var a=Point(j,i); var b=Point(j,i+1); var c=Point(j+1,i); var d=Point(j+1,i+1);
            if(radii[j]>0) verts.AddRange(new[]{a,c,b});
            if(radii[j+1]>0) verts.AddRange(new[]{b,c,d});
        }
        var mesh=new Mesh {name=title};
        mesh.SetVertices(verts);
        var indices=new int[verts.Count];
        for(int i=0;i<indices.Length;i++) indices[i]=i;
        mesh.triangles=indices;
        mesh.RecalculateNormals();
        string path="Assets/Models/Scenery/HarvestFarm/"+title+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing==null) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
        EditorUtility.CopySerialized(mesh,existing);
        UnityEngine.Object.DestroyImmediate(mesh);
        return existing;
    }

    static void Layer(string title) => group = new GameObject(title).transform;
    static GameObject Box(string title, Material m, Vector3 pos, Vector3 size, Vector3 angles=default)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return Place(go,title,m,pos,size,angles);
    }
    static GameObject Form(string title, Material m, Vector3 pos, Vector3 size, Mesh mesh=null, float yaw=0)
    {
        var go=new GameObject();
        go.AddComponent<MeshFilter>().sharedMesh=mesh==null ? gem : mesh;
        go.AddComponent<MeshRenderer>();
        return Place(go,title,m,pos,size,P(0,yaw,0));
    }
    static GameObject Place(GameObject go,string title,Material m,Vector3 pos,Vector3 size,Vector3 angles)
    {
        go.name=title;
        go.transform.SetParent(group,false);
        go.transform.SetPositionAndRotation(pos,Quaternion.Euler(angles));
        go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=m;
        return go;
    }
    static void Beam(string title,Material m,Vector3 a,Vector3 b,float width,float depth=0)
    {
        var go=Box(title,m,(a+b)*.5f,P(width,Vector3.Distance(a,b),depth>0?depth:width));
        go.transform.rotation=Quaternion.FromToRotation(Vector3.up,b-a);
    }
    static Material Pick(Material[] set) => set[Random.Range(0,set.Length)];

    static void Landscape()
    {
        Layer("Meadow and lakeshore");
        Box("Meadow base",lawn,P(0,-.39f,4),P(83,.72f,87));
        Form("Lake",water,P(-15,.025f,17),P(16,.055f,14),null,12);
        for(int i=0;i<72;i++)
        {
            float a=R(0,Mathf.PI*2), t=Mathf.Sqrt(R(0,.83f));
            Form("Ripples",i%4==0?foam:water,P(-15+Mathf.Cos(a)*13*t,.064f,17+Mathf.Sin(a)*11*t),P(R(.14f,1.1f),.012f,R(.04f,.12f)));
        }
        for(int i=0;i<44;i++)
        {
            float a=i*2*Mathf.PI/44;
            Form("Shore stone",Pick(rocks),P(-15+Mathf.Cos(a)*14,R(.02f,.22f),17+Mathf.Sin(a)*12),P(R(.25f,1.15f),R(.3f,1),R(.25f,.8f)),null,R(0,360));
        }
        Layer("Hills, pines and waterfall");
        for(int i=0;i<21;i++)
        {
            float x=-54+i*5.4f, z=R(41,55), h=R(9,21);
            Form("Distant mountain",i%3==0 ? stone : Pick(grass),P(x,h*.12f,z),P(R(7,15),h,R(7,15)),null,R(0,360));
        }
        for(int i=0;i<48;i++)
        {
            float x=R(-43,37), z=R(29,41);
            Form("Rocky hillside",Pick(rocks),P(x,.3f,z),P(R(1,5),R(1.5f,5.7f),R(1,4)),null,R(0,360));
            Tree(x,z,R(.8f,1.7f),true);
        }
        for(int i=0;i<8;i++)
        {
            float x=-17+(i-4)*.22f;
            Box("Waterfall",i%3==0?foam:water,P(x,1.45f,28),P(.28f,3,.19f),P(-13,0,R(-5,5)));
            Form("Falls foam",foam,P(x+R(-.35f,.35f),.12f,27.45f+R(-.4f,.4f)),P(.43f,.18f,.36f));
        }
        Layer("Orchard");
        Tree(-9,-7,1.48f,false,true);
        Tree(-9,7,1.1f,false,false,true);
        Tree(11,4,1.18f,false,true);
        Tree(-22,11,1.26f,false);
        for(int i=0;i<13;i++) Tree(-27+i*3.45f,R(14,24),R(.6f,1.15f),i%3!=0);
        for(int i=0;i<7;i++) Tree(R(12,20),R(7,26),R(.75f,1.4f),true);
        Layer("Arched timber footbridge");
        for(int i=0;i<=20;i++)
        {
            float t=i/20f, z=8.4f+t*4.6f, y=.22f+.8f*Mathf.Sin(t*Mathf.PI);
            Box("Bridge plank",i%3==0?trim:wood,P(-12,y,z),P(2.05f,.15f,.23f));
            if(i%4!=0)continue;
            for(int side=-1;side<=1;side+=2)
            {
                float x=-12+side*.98f;
                Box("Bridge post",wood,P(x,y+.42f,z),P(.15f,.95f,.15f));
                if(i<20)
                    for(int rail=1;rail<=2;rail++)
                        Beam("Curved rail",wood,P(x,y+rail*.32f,z),P(x,.22f+.8f*Mathf.Sin((t+.2f)*Mathf.PI)+rail*.32f,z+.92f),.11f);
            }
        }
        Layer("Clouds");
        for(int i=0;i<10;i++)
        {
            float x=-58+i*12.6f,z=R(39,65),y=R(16,26);
            for(int j=0;j<6;j++)
            {
                var cloud=Form("Cloud",white,P(x+j*1.6f,y+R(-.6f,1.15f),z+R(-1,1)),P(R(2,4),R(1.2f,3.4f),R(1.8f,3.3f)));
                cloud.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
        }
    }

    static void Tree(float x,float z,float s,bool fir,bool apples=false,bool blossom=false)
    {
        var basePos=P(x,0,z);
        Vector3 T(float a,float b,float c)=>basePos+P(a,b,c)*s;
        Beam("Trunk",wood,T(0,0,0),T(.17f,3.2f,0),.42f*s,.49f*s);
        if(fir)
        {
            for(int i=0;i<4;i++)
                Form("Fir tier",i%2==0?pine:leaf,T(.14f,1.85f+i*.94f,0),P((1.48f-i*.27f)*s,1.75f*s,(1.32f-i*.24f)*s),cone,R(0,360));
            return;
        }
        for(int i=0;i<10;i++)
        {
            float a=i*2.4f, r=i<3?.45f:1.12f;
            var end=T(Mathf.Cos(a)*r,2.5f+R(-.1f,1.2f),Mathf.Sin(a)*r);
            Beam("Branch",wood,T(0,1.2f,0),end,.21f*s);
            Form("Canopy",blossom?(i%3==0?white:pink):(i%3==0?gold:leaf),end,P(R(.75f,1.17f)*s,R(.95f,1.65f)*s,R(.75f,1.16f)*s),null,R(0,360));
            if(apples)
            {
                var fruit=end+P(Mathf.Cos(a)*.63f,-.43f,Mathf.Sin(a)*.63f)*s;
                Form("Apple",i%4==0?pumpkin:red,fruit,P(.17f,.27f,.17f)*s);
                Beam("Apple stem",trim,fruit,fruit+P(.02f,.19f,0)*s,.026f*s);
            }
        }
    }
    static void Cottage()
    {
        Layer("Farmhouse — plaster and timber");
        float x=4.4f,z=4;
        Vector3 H(float a,float b,float c)=>P(x+a,b,z+c);
        Box("Stone foundation",stone,H(0,.24f,0),P(8.35f,.48f,5.7f));
        Box("Plaster walls",cream,H(0,1.91f,0),P(8,3.04f,5.4f));
        var gable = GableMesh();
        Form("Front gable plaster",cream,H(0,3.39f,-2.67f),Vector3.one,gable);
        Form("Rear gable plaster",cream,H(0,3.39f,2.67f),Vector3.one,gable,180);
        for(int i=0;i<17;i++)
            Box("Foundation block",Pick(rocks),H(-4+i*.49f,.25f,-2.81f),P(.47f,R(.34f,.45f),.23f));
        for(int side=-1;side<=1;side+=2)
        {
            Beam("Gable rake",trim,H(0,5.88f,-3.1f),H(side*4.5f,3.33f,-3.1f),.23f,.29f);
            Beam("Gable brace",wood,H(side*1.95f,3.48f,-2.83f),H(side*2.48f,4.43f,-2.83f),.16f);
            Box("Corner timber",wood,H(side*3.91f,1.92f,-2.75f),P(.29f,3.1f,.28f));
            Box("Side sill",trim,H(side*4.02f,.62f,0),P(.16f,.22f,5.5f));
            for(int i=0;i<9;i++)
            {
                float a=.29f+i*.51f;
                Box("Roof decking",trim,H(side*a,5.9f-a*.57f,0),P(.63f,.23f,6.18f),P(0,0,-side*29.7f));
                for(int j=0;j<16;j++)
                    Box("Overlapping clay tile",Pick(tiles),H(side*a,6.04f-a*.57f+R(-.022f,.022f),-2.95f+j*.386f+(i%2)*.06f),P(.66f,.115f,.385f),P(0,R(-1,1),-side*29.7f));
            }
        }
        for(int i=0;i<16;i++) Box("Ridge cap",tiles[i%3],H(0,6.04f,-2.98f+i*.4f),P(.43f,.21f,.415f),P(0,R(-2,2),0));
        Box("Front header",wood,H(0,3.43f,-2.79f),P(8.17f,.28f,.26f));
        Box("Front sill",wood,H(0,.61f,-2.76f),P(8.17f,.19f,.18f));
        Window(x-1.99f,1.94f,z-2.75f,1.85f,1.29f);
        Window(x,4.41f,z-2.83f,.86f,.92f);
        var sideGroup=new GameObject("Side window frames").transform;
        sideGroup.SetParent(group);
        var frontGroup=group;
        group=sideGroup;
        Window(0,1.95f,0,1.37f,1.24f);
        Window(2.28f,1.95f,0,1.13f,1.24f);
        sideGroup.SetPositionAndRotation(H(4.05f,0,-1.3f),Quaternion.Euler(0,-90,0));
        group=frontGroup;
        Box("Door frame",trim,H(1.48f,1.81f,-2.82f),P(1.67f,2.52f,.28f));
        for(int i=0;i<6;i++) Box("Door plank",i%3==0?trim:wood,H(.84f+i*.25f,1.8f,-2.99f),P(.242f,2.28f,.12f));
        Window(x+1.46f,2.43f,z-3.04f,.86f,.64f);
        Form("Door knob",glass,H(2.04f,1.47f,-3.11f),P(.08f,.16f,.08f));
        for(int i=0;i<3;i++) Box("Doorstep",Pick(rocks),H(1.48f,.11f+i*.13f,-3.82f+i*.29f),P(2.23f,.22f+i*.26f,.54f));
        for(int i=0;i<10;i++)
        {
            var fabric=i%2==0?tiles[0]:white;
            Box("Striped awning",fabric,H(-3.47f+i*.316f,2.91f,-3.37f),P(.32f,.09f,1.46f),P(-19,0,0));
            Form("Scalloped valance",fabric,H(-3.47f+i*.316f,2.61f,-4.06f),P(.16f,.23f,.052f));
        }
        for(int i=0;i<7;i++)
        for(int j=0;j<4;j++)
        {
            Box("Chimney masonry",Pick(rocks),H(2.06f+(j%2)*.037f,4.5f+i*.29f,1.25f),P(.86f,.284f,.77f));
            break;
        }
        Box("Chimney cap",tiles[1],H(2.06f,6.51f,1.25f),P(1.03f,.22f,.91f));
        Box("Chimney opening",dark,H(2.06f,6.63f,1.25f),P(.56f,.055f,.43f));
        for(int i=0;i<8;i++) Form("Chimney smoke",white,H(2.05f+i*.23f,6.8f+i*.27f,1.25f+i*.08f),P(.18f+i*.065f,.43f+i*.082f,.23f+i*.067f),null,i*62);
        Lantern(H(.32f,2.47f,-3.02f));
        Lantern(H(2.76f,2.47f,-3.02f));
        Box("Potting bench",wood,H(-2.1f,.95f,-3.18f),P(2.98f,.14f,.84f));
        for(int i=0;i<2;i++) Box("Bench leg",trim,H(-3.36f+i*2.5f,.48f,-3.33f),P(.16f,.96f,.16f));
        for(int i=0;i<8;i++) Pot(H(-3.42f+i*.36f,1.16f,-3.35f),.73f);
        for(int i=0;i<15;i++)
        {
            var pos=H(-3.09f+(i%7)*.32f,.16f+(i/7)*.24f,-3.48f);
            var log=Form("Stacked firewood",wood,pos,P(.14f,.58f,.14f));
            log.transform.rotation=Quaternion.Euler(90,0,0);
            Form("Cut log end",sand,pos+P(0,0,-.26f),P(.091f,.14f,.045f));
        }
        for(int i=0;i<32;i++)
        {
            var vine=Form("Climbing ivy",i%4==0?gold:leaf,H(3.64f+R(-.28f,.23f),.6f+i*.091f,-2.94f+R(-.11f,.02f)),P(R(.08f,.18f),R(.12f,.23f),.07f));
            vine.transform.Rotate(0,0,R(-50,50));
        }
        Crate(H(3.39f,.28f,-3.44f));
        Crate(H(4.64f,.28f,-1.70f));
    }

    static Mesh GableMesh()
    {
        const string path = "Assets/Models/Scenery/HarvestFarm/Plaster gable.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool create = mesh == null;
        if (create) mesh = new Mesh { name = "Plaster gable" };
        mesh.vertices = new[]
        {
            P(-4,-.08f,-.12f), P(0,2.47f,-.12f), P(4,-.08f,-.12f),
            P(-4,-.08f,.12f), P(0,2.47f,.12f), P(4,-.08f,.12f)
        };
        mesh.triangles = new[]
        {
            0,1,2, 3,5,4,
            0,3,4, 0,4,1,
            1,4,5, 1,5,2,
            0,2,5, 0,5,3
        };
        mesh.RecalculateNormals();
        if (create) AssetDatabase.CreateAsset(mesh,path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static void Window(float x,float y,float z,float w,float h)
    {
        Box("Recessed window frame",trim,P(x,y,z),P(w+.24f,h+.23f,.16f));
        Box("Golden glazing",glass,P(x,y,z-.096f),P(w,h,.05f));
        Box("Window mullion",wood,P(x,y,z-.139f),P(.094f,h,.069f));
        Box("Window transom",wood,P(x,y,z-.139f),P(w,.086f,.069f));
        Box("Window sill",wood,P(x,y-h*.54f,z-.12f),P(w+.3f,.115f,.26f));
    }
    static void Lantern(Vector3 p)
    {
        Box("Lantern glass",glass,p,P(.24f,.32f,.22f));
        Form("Lantern hood",dark,p+P(0,.22f,0),P(.21f,.17f,.19f),cone);
        Box("Lantern base",dark,p+P(0,-.2f,0),P(.34f,.071f,.31f));
        for(int x=-1;x<=1;x+=2)
        for(int z=-1;z<=1;z+=2)
            Beam("Lantern frame",dark,p+P(x*.137f,-.18f,z*.122f),p+P(x*.12f,.18f,z*.1f),.026f);
    }
    static void Pot(Vector3 p,float s)
    {
        Form("Clay pot",tiles[1],p,P(.19f,.32f,.19f)*s);
        Form("Soil at pot rim",soil,p+Vector3.up*.12f*s,P(.15f,.045f,.15f)*s);
        for(int i=0;i<4;i++)
            Form("Potted foliage",i%2==0?gold:leaf,p+P(R(-.11f,.11f),R(.14f,.27f),R(-.11f,.11f))*s,P(.1f,.17f,.1f)*s);
    }
    static void Crate(Vector3 p)
    {
        Box("Produce crate",trim,p,P(.81f,.48f,.61f));
        for(int i=0;i<3;i++)
        {
            Box("Crate slat",wood,p+P(0,-.17f+i*.17f,-.318f),P(.86f,.142f,.053f));
            Box("Crate side slat",wood,p+P(.418f,-.17f+i*.17f,0),P(.05f,.142f,.61f));
        }
        for(int i=0;i<8;i++)
            Form("Fresh produce",i%3==0?red:pumpkin,p+P(R(-.32f,.32f),R(.22f,.31f),R(-.22f,.22f)),P(.11f,.16f,.11f));
    }
    static void Garden()
    {
        Layer("Stone paths and fences");
        var points=new[]{P(1.1f,0,-17),P(.55f,0,-8),P(2.6f,0,-2.8f),P(5.9f,0,.1f)};
        Path(points);
        Path(new[]{P(4,0,-1.5f),P(-3.4f,0,-.22f),P(-8,0,4.3f),P(-12,0,8.3f)});
        Fence(-11,-9,-1.25f,-9,6);
        Fence(-11,-9,-11,1.5f,6);
        Fence(-11,1.5f,-2.1f,1.5f,5);
        Fence(3.25f,-10,11,-10,5);
        Fence(11,-10,11,-4.5f,3);
        Fence(-8,7.2f,1,7.2f,5);
        Layer("Raised vegetable beds");
        Bed(-5.75f,-6.8f,0);
        Bed(-6.3f,-3.45f,1);
        Bed(-5.9f,-.05f,2);
        Bed(7.25f,-7.8f,3);
        Crate(P(-2.7f,.28f,-7));
        Crate(P(8.1f,.28f,-10.4f));
        Layer("Courtyard well and lantern");
        float wx=10.4f,wz=-3.3f;
        for(int ring=0;ring<3;ring++)
        for(int i=0;i<12;i++)
        {
            float a=(i+ring*.5f)*Mathf.PI/6;
            Box("Well masonry",Pick(rocks),P(wx+Mathf.Cos(a)*.76f,.145f+ring*.25f,wz+Mathf.Sin(a)*.76f),P(.43f,.24f,.31f),P(0,-a*Mathf.Rad2Deg-90,0));
        }
        Form("Well water",water,P(wx,.33f,wz),P(.64f,.03f,.64f));
        for(int side=-1;side<=1;side+=2)
        {
            Box("Well upright",wood,P(wx+side*.71f,1.35f,wz),P(.15f,2.69f,.17f));
            for(int i=0;i<8;i++)
                Box("Well roof tile",Pick(tiles),P(wx-.96f+i*.275f,2.63f,wz+side*.46f),P(.282f,.12f,1.09f),P(side*27,0,0));
        }
        Beam("Well ridge",trim,P(wx-1.12f,2.94f,wz),P(wx+1.12f,2.94f,wz),.17f);
        Box("Lantern post",wood,P(-1.1f,1.48f,-4.4f),P(.23f,2.96f,.23f));
        Beam("Lantern crossbar",wood,P(-1.35f,2.8f,-4.4f),P(-.18f,2.8f,-4.4f),.16f);
        Beam("Lantern brace",wood,P(-1.1f,2.1f,-4.4f),P(-.44f,2.8f,-4.4f),.10f);
        Lantern(P(-.29f,2.49f,-4.4f));
        Layer("Wildflowers and meadow tufts");
        for(int i=0;i<820;i++)
        {
            float x=R(-16,15), z=R(-15,8);
            if((x>-.9f&&x<2.7f&&z<-3)||(x>0&&x<9&&z>-.9f&&z<7)||(x<-1.5f&&z>-.75f&&z<1.1f)) continue;
            var p=P(x,.08f,z);
            Form("Grass tuft",Pick(grass),p,P(R(.07f,.16f),R(.13f,.36f),R(.065f,.15f)),cone,R(0,360));
            if(i%7!=0)continue;
            var top=p+P(0,R(.12f,.26f),0);
            Beam("Flower stem",pine,p,top,.023f);
            for(int petal=0;petal<5;petal++)
            {
                float a=petal*Mathf.PI*2/5;
                Form("Daisy petal",i%3==0?pink:white,top+P(Mathf.Cos(a)*.064f,0,Mathf.Sin(a)*.064f),P(.048f,.048f,.049f));
            }
            Form("Daisy center",pumpkin,top+P(0,.026f,0),P(.043f,.042f,.043f));
        }
    }
    static void Path(Vector3[] points)
    {
        for(int k=0;k<points.Length-1;k++)
        {
            var a=points[k]; var b=points[k+1];
            int count=Mathf.CeilToInt(Vector3.Distance(a,b)/.6f);
            for(int i=0;i<count;i++)
            {
                var p=Vector3.Lerp(a,b,(float)i/count);
                Form("Worn earth",sand,p+P(0,-.012f,0),P(1.04f,.055f,.84f));
                Form("Flagstone",Pick(rocks),p+P(R(-.23f,.23f),.048f,R(-.12f,.12f)),P(R(.41f,.74f),R(.084f,.138f),R(.31f,.48f)),null,R(0,360));
                Form("Small flagstone",Pick(rocks),p+P(R(.56f,.83f)*(i%2==0?1:-1),.035f,R(-.2f,.2f)),P(R(.13f,.31f),.074f,R(.17f,.31f)),null,R(0,360));
            }
        }
    }
    static void Fence(float x1,float z1,float x2,float z2,int spans)
    {
        var a=P(x1,0,z1); var b=P(x2,0,z2);
        for(int i=0;i<=spans;i++)
        {
            var p=Vector3.Lerp(a,b,(float)i/spans);
            Box("Fence post",wood,p+P(0,.48f,0),P(.19f,1.02f,.19f),P(R(-3,3),R(-8,8),R(-3,3)));
            if(i==spans) continue;
            var next=Vector3.Lerp(a,b,(i+1f)/spans);
            for(int j=0;j<2;j++)
            {
                var height=P(0,.29f+j*.37f,0);
                Beam("Fence rail",wood,p+height,next+height+P(0,R(-.07f,.07f),0),.14f,.11f);
            }
        }
    }
    static void Bed(float x,float z,int crop)
    {
        Box("Raised soil",soil,P(x,.13f,z),P(4.4f,.28f,2.2f));
        for(int side=-1;side<=1;side+=2)
        {
            Box("Bed edging",wood,P(x,.14f,z+side*1.13f),P(4.58f,.29f,.13f));
            Box("Bed edging",wood,P(x+side*2.24f,.14f,z),P(.14f,.29f,2.29f));
        }
        for(int i=0;i<(crop==3?3:6);i++)
        for(int j=0;j<2;j++)
        {
            float px=x+(crop==3?(i-1)*1.34f:(i-2.5f)*.69f)+R(-.07f,.07f), pz=z+(j-.5f)*1.01f;
            var p=P(px,.31f,pz);
            if(crop==0)
            {
                Form("Cabbage head",gold,p+P(0,.2f,0),P(.29f,.45f,.29f));
                for(int k=0;k<7;k++)
                {
                    float a=k*.9f;
                    var l=Form("Cabbage leaf",k%3==0?gold:leaf,p+P(Mathf.Cos(a)*.22f,.12f,Mathf.Sin(a)*.22f),P(.16f,.31f,.18f));
                    l.transform.rotation=Quaternion.Euler(31,k*54,21);
                }
            }
            else if(crop==1)
            {
                var carrot=Form("Carrot",pumpkin,p+P(0,.10f,0),P(.105f,.32f,.108f),cone);
                carrot.transform.Rotate(0,0,180);
                for(int k=-1;k<=1;k++)
                    Beam("Carrot top",leaf,p+P(0,.22f,0),p+P(k*.14f,R(.40f,.61f),R(-.08f,.08f)),.064f);
            }
            else if(crop==2)
            {
                Beam("Tomato stake",wood,p,p+P(.06f,1.6f,0),.069f);
                if(i<5) Beam("Trellis crosspiece",trim,p+P(0,1.19f,0),p+P(.69f,1.18f,0),.065f);
                for(int k=0;k<6;k++)
                {
                    float dx=R(-.23f,.23f), dz=R(-.22f,.22f), y=.24f+k*.19f;
                    Form("Tomato foliage",k%2==0?pine:leaf,p+P(dx,y,dz),P(.19f,.19f,.15f));
                    if(k%2==0) Form("Ripe tomato",red,p+P(dx,y-.09f,dz-.11f),P(.104f,.19f,.108f));
                }
            }
            else
            {
                for(int k=0;k<8;k++)
                {
                    float a=k*Mathf.PI/4;
                    Form("Pumpkin lobe",k%3==0?tiles[2]:pumpkin,p+P(Mathf.Cos(a)*.18f,.28f,Mathf.Sin(a)*.18f),P(.31f,.56f,.30f),null,k*45);
                }
                Beam("Pumpkin stem",pine,p+P(0,.52f,0),p+P(.11f,.69f,.03f),.091f);
                Form("Squash leaf",leaf,p+P(-.43f,.055f,.19f),P(.36f,.12f,.23f));
            }
        }
    }

    static void Lighting()
    {
        Layer("Sunlight and composition");
        RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.73f,.81f,.95f);
        RenderSettings.ambientEquatorColor=new Color(.62f,.58f,.45f);
        RenderSettings.ambientGroundColor=new Color(.38f,.32f,.26f);
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogColor=new Color(.66f,.79f,.85f);
        RenderSettings.fogStartDistance=32;
        RenderSettings.fogEndDistance=109;
        var sun=new GameObject("Late afternoon sun").AddComponent<Light>();
        sun.transform.SetParent(group);
        sun.transform.rotation=Quaternion.Euler(39,-36,0);
        sun.type=LightType.Directional;
        sun.color=new Color(1,.84f,.65f);
        sun.intensity=1.21f;
        sun.shadows=LightShadows.Soft;
        sun.shadowStrength=.83f;
        RenderSettings.sun=sun;
        var camera=new GameObject("Farm establishing shot").AddComponent<Camera>();
        camera.transform.SetParent(group);
        camera.tag="MainCamera";
        camera.transform.position=P(8.1f,7.4f,-18.7f);
        camera.transform.LookAt(P(-1.25f,2.6f,5.25f));
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.38f,.65f,.87f);
        camera.fieldOfView=48;
        camera.farClipPlane=165;
        camera.gameObject.AddComponent<AudioListener>();
        if(SceneView.lastActiveSceneView!=null)
            SceneView.lastActiveSceneView.AlignViewToObject(camera.transform);
    }
}
