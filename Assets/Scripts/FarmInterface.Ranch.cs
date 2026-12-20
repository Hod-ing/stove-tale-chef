using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Kind=FarmWildlife.Species;

public sealed partial class FarmInterface
{
    bool truffleAnnounced;
    void TrackCompanion()
    {
        if(!pasture || InValley)return;
        foreach(var a in pasture.Herd)
        {
            if(a.Kind==Kind.Sheep && sheepRest>0 && life.sheared!=life.day && Near(a.transform,2.24f))
                Offer(a.transform.position,"剪下柔软的羊毛",()=>BeginCare(PastureVisit.Action.Shear,a),-.4f,animal:a);
            if(a.Kind!=Kind.Pig)continue;
            a.Guide=life.pigWalk;
            if(Level<3 || life.foundTruffle==life.day)continue;
            if(!life.pigWalk && pigRest>0 && Near(a.transform,2.2f))
                Offer(a.transform.position,"让小猪沿南路寻找松露",()=>{
                    life.pigWalk=true;a.Guide=true;truffleAnnounced=false;waypoint=a.transform;waypointName="寻松露的小猪";Persist();Notice("跟随小猪往南走，停下后靠近它取黑松露");
                },-.5f,animal:a);
            if(!life.pigWalk){truffleAnnounced=false;continue;}
            if(!a.AtTruffleSpot)continue;
            if(!truffleAnnounced){
                truffleAnnounced=true;
                waypoint=a.transform;waypointName="黑松露";
                Notice("小猪在南路找到了黑松露！靠近后按 "+Controls.Name(FarmKey.Interact)+" 拾取");
            }
            if(Near(a.transform,2.7f))
                Offer(a.transform.position,"拾取黑松露",()=>{
                    if(!life.pigWalk || life.foundTruffle==life.day)return;
                    CollectFarm(41);
                    if(!life.pigWalk){a.Guide=false;if(waypoint==a.transform)waypoint=null;}
                },-4f);
        }
    }

    InputField Entry(RectTransform card,string value,float x,float y,float width,int limit)
    {
        var bg=Surface(card,"起名",Middle,x,y,width,43,Light,10);
        var label=Label(bg,value,19,Ink,0,0,width-12,38);
        label.supportRichText=false;
        var input=bg.gameObject.AddComponent<InputField>();
        input.textComponent=label; input.targetGraphic=bg.GetComponent<Image>();
        input.targetGraphic.raycastTarget=true;
        input.characterLimit=limit;input.text=value;
        return input;
    }

    void RanchBook(RectTransform card)
    {
        string[] names={"奶牛","绵羊","母鸡","小猪"};
        string[] hints={milking==0?"可挤奶":milking>0?"正在产奶":"喂食后挤奶",
            life.sheared==life.day?"明日再剪":sheepRest>0?"可剪羊毛":"喂食后剪毛",
            laying==0?"可收蛋":laying>0?"正在下蛋":"喂食后收蛋",
            life.foundTruffle==life.day?"明日再寻":life.pigWalk?"跟它往南走":"三级寻松露"};
        int[] product={22,40,21,41};
        Heading(card,"点击修改群名  每只每天梳毛一次，群体好感满五点有额外收获",17,Wood,0,166,690,40);
        for(int j=0;j<4;j++)
        {
            int i=j;
            float y=112-i*59;
            var row=Surface(card,names[i],Middle,0,y,678,55,Paper,14);
            ItemIcon(row,product[i],-302,0,44);
            Heading(row,names[i],18,Ink,-248,0,76,42);
            var field=Entry(row,life.petNames[i],-156,0,109,5);
            field.onEndEdit.AddListener(s=>{
                if(!string.IsNullOrWhiteSpace(s))life.petNames[i]=s.Trim();
                field.text=life.petNames[i];Persist();
            });
            Label(row,hints[i],18,Ink,-24,0,147,38);
            Label(row,"好感 "+Mathf.Min(5,life.bond[i])+"/5",17,Wood,123,0,112,38);
            bool ready=pasture.Herd.Any(a=>(int)a.Kind==i && CanGroom(a));
            Action(row,ready?"梳毛":"已梳理",251,0,139,43,()=>{
                if(!ready)return;
                var nearest=pasture.Herd.Where(a=>(int)a.Kind==i && CanGroom(a) && Near(a.transform,2.55f))
                    .OrderBy(a=>(a.transform.position-player.transform.position).sqrMagnitude).FirstOrDefault();
                Back();
                if(!nearest || nearest.Guide){Notice("请在牧场靠近"+life.petNames[i]+"再梳毛");return;}
                BeginCare(PastureVisit.Action.Brush,nearest);
            },ready?Green:Light);
        }
        Action(card,life.hatch>0?life.hatch>=160?"小鸡已长大":"小鸡成长 "+(int)(life.hatch/1.6f)+"%":"孵化鸡蛋 ×1",-174,-154,310,53,()=>{
            if(life.hatch>0)return;
            if(!TryRemoveItem(21,1)){Back();Notice("需要一枚鸡蛋");return;}
            life.hatch=1;Persist();Open("牧场手账");
        },Green);
        Action(card,"黑暗料理堆肥  ×"+counts[45],166,-154,300,53,()=>{
            if(counts[45]==0 || !garden || !garden.Irrigate(true)){Back();Notice("需要黑暗料理和已浇水的生长期作物");return;}
            TryRemoveItem(45,1);Persist();Back();Notice("作物已成熟");
        });
    }

    void BondBonus(int index,int item)
    {
        if(life!=null && life.bond[index]>=5 && TryAddItem(item))
            feedback.PlayOneShot(bell,soundVolume*.45f);
    }
}

