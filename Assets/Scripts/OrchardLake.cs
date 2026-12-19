using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// All vertices are in scene metres. Keep the original Lake anchor for the pier and fishing camera.
public sealed class OrchardLake : MonoBehaviour
{
    readonly List<Object> created=new List<Object>();
    Transform root;
    Material lake,fall;
    const float WaterY=.076f;
    const int Sectors=224;
    // Both meshes and the stones use the same contour. The water extends
    // under the bank instead of fading to transparent over the grass.
    static Vector3 ShorePoint(float a,float scale,float y)
    {
        float r=scale*(1+.011f*Mathf.Sin(7*a)+.009f*Mathf.Cos(11*a)+.0055f*Mathf.Sin(23*a));
        return new Vector3(-15+14.76f*r*Mathf.Cos(a),y,17+12.76f*r*Mathf.Sin(a));
    }

    void BuildShallows()
    {
        var sand=new Material(Resources.Load<Shader>("FarmFinish"));
        sand.SetFloat("_Kind",-2);
        created.Add(sand);
        var terrain=Terrain.activeTerrain;
        float[] radius={.89f,.95f,.977f,1,1.023f,1.045f,1.079f,1.105f};
        float[] level={-.41f,-.137f,.009f,WaterY,.135f,.121f,.038f,-.045f};
        int columns=radius.Length;
        var vertices=new Vector3[Sectors*columns];
        var triangles=new int[Sectors*(columns-1)*6];
        int k=0;
        for(int i=0;i<Sectors;i++)
        {
            float angle=i*(2*Mathf.PI/Sectors);
            for(int j=0;j<columns;j++)
            {
                float width=1+.23f*Mathf.Sin(13*angle)+.17f*Mathf.Cos(24*angle);
                var p=ShorePoint(angle,1+(radius[j]-1)*(j>3?width:1),level[j]);
                if(terrain && j>=4)
                {
                    float ground=terrain.SampleHeight(p)+terrain.transform.position.y;
                    // Bury the last row in the real terrain at every angle.
                    if(j==columns-1)p.y=ground-.063f;
                    else p.y=Mathf.Max(p.y,ground+.033f);
                }
                int a=i*columns+j,b=((i+1)%Sectors)*columns+j;
                vertices[a]=p;
                if(j==0)continue;
                triangles[k++]=a-1;triangles[k++]=b-1;triangles[k++]=a;
                triangles[k++]=a;triangles[k++]=b-1;triangles[k++]=b;
            }
        }
        var apron=new Mesh{name="浅滩",vertices=vertices,triangles=triangles};
        apron.RecalculateNormals();
        Show(apron.name,apron,sand,true);
    }

