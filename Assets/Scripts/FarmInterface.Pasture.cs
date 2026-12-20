using UnityEngine;
using UnityEngine.UI;
using Kind = FarmWildlife.Species;
using Job = PastureVisit.Action;

public sealed partial class FarmInterface
{
    FarmWildlife pasture;
    PastureVisit care;
    Transform nestEgg;
    RectTransform visitPanel, visitFill;
    Text visitLabel;
    bool restoreCan;
    // The flock shares one nest. A negative value means hungry, zero means
    // uncollected produce. Store remaining play time so menus and quitting are safe.
    const float LaySeconds=12, MilkSeconds=16;
    float laying, milking, sheepRest, pigRest;

    void LoadPasture(bool resume)
    {
        pasture=FindObjectOfType<FarmWildlife>();
        if (!pasture) return;
        float Read(string key,float limit,float initial=-1) =>
            resume ? Mathf.Clamp(PlayerPrefs.GetFloat(Save+key,initial),initial,limit) : initial;
        RestorePets();
        laying=Read("Nest",LaySeconds);
        milking=Read("Dairy",MilkSeconds);
        sheepRest=Read("Sheep",25,0);
        pigRest=Read("Pig",25,0);
        if (!nestEgg) nestEgg=PastureVisit.Prop("NestEgg",pasture.Nest);
        // A single welcome ration for new games and pre-pasture saves with room.
        if ((!resume || !PlayerPrefs.HasKey(Save+"Nest")) && UsedSlots()<capacity)
            counts[KitchenOrders.Feed]=4;
        SyncPasture();
    }

    void SavePasture()
    {
        if (!pasture) return;
        PlayerPrefs.SetFloat(Save+"Nest",laying);
        PlayerPrefs.SetFloat(Save+"Dairy",milking);
        PlayerPrefs.SetFloat(Save+"Sheep",sheepRest);
        PlayerPrefs.SetFloat(Save+"Pig",pigRest);
    }

