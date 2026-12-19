using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    Texture2D atlas;
    RectTransform localMap,goalMark;
    const float MapWidth=480,MapHeight=400;
    static Vector2 MapPoint(Vector3 p)=>new Vector2(p.x*8.5f,(p.z+24)*4.68f);

    // Draw once in the same coordinate space as the pins, the player and the HUD.
    Texture2D Atlas()
    {
        if(!atlas) atlas=Resources.Load<Texture2D>("FarmMap/Village");
        if(atlas)return atlas;
        const int w=960,h=800;
        atlas=new Texture2D(w,h,TextureFormat.RGBA32,true){name="青篱村图",wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[w*h];
        var rng=new System.Random(403);
        Color32 pigment=new Color32(187,195,125,255);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            float value=Mathf.PerlinNoise(.006f*x,.006f*y);
            pixels[y*w+x]=Color.Lerp(new Color32(81,137,100,255),pigment,Mathf.Clamp01(value*.84f+.44f*(y/(float)h)));
        }
        void Dot(float x,float y,float rx,float ry,Color col)
        {
            int u=Mathf.RoundToInt(w*.5f+x*2),v=Mathf.RoundToInt(h*.5f+y*2);
            int a=Mathf.CeilToInt(rx*2),b=Mathf.CeilToInt(ry*2);
            for(int j=Mathf.Max(-b,-v);j<=Mathf.Min(b,h-v-1);j++)
            {
                int reach=(int)(a*Mathf.Sqrt(1-j*j/(float)(b*b)));
                for(int i=Mathf.Max(-reach,-u);i<=Mathf.Min(reach,w-u-1);i++)pixels[(j+v)*w+i+u]=col;
            }
        }
        for(int j=0;j<3;j++)Dot(-161,209,154-j*7,96-j*6,j==0?new Color32(242,214,152,255):j==1?new Color32(115,202,191,255):new Color32(67,151,164,255));
        for(int j=0;j<55;j++)Dot(rng.Next(-229,-60),rng.Next(142,199),rng.Next(2,9),.5f,new Color32(153,221,205,255));
        for(int i=0;i<410;i++)
        {
            float x=rng.Next(-240,240),y=rng.Next(-202,200);
            if((y>30 && Mathf.Abs(x)<178) || (x<0 && y>106) || Mathf.Abs(x+21)<43)continue;
            int r=rng.Next(4,11);
            Dot(x+2,y-4,r+2,r*.64f,new Color32(67,108,68,255));
            Dot(x,y,r,r,new Color32(44,99,75,255));
            Dot(x-1,y+2,r-1,r-1,i%2==0?new Color32(87,140,78,255):new Color32(57,124,89,255));
            Dot(x-3,y+4,r*.47f,r*.39f,new Color32(134,168,86,255));
        }
        void Path(float ax,float ay,float bx,float by,float thick,Color tint)
        {
            int len=Mathf.CeilToInt(Mathf.Abs(bx-ax)+Mathf.Abs(by-ay));
            for(int k=0;k<=len;k++)
                Dot(Mathf.Lerp(ax,bx,k/(float)len),Mathf.Lerp(ay,by,k/(float)len),thick,thick,tint);
        }
        var sand=new Color32(245,215,149,255);
        Path(-116,119,-97,93,4,sand);Path(-97,93,22,94,4,sand);
        Path(-97,93,-144,79,3,sand);Path(22,94,121,80,4,sand);
        Path(41,133,22,94,5,sand);Path(22,94,0,52,5,sand);
        Path(0,52,13,12,5,sand);Path(13,12,-33,-43,4,sand);
        Path(-33,-43,-18,-80,4,sand);Path(-18,-80,-50,-117,4,sand);
        Path(-18,-80,-6,-175,3,sand);
        for(int i=0;i<5;i++)Path(-40,-39-i*3,-23,-39-i*3,1.22f,new Color32(147,83,44,255));
        for(int i=0;i<4;i++)Path(86+i*11,108,86+i*11,129,3,new Color32(148,95,57,255));
        for(int i=0;i<4;i++)for(int j=0;j<4;j++)Dot(86+i*11,109+j*6,2,2,new Color32(205,214,90,255));
        for(int i=0;i<2;i++)
        {
            int x=i==0?38:121,y=i==0?129:80;
            Path(x-10,y,x+10,y,9,Cream);
            Path(x-11,y+7,x+11,y+7,6,Amber);
            Path(x,y-7,x,y,3,Wood);
        }
        atlas.SetPixels32(pixels);atlas.Apply(true,Application.isPlaying);
        return atlas;
    }
    RectTransform Landscape(Transform panel)
    {
        var image=Rect(panel,"青篱村图",Middle,0,0,MapWidth,MapHeight);
        var drawing=image.gameObject.AddComponent<RawImage>();
        drawing.texture=Atlas();drawing.raycastTarget=false;
        return image;
    }
    void LocalChart()
    {
        if(!mapMarker)return;
        Transform ring=mapMarker.parent;
        foreach(Transform item in ring)if(item!=mapMarker)item.gameObject.SetActive(false);
        localMap=Landscape(ring);localMap.SetAsFirstSibling();
        localMap.localScale=Vector3.one*.79f;
        goalMark=Rect(ring,"目的地",Middle,0,0,12,12);
        Diamond(goalMark,0,0,13,Pine);Diamond(goalMark,0,0,9,Gold);
        mapMarker.SetAsLastSibling();
    }
    void PositionChart(Vector3 position)
    {
        if(!localMap)return;
        Vector2 center=MapPoint(position);
        center.x=Mathf.Clamp(center.x,-170,170);center.y=Mathf.Clamp(center.y,-130,130);
        localMap.anchoredPosition=-center*.79f;
        mapMarker.anchoredPosition=Vector2.ClampMagnitude((MapPoint(position)-center)*.79f,44);
        goalMark.gameObject.SetActive(waypoint);
        if(waypoint)goalMark.anchoredPosition=Vector2.ClampMagnitude((MapPoint(waypoint.position)-center)*.79f,44);
    }
}

