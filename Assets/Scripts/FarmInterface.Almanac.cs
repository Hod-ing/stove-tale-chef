using UnityEngine;
using Kind=FarmWildlife.Species;

public sealed partial class FarmInterface
{
    static readonly int[] itemsInSeason={0,8,11,10};
    static readonly string[] seasonNames={"春","夏","秋","冬"};
    static readonly Color[] seasonLight={new Color(1,.94f,.84f),new Color(1,.98f,.91f),new Color(1,.83f,.63f),new Color(.77f,.89f,1)};
    int Season=>(life.day-1)/3%4;
    ParticleSystem snow,leaves;
    void InstallSeasonDust()
    {
        ParticleSystem Drift(string title,Color color,float size,float rate,float speed)
        {
            var ps=Particles(title,color,size,9,rate,new Vector3(16,2,16),0);
            var motion=ps.velocityOverLifetime;motion.enabled=true;motion.x=.27f;motion.y=-speed;
            var noise=ps.noise;noise.enabled=true;noise.strength=.42f;noise.frequency=.52f;
            var spin=ps.rotationOverLifetime;spin.enabled=true;spin.z=1.72f;
            return ps;
        }
        snow=Drift("初雪",new Color(.92f,.97f,1,.91f),.055f,162,.93f);
        leaves=Drift("落叶",new Color(.99f,.52f,.12f,.85f),.123f,9,.86f);
    }
    internal int GrowthTime(int crop,int seconds)
    {
        int season=Season;
        return Mathf.Max(1,Mathf.RoundToInt(seconds*(1-.08f*Skill(1))*((crop<2?crop:5-crop)==season?.6f:1)));
    }

    bool CanGroom(PastureAnimal a)=>a && a.Kind!=Kind.Boar && life.brushedPet[a.Tag]!=life.day;
    float CareTime(PastureAnimal a)=>(life.petTrust[a.Tag]>=4?.75f:1)*(1-.1f*Skill(2));
    string PetName(PastureAnimal a)
    {
        if(!string.IsNullOrWhiteSpace(life.petTags[a.Tag]))return life.petTags[a.Tag];
        int first=a.Kind==Kind.Sheep?1:a.Kind==Kind.Hen?3:a.Tag;
        return life.petNames[(int)a.Kind]+(a.Tag==first?"":" "+(a.Tag-first+1));
    }
    void RestorePets()
    {
        if(life.individualCare)return;
        foreach(var a in pasture.Herd)
        {
            if(a.Kind==Kind.Boar)continue;
            life.brushedPet[a.Tag]=life.brushed[(int)a.Kind];
            life.petTrust[a.Tag]=life.bond[(int)a.Kind];
        }
        life.individualCare=true;
    }

    void Calendar(RectTransform card)
    {
        Heading(card,Hour+"   ·   每季三天，播种不受季节限制",19,Ink,0,181,720,38);
        for(int i=0;i<4;i++)
        {
            var row=Surface(card,"时令",Middle,(i-1.5f)*175,91,161,120,i==Season?Gold:Light,15);
            ItemIcon(row,itemsInSeason[i],0,21,68);
            Heading(row,seasonNames[i]+"  "+items[itemsInSeason[i]],18,Ink,0,-34,148,36);
        }
        Label(card,"当季浇水，成熟用时缩短四成。应季收获有空位可多得一份。冬雪不浇地。",16,Wood,0,4,732,34);
        int k=0;
        foreach(var a in pasture.Herd)
        {
            if(a.Kind==Kind.Boar)continue;
            int id=a.Tag;
            float x=(k%4-1.5f)*174,y=-47-k/4*76;k++;
            var field=Entry(card,PetName(a),x,y,151,5);
            field.onEndEdit.AddListener(s=>{life.petTags[id]=s.Trim();field.text=PetName(a);Persist();});
            Label(card,"亲密 "+life.petTrust[id]+(CanGroom(a)?"  可梳毛":"  已梳理"),15,Wood,x,y-33,170,27);
        }
        Label(card,"点击单独取名",16,Wood,258,-124,166,34);
        Action(card,life.sprinkler?"自动灌溉已开启":"安装自动灌溉   95 金",0,-202,304,45,()=>{
            if(coins<95 || life.sprinkler)return;
            coins-=95;life.sprinkler=true;Persist();Open("四季农历");
        },Green).interactable=!life.sprinkler && coins>=95;
    }
}
