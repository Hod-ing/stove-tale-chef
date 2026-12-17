using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    static readonly string[] events={"栈桥钓鱼赛","双盘厨艺赛","庭院高峰","神秘食材","湖边外送"};
    static readonly int[] targets={3,2,2,1,1},duration={120,135,240,100,150};
    Transform market,cup,chefBand;
    Text challengeText;
    bool MarketOpen=>life.hour>=18 || life.hour<2;
    int BasketPick=>new[]{0,4,5,8,12,14}[(life.day+life.eventWins)%6];

    void LoadFestival()
    {
        if(!market)
        {
            market=new GameObject("灯火夜市").transform;
            market.SetParent(transform,false);
            market.position=FloorPoint(7.73f,-17.42f);
            var lights=Outdoor("FestivalLights",7.73f,-18.32f,1,0);
            lights.SetParent(market,true);
            foreach(int s in new[]{-1,0,1})
            {
                float x=7.73f+s*1.35f;
                var stall=Outdoor("BistroTable",x,-17.56f);
                stall.SetParent(market,true);
                var lamp=PastureVisit.Prop("Lamplight",stall);
                lamp.localPosition=new Vector3(.32f,.83f,-.2f);lamp.localScale=Vector3.one*.58f;
                var glow=lamp.gameObject.AddComponent<Light>();glow.range=2.8f;glow.color=Gold;glow.intensity=1.48f;
                var goods=PastureVisit.Prop(s==0?"GardenFlowers":s==1?"Supper":"WildHerb",stall);
                goods.localPosition=new Vector3(-.12f,.84f,0);goods.localScale=Vector3.one*(s==1?1:.56f);
            }
            cup=PastureVisit.Prop("GoldenChef",cupboard);
            cup.localPosition=new Vector3(-.18f,.843f,.12f);
            chefBand=PastureVisit.Prop("GoldBand",transform);
        }
        cup.gameObject.SetActive(Master);chefBand.gameObject.SetActive(Master);
        market.gameObject.SetActive(MarketOpen);
    }

    void TickFestival()
    {
        if(market.gameObject.activeSelf!=MarketOpen)market.gameObject.SetActive(MarketOpen);
        if(MarketOpen && CanApproachBoard && Near(market,3))Offer(market.position,"灯火夜市 · 看看摊位",()=>Open("灯火夜市"));
        if(life.challenge==4 && Near(villagers[2].transform,2.15f) && CanApproachBoard)
            Offer(villagers[2].transform.position,"给阿鲤送一份鲜奶蒸蛋",()=>{
                int id=BestCourse(3);
                if(id<0){Notice("还差一份鲜奶蒸蛋");return;}
                counts[id]--;AdvanceFestival(4);Persist();
            },-.92f);
    }
    void EventTimer()
    {
        if(!playing || !challengeText)return;
        challengeText.transform.parent.gameObject.SetActive(life.challenge>=0);
        if(life.challenge<0)return;
        if(!modal || lesson!=null || stoveRound!=null)life.remaining-=Time.unscaledDeltaTime;
        if(life.remaining<=0)
        {
            life.challenge=-1;Persist();Notice("挑战结束 · 可重新报名");
            return;
        }
        int id=life.challenge;
        challengeText.text=$"{events[id]}  {life.progress}/{targets[id]}   {life.remaining:0} 秒";
    }

    void AdvanceFestival(int id)
    {
        if(life.challenge!=id || life.remaining<=0)return;
        life.progress++;
        if(life.progress<targets[id])return;
        life.challenge=-1;life.medals|=1<<id;life.eventWins++;life.chefXP+=50;coins+=40;
        feedback.PlayOneShot(bell,soundVolume);
        Notice(events[id]+"获奖！  +40 金  +50 经验");
    }

    void EventsPage(RectTransform card)
    {
        int mystery=life.challenge==3?life.goal:BasketPick;
        string[] brief={"钓起三尾鱼虾","做两道良好以上的新菜","获得两次四星以上的评价",
            "良好以上 · "+VillageLife.Menu[mystery].name,"给阿鲤送一份鲜奶蒸蛋"};
        Heading(card,life.challenge<0?"任选一场报名    ·    每次获胜 40 金币、50 经验":"正在挑战 "+events[life.challenge]+"    "+Mathf.CeilToInt(life.remaining)+" 秒",18,Wood,0,173,679,38);
        for(int j=0;j<events.Length;j++)
        {
            int i=j;
            var row=Surface(card,"赛事",Middle,0,110-j*61,692,55,Light,14);
            Heading(row,events[i],19,Ink,-266,0,146,43);
            Label(row,brief[i],17,Wood,-67,0,260,40);
            Label(row,duration[i]+" 秒",16,Wood,121,0,90,42);
            bool live=life.challenge==i;
            int required=i==4?4:2;
            Action(row,live?"退出":Level<required?required+" 级开放":(life.medals&(1<<i))!=0?"已获奖 · 再赛":"报名",249,0,159,41,()=>{
                if(live){life.challenge=-1;Persist();Open("村庄庆典");return;}
                life.challenge=i;life.progress=0;life.goal=mystery;life.remaining=duration[i];Persist();Back();Notice(brief[i]);
            },live?Gold:Green).interactable=(live || life.challenge<0) && Level>=required;
        }
        Label(card,"移动和实际操作时计时    ·    可在这里退出，无报名费用",16,Wood,0,-196,675,36);
    }

    void MarketPage(RectTransform card)
    {
        bool at=MarketOpen && Near(market,3.2f);
        int[] goods={38,39,41,43,44,52,53,42};
        int pick=life.day%goods.Length;
        Heading(card,MarketOpen?"夜市营业中   ·   持有 "+coins+" 金币":"每天 18 点至次日 2 点   ·   餐厅南边",20,Ink,0,158,682,48);
        for(int j=0;j<3;j++)
        {
            int id=goods[(pick+3*j)%goods.Length],cost=prices[id]*2/3;
            var row=Surface(card,"夜摊",Middle,(j-1)*216,19,201,197,Light,17);
            ItemIcon(row,id,0,46,86);
            Heading(row,items[id],20,Wood,0,-11,184,34);
            Action(row,"买入 "+cost+" 金",0,-60,160,48,()=>{
                if(!at || coins<cost || !TryAddItem(id)){Notice("金币不足或背包已满");return;}
                coins-=cost;if(life.open)life.expenses+=cost;Persist();Open("灯火夜市");
            },Green).interactable=at;
        }
        if(at)
        {
            int id=BestCourse(2);
            Action(card,life.stockDay==life.day?"今日已交付":"出售一份田园煎蛋  +38 金",0,-151,361,52,()=>{
                if(id<0 || life.stockDay==life.day || !TryRemoveItem(id,1))return;
                life.stockDay=life.day;coins+=38;Persist();Open("灯火夜市");
            },Gold).interactable=id>=0 && life.stockDay!=life.day;
        }
        else Action(card,"标记夜市位置",0,-152,260,49,()=>{waypoint=market;waypointName="夜市";Back();},Green).interactable=Level>=2;
    }
}