    public void Build(Dictionary<string,Mesh> forms)
    {
        var shader=Resources.Load<Shader>("LakeCurrent");
        var shore=GameObject.Find("Meadow and lakeshore");
        if(!shore || !shader || !shader.isSupported)return;
        var original=shore.transform.Find("Lake");
        if(!original)return;
        root=new GameObject("青篱湖").transform;
        root.SetParent(shore.transform,true);
        lake=Resources.Load<Material>("OrchardWater");
        if(!lake){lake=new Material(shader);created.Add(lake);}
        fall=new Material(shader);
        fall.SetFloat("_Fall",1);
        created.Add(fall);
        original.GetComponent<Renderer>().enabled=false;
        foreach(var r in FindObjectsOfType<MeshRenderer>())
        {
            if(r.name=="Waterfall" || r.name=="Falls foam"){r.enabled=false;continue;}
            var p=r.transform.position;
            if((r.name=="Rocky hillside" || r.name=="Shore stone" || r.name=="Moss rock") &&
                Mathf.Abs(p.x+16.5f)<6.3f && Mathf.Abs(p.z-28)<3.5f)r.enabled=false;
            float d=new Vector2((p.x+15)/14.4f,(p.z-17)/12.2f).magnitude;
            if(r.name=="Shore stone" && d<1.09f && r.bounds.size.y<1.42f)
            {
                // Bed tall, egg-shaped shoreline stones into the bank.
                float height=r.bounds.size.y;
                float top=WaterY+Mathf.Min(height*.42f,.33f);
                if(r.bounds.max.y>top)r.transform.position+=Vector3.down*(r.bounds.max.y-top);
            }
            if(d>1.035f || p.y>1)continue;
            if(r.name=="Flower stem" || r.name=="Grass tuft" || r.name=="Daisy center" ||
                r.name=="Daisy petal" || r.name=="Small flagstone" || r.name=="Flagstone" ||
                r.name=="Footpath stepping stone" || r.name=="Worn earth")r.enabled=false;
        }
        BuildShallows();
        Sheet("湖面",Sectors,48,lake,(u,v)=>ShorePoint(u>=1?0:u*2*Mathf.PI,v*1.044f,WaterY));
        var rng=new System.Random(1842);
        float Rand(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
        var rocks=new List<CombineInstance>();
        void Rock(float x,float y,float z,float sx,float sy,float sz)
        {
            var mesh=forms["Boulder"+rng.Next(3)];
            var size=mesh.bounds.size;
            var scale=new Vector3(sx/size.x,sy/size.y,sz/size.z);
            rocks.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(new Vector3(x,y,z),
                Quaternion.Euler(Rand(-12,12),Rand(0,360),Rand(-15,15)),scale)*Matrix4x4.Translate(-mesh.bounds.center)});
        }
        for(int j=-4;j<=4;j++)
        {
            float height=7.1f-.28f*j*j;
            Rock(-16.5f+j*1.74f,height*.33f,31.4f,Rand(3.4f,5),height*1.3f,Rand(4,6));
            if(Mathf.Abs(j)<2)continue;
            Rock(-16.5f+j*1.36f,.98f,28.36f,2.97f,Rand(3.7f,6),3.12f);
            Rock(-16.5f+j*1.59f,.24f,26f,2.87f,Rand(1.46f,3.02f),2.64f);
        }
        Rock(-16.5f,2.29f,30.07f,5.26f,5.48f,2.77f);
        Rock(-16.5f,.75f,28.84f,4.81f,3.27f,2.46f);
        for(int i=0;i<36;i++)
        {
            float x=Rand(3.45f,7.37f)*(i%2==0?-1:1);
            Rock(-16.5f+x,Rand(-.14f,.19f),Rand(24.3f,28.1f),Rand(.47f,2),Rand(.5f,1.32f),Rand(.7f,1.6f));
        }
        for(int i=0;i<106;i++)
        {
            float a=Rand(3.24f,6.15f);
            var point=ShorePoint(a,Rand(.987f,1.026f),0);
            float x=point.x,z=point.z;
            if(Mathf.Abs(x+12.95f)<1.3f)continue;
            Rock(x,.074f,z,Rand(.2f,.62f),Rand(.13f,.28f),Rand(.2f,.5f));
            if(i%4==0)
            {
                var b=ShorePoint(a+.024f,1.024f,.092f);
                Rock(b.x,b.y,b.z,Rand(.32f,.64f),Rand(.16f,.29f),Rand(.29f,.56f));
            }
        }
        var bank=new Mesh{name="层岩",indexFormat=IndexFormat.UInt32};
        bank.CombineMeshes(rocks.ToArray());
        var stone=new Material(Resources.Load<Shader>("FarmFinish")){color=new Color(.376f,.336f,.272f)};
        stone.SetFloat("_Kind",-1);
        created.Add(stone);Show("瀑布石壁",bank,stone,true);

