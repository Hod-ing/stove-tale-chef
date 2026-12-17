using UnityEngine;
using System.Linq;

public sealed partial class FarmInterface
{
    static readonly string[] crafts={"厨艺","园艺","畜牧","垂钓","待客","邻里"};
    static readonly string[] craftsInfo={"出菜  研发加分","采集  缩短生长","喂食梳毛  加快产出","起竿  缩短等待","结账  好评加小费","送礼送货  增加报酬"};
    static readonly int[] skillThresholds={3,9,20};
    static readonly string[] decorKeys={"WovenRunner","CopperClock","DaisyJar"};
    readonly Transform[] homePieces=new Transform[3];
    int careerTab;
    int Skill(int i)
    {
        int v=life==null?0:life.practice[i];
        return v>=20?3:v>=9?2:v>=3?1:0;
    }
    void Practice(int i)=>life.practice[i]++;
    readonly Transform[] pointers=new Transform[2];
    void WindClock()
    {
        if(!pointers[0])return;
        pointers[0].localRotation=Quaternion.AngleAxis(life.hour*30,Vector3.forward);
        pointers[1].localRotation=Quaternion.AngleAxis(life.hour*360,Vector3.forward);
    }
    void Furnish()
    {
        for(int i=0;i<homePieces.Length;i++)
        {
            bool show=(life.placed & (1<<i))!=0;
            if(show && !homePieces[i])
            {
                var prop=homePieces[i]=PastureVisit.Prop(decorKeys[i],transform);
                prop.position=i==0?new Vector3(4.63f,.533f,3.21f):i==1?new Vector3(3.64f,2.33f,1.29f):new Vector3(8.17f,1.448f,4.52f);
                if(i==1)
                {
                    for(int h=0;h<2;h++)
                    {
                        var pivot=pointers[h]=new GameObject(h==0?"时针":"分针").transform;
                        pivot.SetParent(prop,false);
                        var needle=GameObject.CreatePrimitive(PrimitiveType.Cube);
                        needle.GetComponent<Collider>().enabled=false;
                        needle.transform.SetParent(pivot,false);
                        float length=h==0?.146f:.217f;
                        needle.transform.localPosition=new Vector3(0,length*.5f,.083f+h*.012f);
                        needle.transform.localScale=new Vector3(h==0?.029f:.018f,length,.011f);
                        var ink=new MaterialPropertyBlock();ink.SetColor("_Color",Pine);
                        needle.GetComponent<Renderer>().SetPropertyBlock(ink);
                    }
                    WindClock();
                }
            }
            if(homePieces[i])homePieces[i].gameObject.SetActive(show);
        }
    }
    void Career(RectTransform card)
    {
        string[] tabs={"六项技能","成就收藏","厨房装饰"};
        for(int j=0;j<3;j++)
        {
            int i=j;
            Action(card,tabs[i],(i-1)*220,174,209,48,()=>{careerTab=i;Open("成长手册");},i==careerTab?Green:Paper);
        }
        if(careerTab==0)
        {
            int[] icons={6,0,21,3,7,1};
            string[] perks={"+2 分","−8%","−10%","−9%","+3 金","+4 金"};
            for(int j=0;j<6;j++)
            {
                int rank=Skill(j),v=life.practice[j],end=skillThresholds[Mathf.Min(2,rank)];
                var cell=Surface(card,"技能",Middle,j%2==0?-175:175,86-101*(j/2),336,94,Light,14);
                ItemIcon(cell,icons[j],-130,8,51);
                Heading(cell,crafts[j]+"  "+rank+" 级",19,Ink,-43,21,126,37);
                Label(cell,rank==3?"满级":v+" / "+end,16,Green,96,21,90,36);
                Label(cell,craftsInfo[j]+" "+perks[j],16,Wood,29,-7,266,30);
                Surface(cell,"进度",Middle,21,-31,246,7,Paper,3);
                float width=246*Mathf.Clamp01((float)v/end);
                if(width>0)Surface(cell,"熟练",Middle,-102+width/2,-31,width,7,Green,3);
            }
            Label(card,"每次完成对应动作积累一点，效果按等级累加。",17,Wood,0,-191,698,34);
        }
        else if(careerTab==1)
        {
            string[] names={"新菜五道","湖中八珍","寻到秘藏","满座好评","街坊帮手","牧场伙伴","庭院匠人","大厨之路"};
            int[] progress={life.discoveries,life.lengths.Count(x=>x>0),life.hoard,life.goodReviews,life.errands,life.petTrust.Count(v=>v>=4),DecorationCount,Master?1:0};
            int[] required={5,8,1,10,5,7,8,1};
            for(int j=0;j<8;j++)
            {
                int i=j,bit=1<<i;
                bool won=(life.awards&bit)!=0,ready=progress[i]>=required[i];
                var row=Surface(card,"成就",Middle,i%2==0?-176:176,94-79*(i/2),336,69,Light,13);
                Heading(row,names[i],18,Ink,-76,13,148,30);
                Label(row,Mathf.Min(progress[i],required[i])+" / "+required[i],16,Wood,-76,-14,149,28);
                Action(row,won?"已收藏":ready?"领 30 金":"待达成",83,0,132,43,()=>{
                    if(!ready || (life.awards&bit)!=0)return;
                    life.awards|=bit;coins+=30;life.chefXP+=20;
                    Persist();Open("成长手册");feedback.PlayOneShot(bell,soundVolume);
                },ready?Gold:Paper).interactable=ready&&!won;
            }
            Label(card,"每项可领 30 金、20 经验。牧场伙伴需要七只动物各有 4 点亲密。",16,Wood,0,-206,714,35);
        }
        else
        {
            string[] names={"麦穗纹地毯","铜边挂钟","雏菊花罐"};
            string[] locations={"厨房中央","长凳上方","交付窗台"};
            int[] prices={35,65,25};
            for(int j=0;j<3;j++)
            {
                int i=j,bit=1<<i;
                bool bought=(life.owned&bit)!=0,shown=(life.placed&bit)!=0;
                var row=Surface(card,"陈设",Middle,0,83-j*93,686,79,Light,12);
                Model(row,decorKeys[i],-293,0,77);
                Heading(row,names[i],20,Ink,-158,0,170,44);
                Label(row,locations[i],17,Wood,-17,0,162,41);
                Action(row,bought?shown?"收起":"摆放":$"购入  {prices[i]} 金",199,0,196,48,()=>{
                    if((life.owned&bit)==0)
                    {
                        if(coins<prices[i])return;
                        coins-=prices[i];life.owned|=bit;
                    }
                    life.placed^=bit;Furnish();Persist();Open("成长手册");
                },shown?Paper:Green).interactable=bought||coins>=prices[i];
            }
            Label(card,$"现有 {coins} 金  购入时自动摆放，收起后可免费重新摆放。",17,Wood,0,-187,692,41);
        }
    }
}