    void SyncPasture()
    {
        nestEgg.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(13,5,-19));
        nestEgg.gameObject.SetActive(laying==0);
        foreach (var a in pasture.Herd)
            a.Calm=a.Kind==Kind.Cow ? milking>=0 : a.Kind==Kind.Hen ? laying>=0 :
                a.Kind==Kind.Sheep ? sheepRest>0 : a.Kind==Kind.Pig && pigRest>0;
    }

    void TickPastureTimers(float dt)
    {
        if(!pasture)return;
        bool Advance(ref float remaining)
        {
            if (remaining<=0) return false;
            remaining=Mathf.Max(0,remaining-dt);
            return remaining==0;
        }
        bool laid=Advance(ref laying), ready=Advance(ref milking);
        bool rested=Advance(ref sheepRest) | Advance(ref pigRest);
        if (laid || ready || rested)
        {
            if (care==null || care.Job!=Job.Collect) SyncPasture();
            if(!crossing)Persist();
            if (care==null && (laid || ready))
                Notice(laid ? "草窝里有新鲜鸡蛋了  去鸡舍左侧收蛋" : "牛奶准备好了  到奶牛身侧按 E");
        }
    }

    void TickPasture()
    {
        float dt=Time.deltaTime;
        if (care==null) return;
        if (FarmControls.Cancel) care.Cancel();
        if (care.Step(dt))
        {
            FinishCare();
            return;
        }
        visitLabel.text=care.Caption;
        visitFill.sizeDelta=new Vector2(276*care.Progress,5);
    }

    void OfferPasture()
    {
        if (Level<2) return;
        var note=PastureHint();
        if (note!=null) Offer(player.transform.position,note,null,4);
    }

    string PastureHint()
    {
        if (!pasture) return null;
        var hero=player.transform;
        var pos=hero.position;
        int feed=counts[KitchenOrders.Feed];
        string Suggest(Job job,PastureAnimal animal,string text)
        {
            var point=animal ? animal.transform : job==Job.Collect?pasture.Nest:pasture.Manger;
            Offer(point.position,text,()=>BeginCare(job,animal),held:job==Job.Feed?23:-1,animal:animal);
            return null;
        }
        var nest=pasture.Nest;
        if (PastureVisit.Flat(pos-nest.position).magnitude<1.92f)
        {
            if (laying<0) return "鸡窝是空的  按 E 喂鸡后再来";
            if (laying>0) return $"鸡群已吃饱  约 {Mathf.CeilToInt(laying)} 秒后收蛋";
            if (pos.x>nest.position.x-.13f && pos.z>nest.position.z-.35f) return "绕到鸡舍左前方收蛋";
            return Suggest(Job.Collect,null,"草窝  收鸡蛋");
        }
        if (feed==0 && PastureVisit.Flat(pos-pasture.Manger.position).magnitude<1.6f)
            return Suggest(Job.Refill,null,"草料槽  免费补充 3 份饲料");

        PastureAnimal nearest=null;
        float best=float.MaxValue;
        foreach (var a in pasture.Herd)
        {
            if (a.Kind==Kind.Boar) continue;
            var to=PastureVisit.Flat(a.transform.position-pos);
            float distance=to.magnitude-a.Size*.55f;
            float dot=Vector3.Dot(hero.forward,to.normalized);
            if (distance>2.03f || (dot<-.35f && distance>1.15f)) continue;
            // A second hen can wander closer during the hold. Keep the
            // original target while it is still in interaction range.
            if(a==heldAnimal){nearest=a;break;}
            float score=distance-dot*.48f;
            if (score<best) { best=score; nearest=a; }
        }
        if (!nearest) return null;
        var kind=nearest.Kind;
        string Status(string state)
        {
            var a=nearest;
            bool brush=CanGroom(a) && !a.Guide;
            Offer(a.transform.position,brush?"抚摸梳毛  "+state:state,brush?(System.Action)(()=>BeginCare(Job.Brush,a)):null,.12f,animal:a);
            return null;
        }
        if(kind==Kind.Hen && laying>=0)return Status(laying==0?"去草窝收蛋":"母鸡已吃饱");
        if(kind==Kind.Cow && milking>=0)
        {
            if(milking>0)return Status("奶牛休息中");
            if(Mathf.Abs(Vector3.Dot(PastureVisit.Flat(pos-nearest.transform.position).normalized,nearest.transform.right))<.59f)
                return Status("请到奶牛身侧挤奶");
            return Suggest(Job.Milk,nearest,"奶牛  蹲下挤奶");
        }
        if(kind==Kind.Sheep && sheepRest>0)return Status("羊群已吃饱");
        if(kind==Kind.Pig && pigRest>0)return Status("小猪已吃饱");
        if(feed==0)return Status("去牛场补充饲料");
        string name=kind==Kind.Hen?"鸡群":kind==Kind.Cow?"奶牛":kind==Kind.Sheep?"羊群":"小猪";
        return Suggest(Job.Feed,nearest,$"喂{name}  牧场饲料 ×{feed}");
    }

    void BeginCare(Job job,PastureAnimal animal)
    {
        if (!CanApproachBoard || !pasture) return;
        if (job==Job.Feed && (!animal || animal.Calm || animal.Kind==Kind.Boar || counts[KitchenOrders.Feed]==0)) return;
        if(job==Job.Feed && PastureVisit.Blocked(player.transform,animal))
        {Notice("请绕到动物这一侧再喂食");return;}
        if (job==Job.Collect && laying!=0) return;
        if (job==Job.Milk && (!animal || animal.Kind!=Kind.Cow || milking!=0)) return;
        if (job==Job.Refill && counts[KitchenOrders.Feed]!=0) return;
        if (job!=Job.Feed && job!=Job.Brush && !CanGather()) return;
        restoreCan=garden && garden.HasCan;
        if (restoreCan) garden.ToggleCan();
        player.MenusOpen=true;
        care=new PastureVisit(job,player,animal,pasture,nestEgg);
        hud.gameObject.SetActive(false);
        if (toast) toast.gameObject.SetActive(false);
        HintAtBoard(null,this);
        visitPanel=Surface(canvas,"牧场互动",new Vector2(.5f,0),0,64,336,72,Pine,21,5,1);
        visitLabel=Heading(visitPanel,care.Caption,19,Cream,-40,6,204,36);
        Label(visitPanel,"Esc 取消",15,Sage,97,6,92,36);
        Plate(visitPanel,"进度槽",Middle,0,-18,276,5,Hairline);
        visitFill=Plate(visitPanel,"进度",Middle,-138,-18,0,5,Gold);
        visitFill.pivot=new Vector2(0,.5f);
    }

    void FinishCare()
    {
        var visit=care;
        care=null;
        visit.Release();
        player.MenusOpen=false;
        player.SetCursor();
        if (restoreCan && garden && !garden.HasCan) garden.ToggleCan();
        Remove(ref visitPanel);
        hud.gameObject.SetActive(true);
        string result=visit.Interruption ?? SettleVisit(visit.Job,visit.Animal);
        SyncPasture();
        Persist();
        Notice(result);
    }

    string SettleVisit(Job job, PastureAnimal a)
    {
        if(job==Job.Brush && a && CanGroom(a))
        {
            int i=(int)a.Kind;
            Practice(2);life.brushed[i]=life.day;life.bond[i]++;life.brushedPet[a.Tag]=life.day;life.petTrust[a.Tag]++;
            return PetName(a)+"舒服地眯起了眼睛  好感 +1";
        }
        if(job==Job.Shear && a && a.Kind==Kind.Sheep && life.sheared!=life.day && TryAddItem(40))
        {
            life.sheared=life.day;BondBonus(1,40);
            return "已收好羊毛  可用来修桥";
        }
        if (job==Job.Collect && laying==0 && TryAddItem(KitchenOrders.Egg))
        {
            BondBonus(2,21);
            laying=-1;
            return "鸡蛋 ×1 已放入背包  R 查看菜谱";
        }
        if (job==Job.Milk && milking==0 && TryAddItem(KitchenOrders.Milk))
        {
            BondBonus(0,22);
            milking=-1;
            return "牛奶 ×1 已放入背包  R 查看菜谱";
        }
        if (job==Job.Refill && counts[KitchenOrders.Feed]==0 && UsedSlots()<capacity)
        {
            counts[KitchenOrders.Feed]=3;
            return "装好牧场饲料 ×3";
        }
        if (job==Job.Feed && a && !a.Calm && a.Kind!=Kind.Boar && TryRemoveItem(KitchenOrders.Feed,1))
        {
            if(life!=null)
            {
                Practice(2);life.bond[(int)a.Kind]++;life.petTrust[a.Tag]++;
                life.fedPet[a.Tag]=life.day;
            }
            switch(a.Kind)
            {
                case Kind.Hen: laying=LaySeconds*(life.hatch>=160?.55f:1)*CareTime(a); return "鸡群吃饱了  稍后到鸡舍左侧收蛋";
                case Kind.Cow: milking=MilkSeconds*CareTime(a); return "奶牛吃饱了  稍后到身侧挤奶";
                case Kind.Sheep: sheepRest=25; return "小羊吃饱了  靠近按 E 剪羊毛";
                default: pigRest=25; return "小猪吃饱了  三级后带它沿南路找松露";
            }
        }
        return "这次没有拿取或消耗物品";
    }
}