        // Pick upward-facing ledges on the combined cliff. Small shrubs share
        // one draw call and the same changing seasons as the orchard.
        var points=bank.vertices;
        var normals=bank.normals;
        var ledges=new List<Vector3>();
        var shrubs=new List<CombineInstance>();
        for(int i=0;i<points.Length && ledges.Count<21;i+=7)
        {
            var p=points[i];
            if(normals[i].y<.55f || p.z>30.3f || p.z<24 || p.y<.64f ||
                Mathf.Abs(p.x+16.5f)<2.42f || ledges.Exists(a=>(a-p).sqrMagnitude<2.35f))continue;
            ledges.Add(p);
            var bush=forms["Grove"+rng.Next(3)];
            float radius=Rand(.48f,1.09f);
            var size=bush.bounds.size;
            var scale=new Vector3(radius*1.85f/size.x,radius/size.y,radius*1.46f/size.z);
            shrubs.Add(new CombineInstance{mesh=bush,transform=Matrix4x4.TRS(p+Vector3.up*radius*.12f,
                Quaternion.Euler(0,Rand(0,360),0),scale)*Matrix4x4.Translate(-bush.bounds.center)});
        }
        if(shrubs.Count>0)
        {
            var bed=new Mesh{name="岩隙灌丛",indexFormat=IndexFormat.UInt32};
            bed.CombineMeshes(shrubs.ToArray());
            var leaves=new Material(stone.shader){color=new Color(.31f,.49f,.17f)};
            leaves.SetFloat("_Kind",3);
            created.Add(leaves);Show(bed.name,bed,leaves,true);
        }
        void Cascade(float offset,float span,float height,float phase)
        {
            Sheet("飞瀑",24,36,fall,(u,v)=>{
                float x=(u-.5f)*span*(1+v*v*.33f)+.054f*Mathf.Sin(12*u+v*5+phase);
                return new Vector3(-16.5f+offset+x,height*(1-v*v)-.19f+.074f*Mathf.Cos(7*u+phase),
                    30.24f-4.55f*Mathf.Pow(v,.54f)+.16f*Mathf.Cos(11*u+phase)+phase*.043f);
            });
        }
        Cascade(-.43f,2.04f,5.95f,0);Cascade(1.11f,.94f,5.69f,2);Cascade(-1.67f,.54f,5.42f,5);
        var mist=new GameObject("瀑底水雾").AddComponent<ParticleSystem>();
        mist.transform.SetParent(root,false);mist.transform.position=new Vector3(-16.5f,.2f,25.57f);
        mist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=mist.main;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.12f,.45f);
        main.startLifetime=1.64f;main.startColor=new Color(.85f,.96f,1,.16f);
        var shape=mist.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(4.4f,.29f,1.17f);
        var vel=mist.velocityOverLifetime;vel.enabled=true;vel.y=.83f;vel.z=-.48f;
        var noise=mist.noise;noise.enabled=true;noise.strength=.57f;
        var rate=mist.emission;rate.rateOverTime=99;
        var fade=mist.colorOverLifetime;fade.enabled=true;
        var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});fade.color=g;
        var cloud=new Material(Shader.Find("Sprites/Default"));created.Add(cloud);
        var mask=new Texture2D(32,32,TextureFormat.RGBA32,false);
        for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            mask.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-new Vector2(x-15.5f,y-15.5f).magnitude/16),2)));
        mask.Apply();cloud.mainTexture=mask;created.Add(mask);
        mist.GetComponent<ParticleSystemRenderer>().sharedMaterial=cloud;mist.Play();
    }
    void Sheet(string title,int nx,int ny,Material mat,System.Func<float,float,Vector3> point)
    {
        var vertices=new Vector3[(nx+1)*(ny+1)];var uv=new Vector2[vertices.Length];var indices=new int[nx*ny*6];
        int k=0;
        for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++)
        {
            int i=y*(nx+1)+x;float u=x/(float)nx,v=y/(float)ny;
            vertices[i]=point(u,v);uv[i]=mat==lake?new Vector2(Mathf.Cos(u*6.283185f),Mathf.Sin(u*6.283185f))*v:new Vector2(u,v);
            if(x==0 || y==0)continue;
            int a=i-nx-2;
            indices[k++]=a;indices[k++]=a+1;indices[k++]=i;
            indices[k++]=a;indices[k++]=i;indices[k++]=i-1;
        }
        var mesh=new Mesh{name=title,vertices=vertices,uv=uv,triangles=indices};
        mesh.RecalculateBounds();Show(title,mesh,mat,false);
    }
    void Show(string title,Mesh mesh,Material mat,bool shadow)
    {
        var obj=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
        obj.transform.SetParent(root,false);obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        var r=obj.GetComponent<MeshRenderer>();r.sharedMaterial=mat;
        r.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off;
        created.Add(mesh);
    }
    void OnDestroy(){foreach(var item in created)if(item)Destroy(item);if(root)Destroy(root.gameObject);}
}
