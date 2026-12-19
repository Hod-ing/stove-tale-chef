using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Stage=VillageLife.Stage;
using Ticket=VillageLife.Ticket;

public sealed partial class FarmInterface
{
    VillageLife life;
    [SerializeField] Transform[] tables=new Transform[4], meals=new Transform[4];
    readonly BistroGuest[] guests=new BistroGuest[4];
    readonly RectTransform[] bubbles=new RectTransform[4];
    readonly Text[] captions=new Text[4];
    readonly Image[] requests=new Image[4];
    static readonly string[] clients={"青禾","小棠","春苗","阿晴","紫苏","白露"};
    static readonly int[] favourites={1,3,5,2,0,3};
    static readonly KitchenOrders.Recipe[] classics={KitchenOrders.StirFry,KitchenOrders.Soup,
        KitchenOrders.FriedEgg,KitchenOrders.Custard,KitchenOrders.PumpkinSoup,KitchenOrders.Stew};
    [SerializeField] Transform sign,tray;
    int serving=-1,focusTable;
    Text sessionText;
    float arrival;
    Vector3 FloorPoint(float x,float z)
    {
        var pos=new Vector3(x,0,z);
        if(land) pos.y=land.SampleHeight(pos)+land.transform.position.y;
        return pos;
    }
    Transform Outdoor(string model,float x,float z,float size=1,float yaw=0,float width=0,float depth=0,float height=0)
    {
        var obj=PastureVisit.Prop(model,transform);
        obj.SetPositionAndRotation(FloorPoint(x,z),Quaternion.Euler(0,yaw,0));
        obj.localScale=Vector3.one*size;
        if(width>0)
        {
            var box=obj.gameObject.AddComponent<BoxCollider>();
            box.center=Vector3.up*height*.5f;
            box.size=new Vector3(width,height,depth);
        }
        return obj;
    }
    void BuildTerrace()
    {
        sign=Outdoor("BistroSign",2.91f,-11.84f,1,12,.76f,.44f,1.08f);
        for(int j=0;j<4;j++)
        {
            float x=j==3?1.22f:4.62f+3.06f*j,z=j==3?-14.32f:-12.86f;
            tables[j]=Outdoor("BistroTable",x,z,1,180,1.09f,.92f,.81f);
            var chair=Outdoor("BistroChair",x,z+.734f,1,180,.52f,.49f,.91f);
            chair.position=tables[j].position+Vector3.forward*.734f;
            var parasol=Outdoor("Parasol",x+.76f,z+.33f,1,15*j,.12f,.12f,2.5f);
            if(j==3){chair.SetParent(tables[j],true);parasol.SetParent(tables[j],true);tables[j].gameObject.SetActive(false);}
            meals[j]=new GameObject("餐桌料理").transform;
            meals[j].SetParent(tables[j],false);
            meals[j].localPosition=Vector3.up*.82f;
            meals[j].gameObject.SetActive(false);
        }
        tray=new GameObject("端菜").transform;
        tray.SetParent(transform,false);
        tray.gameObject.SetActive(false);
    }

    void LoadLife(bool resume)
    {
        var json=resume?PlayerPrefs.GetString(Save+"Life",""):"";
        life=new VillageLife();
        if(!string.IsNullOrEmpty(json))JsonUtility.FromJsonOverwrite(json,life);
        if(!lifeInitialized){InstallSeasons();lifeInitialized=true;}
        SetWeather(true);
        if(pasture) foreach(var a in pasture.Herd)a.ReturnHome();
        cookPage=0;first=second=serving=-1;
        if(life.tables.Length<4)Array.Resize(ref life.tables,4);
        for(int j=0;j<4;j++)
        {
            if(life.tables[j]==null)life.tables[j]=new Ticket();
            life.tables[j].portions=Mathf.Max(1,life.tables[j].portions);
        }
        tables[3].gameObject.SetActive(life.expanded);
        careerTab=0;Furnish();pricePage=0;
        arrival=2;
        for(int j=0;j<4;j++) SyncGuest(j);
    }
    void SaveLife()=>PlayerPrefs.SetString(Save+"Life",JsonUtility.ToJson(life));
    void HideGuests()
    {
        for(int j=0;j<4;j++)
        {
            if(bubbles[j])bubbles[j].gameObject.SetActive(false);
            if(guests[j]) Destroy(guests[j].gameObject);
            guests[j]=null;
            if(meals[j]) meals[j].gameObject.SetActive(false);
        }
        if(dusk)
        {
            dusk.color=Color.clear;
            foreach(var e in new[]{weatherFx,fireflies,stars,snow,leaves})e.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if(tray)tray.gameObject.SetActive(false);
        if(avatar) avatar.Carrying=false;
    }

    void ServiceHud()
    {
        challengeText=Heading(Surface(hud,"庆典",new Vector2(0,1),181,-275,312,44,Pine,16),"",16,Cream,0,0,304,36);
        challengeText.transform.parent.gameObject.SetActive(false);
        clock=Heading(Surface(hud,"日历",new Vector2(0,1),155,-224,260,44,Pine,16),Hour,16,Cream,0,0,248,36);
        var journal=Surface(hud,"村庄手册",new Vector2(0,1),141,-167,232,53,Pine,17);
        sessionText=Heading(journal,"Tab    村庄手册",17,Cream,0,0,221,46);
        for(int j=0;j<4;j++)
        {
            var box=bubbles[j]=Surface(hud,"点餐",Middle,0,0,189,58,Pine,17,2,1,Gold);
            requests[j]=Plate(box,"餐点",Middle,-65,0,46,46,Color.white).GetComponent<Image>();
            captions[j]=Heading(box,"",15,Cream,23,0,138,54);
            box.gameObject.SetActive(false);
        }
    }

    void VillagePanel(string name,RectTransform card)
    {
        switch(name)
        {
            case "村庄庆典": EventsPage(card); break;
            case "灯火夜市": MarketPage(card); break;
            case "林中手记": Journal(card); break;
            case "储藏室": StoreRoom(card); break;
            case "升级工坊": Upgrades(card); break;
            case "庭院布置": LayoutView(card); break;
            case "村庄地图": WorldMap(card); break;
            case "鱼类图鉴": FishBook(card); break;
            case "牧场手账": RanchBook(card); break;
            case "村庄手册": Handbook(card); break;
            case "村庄生活": VillageDaily(card);break;
            case "成长手册": Career(card);break;
            case "旧矿洞": MineMap(card);break;
            case "四季农历": Calendar(card);break;
            case "街坊来信": LettersPage(card);break;
            case "今日菜单": MenuBoard(card);break;
            case "庭院餐厅": Service(card); break;
            case "点餐": TableMenu(card); break;
            case "营业结算": Report(card); break;
        }
    }
    void Handbook(RectTransform card)
    {
        string[] names={"庭院餐厅","菜谱","任务","背包","商店","设置","鱼类图鉴","牧场手账","睡到明早","村庄地图","庭院布置","升级工坊"};
        string[] icons={"InnSign","Cookbook","Order","Basket","Market","Gear","Koi","Wool","HoneyMilk","Order","InnSign","Skillet"};
        for(int j=0;j<names.Length;j++)
        {
            string dest=names[j];
            var cell=Action(card,dest,(j%3-1)*232,138-j/3*81,216,69,()=>{
                if(dest!="睡到明早")SwitchModule(dest);
                else if(!InsideHome && !NearBench())Confirm("需要回厨房才能睡觉。",Back);
                else if(life.open)Confirm("先在庭院餐厅打烊，再休息吧。",Back);
                else Confirm("睡到明早七点，恢复体力并收获浇过水的作物？",NextDay);
            },Light);
            cell.GetComponentInChildren<Text>().rectTransform.anchoredPosition=Vector2.right*26;
            Icon(cell.transform,icons[j],-69,0,50);
        }
        Action(card,life.challenge<0?"活动报名":"活动进度",-230,-181,211,48,()=>Open("村庄庆典"),Green);
        Action(card,"村庄生活",0,-181,215,48,()=>Open("村庄生活"),Green);
        Action(card,"灯火夜市",230,-181,211,48,()=>Open("灯火夜市"),Gold);
    }

    int DishId(int recipe,int grade)=>recipe<6?classics[recipe].Dish(grade):VillageLife.Result(recipe-6,grade);
    string DishTitle(int recipe)=>recipe<6?classics[recipe].Name:VillageLife.Menu[recipe-6].name;
    int Servings(int dish) => counts[DishId(dish,1)]+counts[DishId(dish,2)]+counts[DishId(dish,3)];

    // Pick the best available plates. A double order can combine two grades.
    // Only debit after proving that every portion is present.
    int BestFood(Ticket t)
    {
        if(t.portions<1)return 0;
        int left=t.portions;
        for(int g=3;g>=1;g--)
        {
            left-=counts[DishId(t.dish,g)];
            if(left<=0)return g;
        }
        return 0;
    }
    bool Near(Transform target,float range=2f)=>target && Vector3.Distance(player.transform.position,target.position)<range;
    void Service(RectTransform card)
    {
        var entry=Entry(card,life.restaurant,-225,172,201,8);
        entry.onEndEdit.AddListener(s=>{if(!string.IsNullOrWhiteSpace(s))life.restaurant=s.Trim();entry.text=life.restaurant;Persist();});
        Heading(card,$"累计服务 {life.sales} 位  口碑 "+(life.reviews==0?"待评价":((float)life.stars/life.reviews).ToString("0.0")+" / 5"),19,Ink,109,172,441,42);
        for(int j=0;j<TableCount;j++)
        {
            int i=j;
            var t=life.tables[j];
            var row=Surface(card,"餐桌",Middle,0,108-j*68,682,63,Light,15);
            Icon(row,t.state==Stage.Free?"InnSign":iconNames[DishId(t.dish,1)],-281,0,58);
            Heading(row,(j+1)+" 号桌   "+(t.state==Stage.Free?"空桌":clients[t.guest]),20,Ink,-124,13,224,32,TextAnchor.MiddleLeft);
            Label(row,TicketNote(t),17,Wood,-45,-15,382,32,TextAnchor.MiddleLeft);
            bool carry=t.state==Stage.Waiting && BestFood(t)>0;
            Action(row,carry?(serving==j?"放回餐盘":"端菜上桌"):"查看餐桌",219,0,178,45,()=>{
                if(carry){serving=serving==i?-1:i;Back();return;}
                focusTable=i;Open("点餐");
            },carry?Green:Paper).interactable=t.state!=Stage.Free;
        }
        bool close=life.tables.All(t=>t.state==Stage.Free);
        string label=orders.Completed<1?"交付第一单后开放":!Near(sign,2.4f)?"到南瓜地南侧木牌前":!life.open?"开始营业":close?"打烊结算":"停止迎客";
        Action(card,label,-138,-166,305,47,()=>{
            if(!life.open)
            {
                life.queue=0;life.queueTime=0;Array.Clear(life.portionsSold,0,26);
                life.open=true;life.takings=life.served=life.lost=life.expenses=life.tips=0;arrival=.4f;
                ending=false;Back();Notice("客人坐下后，到桌边按 E 点单。");
            }
            else if(!close){ending=true;life.queue=0;Back();Notice("不再接新客了。上完菜，收好桌子就能打烊。");}
            else {life.open=false;life.queue=0;life.shifts++;ending=false;Open("营业结算");}
            Persist();
        },Green).interactable=orders.Completed>=1 && Near(sign,2.4f);
        Action(card,"调整菜单和价格",163,-166,246,47,()=>Open("今日菜单"),Gold);
        Label(card,$"等位 {life.queue} 人  本场已服务 {life.served} 人  菜单调整只影响新订单",16,Wood,0,-216,690,36);
    }
    bool ending {get=>life.ending; set=>life.ending=value;}
    void Report(RectTransform card)
    {
        Icon(card,"Coins",0,127,91);
        Heading(card,"第 "+life.shifts+" 次营业  净收入 "+(life.takings-life.expenses)+" 金币",26,Ink,0,40,660,46);
        Label(card,$"接待 {life.served} 位  离开 {life.lost} 位\n菜金 {life.takings-life.tips}  小费 {life.tips}  营业期间采购 {life.expenses}",21,Wood,0,-53,694,111);
        Action(card,"收工",0,-166,217,52,Back,Green);
    }
    string TicketNote(Ticket t)
    {
        switch(t.state)
        {
            case Stage.Free:return "等待开席";
            case Stage.Walking:return "客人正在入座";
            case Stage.Arrived:return Controls.Caption("走近按 E 接单")+"   "+Mathf.CeilToInt(96-t.elapsed)+" 秒";
            case Stage.Waiting:
                int ready=Mathf.Min(Servings(t.dish),t.portions);
                return DishTitle(t.dish)+"  "+ready+"/"+t.portions+" 份   还剩 "+Mathf.CeilToInt(t.patience)+" 秒";
            case Stage.Eating:return "正在享用  "+t.rating+" 星";
            case Stage.Leaving:return t.rating==0?"等太久了，客人离开了":"已付款 "+t.bill+" 金币";
            default:return "清理餐具  "+t.rating+" 星";
        }
    }
    void TableMenu(RectTransform card)
    {
        var t=life.tables[focusTable];
        bool near=Near(tables[focusTable],2.26f);
        Model(card,PlateName(t.dish),0,126,136);
        Heading(card,clients[t.guest]+"  "+DishTitle(t.dish)+" ×"+t.portions,26,Ink,0,37,657,47);
        var request=t.guest==1 && preferred[t.dish]!=1?VillageLine.Recommendation:VillageLine.Orders[t.guest];
        Label(card,TicketNote(t)+"\n"+request.Words,20,Wood,0,-36,687,81);
        if(near && guests[focusTable] && t.state==Stage.Arrived)
            PlayVoice(request,guests[focusTable].GetComponent<FarmVillager>());
        bool accept=t.state==Stage.Arrived;
        Action(card,!near?"请走到桌旁":accept?"接下点单":BestFood(t)==0?$"还缺 {t.portions-Servings(t.dish)} 份":"端给客人",0,-141,237,52,()=>{
            if(accept){t.state=Stage.Waiting; t.patience=Patience(t);Persist();Back();}
            else Serve(focusTable);
        },Green).interactable=near && (accept || (t.state==Stage.Waiting && BestFood(t)>0));
        Label(card,Controls.Caption($"背包有 {Servings(t.dish)} 份{DishTitle(t.dish)}。同一道菜可以搭配不同品质上桌。"),16,Wood,0,-214,663,36);
    }

    int PlateOrder(Ticket t)
    {
        int grade=BestFood(t);
        if(grade==0)return 0;
        int left=t.portions,qualitySum=0;
        for(int g=3;g>=grade;g--)
        {
            int id=DishId(t.dish,g),take=Mathf.Min(counts[id],left);
            counts[id]-=take;
            left-=take;
            qualitySum+=take*g;
        }
        return qualitySum;
    }

    void Serve(int i)
    {
        var t=life.tables[i];
        if(!Near(tables[i],2.26f)||t.state!=Stage.Waiting)return;
        int qualitySum=PlateOrder(t);
        if(qualitySum==0)return;
        int grade=(qualitySum+t.portions/2)/t.portions;
        t.rating=Mathf.Clamp(grade+2+(t.patience>110?1:0)-(t.guest==5?1:0),1,5);
        t.tip=t.rating>=4?3*Skill(4)+(t.guest==3?16:7)+Mathf.Min(8,DecorationCount):0;
        t.bill=((t.quoted>0?t.quoted:Fair(t.dish))+(t.dish==life.signature+6 && life.signature>=0?16:0))*t.portions+8*qualitySum+t.tip;
        life.portionsSold[t.dish]+=t.portions;
        t.state=Stage.Eating;t.elapsed=0;
        serving=-1;
        SyncGuest(i);Persist();Back();
        Notice("菜上齐了，等客人吃完再收桌。");
    }

    void Invite(int i)
    {
        var t=life.tables[i]=new Ticket{guest=(life.reviews+i+life.shifts)%6,state=Stage.Walking};
        if(NeedsCritic && !life.tables.Any(q=>q!=t && q.guest==5 && q.state!=Stage.Free)) t.guest=5;
        // Never seat a second copy of a diner who is still in the courtyard.
        for(int k=0;k<6;k++)
        {
            if(!life.tables.Any(q=>q!=t && q.guest==t.guest && q.state!=Stage.Free && q.state!=Stage.Dirty))break;
            t.guest=(t.guest+1)%6;
        }
        t.portions=t.guest==2?2:1;
        t.dish=ChooseDish(t.guest,i);
        t.quoted=Price(t.dish);
        SyncGuest(i);Persist();
    }
    void SyncGuest(int i)
    {
        var t=life.tables[i];
        if(t.rating>0)SetPlates(meals[i],t.dish,t.portions);
        meals[i].gameObject.SetActive(t.rating>0 && (int)t.state>=(int)Stage.Eating);
        if(t.state==Stage.Free || t.state==Stage.Dirty)
        {
            if(guests[i]) Destroy(guests[i].gameObject);
            guests[i]=null;
            return;
        }
        if(guests[i])return;
        var actor=FarmVillager.Spawn(t.guest%2==0?FarmVillager.Role.Sage:FarmVillager.Role.Honey,tables[i].position,180,player.transform);
        actor.Wardrobe(t.guest);
        actor.transform.SetParent(transform,true);
        guests[i]=actor.gameObject.AddComponent<BistroGuest>();
        PositionGuest(i);
    }
    void PositionGuest(int i)
    {
        var t=life.tables[i];var g=guests[i];if(!g)return;
        var chair=tables[i].position+Vector3.forward*.73f;
        float away=t.state==Stage.Leaving?Mathf.Clamp01((t.elapsed-.48f)/5):t.state==Stage.Walking?1-Mathf.Clamp01(t.elapsed/5):0;
        float f=away*3;
        var side=chair+Vector3.left*.99f;
        var door=side+Vector3.back*3.42f;
        var p=f<.54f?Vector3.Lerp(chair,side,f/.54f):f<2.2f?Vector3.Lerp(side,door,(f-.54f)/1.66f):Vector3.Lerp(door,door+Vector3.left*1.55f,(f-2.2f)/.8f);
        var heading=Quaternion.LookRotation(f<.54f?Vector3.right:f<2.2f?Vector3.forward:Vector3.right);
        if(t.state==Stage.Leaving)heading*=Quaternion.Euler(0,180,0);
        if(away<=.03f)heading=Quaternion.Euler(0,180,0);
        g.transform.SetPositionAndRotation(p,Quaternion.RotateTowards(g.transform.rotation,heading,Time.deltaTime*420));
        g.walking=away>0?1:0;
        g.seated=t.state==Stage.Leaving?1-Mathf.SmoothStep(0,1,t.elapsed/.48f):
            t.state==Stage.Walking?Mathf.SmoothStep(0,1,(t.elapsed-5)/.55f):1;
        g.eating=t.state==Stage.Eating;
    }

    void TickService(float dt)
    {
        for(int i=0;i<TableCount;i++)
        {
            var t=life.tables[i];
            if(t.state==Stage.Free)continue;
            t.elapsed+=dt;
            if(t.state==Stage.Walking && t.elapsed>5.6f){t.state=Stage.Arrived;t.elapsed=0;}
            if(t.state==Stage.Arrived && life.assistant && t.elapsed>4)
            {t.state=Stage.Waiting;t.patience=Patience(t);Persist();}
            if(t.state==Stage.Arrived && t.elapsed>=96){t.state=Stage.Leaving;t.elapsed=0;life.lost++;Persist();Notice("无人接单，客人离开了");}
            if(t.state==Stage.Dirty && life.assistant && t.elapsed>=9){t.state=Stage.Free;SyncGuest(i);Persist();}
            if(t.state==Stage.Waiting && (t.patience-=dt)<=0)
            {
                if(serving==i)serving=-1;
                t.state=Stage.Leaving;t.elapsed=0;life.lost++;life.reviews++;life.stars++;
                Persist();Notice("有位客人没等到菜，已离开");
            }
            if(t.state==Stage.Eating && t.elapsed>5)
            {
                coins+=t.bill;life.takings+=t.bill;life.tips+=t.tip;life.reviews++;life.stars+=t.rating;
                if(t.rating>=4)life.goodReviews++;
                if(NeedsCritic && t.guest==5 && t.rating>=4 && t.dish==6+life.signature)life.critic=true;
                if(t.rating>=4)AdvanceFestival(2);
                Practice(4);life.served++;life.sales++;life.chefXP+=t.rating*3;
                t.state=Stage.Leaving;t.elapsed=0;
                Persist();feedback.PlayOneShot(bell,soundVolume);
                Notice($"{clients[t.guest]}给出 {t.rating} 星  收入 {t.bill} 金币");
            }
            if(t.state==Stage.Leaving && t.elapsed>5.6f)
            {
                t.state=t.rating>0?Stage.Dirty:Stage.Free;
                SyncGuest(i);Persist();
            }
            PositionGuest(i);
        }
        if(ending)return;
        arrival-=dt;
        int vacant=Array.FindIndex(life.tables,0,TableCount,t=>t.state==Stage.Free);
        if(life.queue>0 && vacant>=0)
        {
            life.queue--;life.queueTime=0;Invite(vacant);return;
        }
        if(life.queue>0 && (life.queueTime+=dt)>68)
        {life.queueTime=0;life.queue--;life.lost++;Notice("有位等位客人离开了");}
        if(arrival>0)return;
        arrival=28;
        if(vacant>=0)Invite(vacant);
        else if(life.queue<3)life.queue++;
    }
    void TickVillage()
    {
        TickSeasons();
        Explore();
        TickFestival();
        bool active=CanApproachBoard;
        if(life.open) TickService(Time.deltaTime);
        if(active && Near(sign,2.35f))Offer(sign.position,"庭院餐厅  营业管理",()=>Open("庭院餐厅"));
        sessionText.text=Controls.Name(FarmKey.Book)+(life.open?"  餐厅  "+life.served+" 单  "+life.takings+" 金":"    村庄手册");
        FollowRoute();
        for(int j=0;j<TableCount;j++)
        {
            int i=j;
            var t=life.tables[i];
            var visible=t.state!=Stage.Free && t.state!=Stage.Walking && t.state!=Stage.Leaving;
            var point=tables[i].position;
            Vector3 v=player.eyes.WorldToViewportPoint(point+Vector3.up*2.02f);
            bool show=active && visible && v.z>0 && v.z<12 && v.x>.08f && v.x<.92f && v.y<.9f && v.y>.14f;
            bubbles[i].gameObject.SetActive(show);
            if(show)
            {
                bubbles[i].anchoredPosition=new Vector2((v.x-.5f)*hud.rect.width,(v.y-.5f)*hud.rect.height);
                requests[i].sprite=skin[iconNames[DishId(t.dish,1)]];
                captions[i].text=(i+1)+" 号桌\n"+TicketNote(t);
            }
            if(!active || !visible || !Near(tables[i],2.22f)) continue;
            if(t.state==Stage.Dirty)Offer(point,"清理餐桌",()=>{t.state=Stage.Free;SyncGuest(i);Persist();});
            else if(t.state!=Stage.Eating)
                Offer(point,t.state==Stage.Waiting && BestFood(t)>0?"端菜给客人":"查看 "+(i+1)+" 号桌",()=>{
                    if(t.state==Stage.Waiting && BestFood(t)>0)Serve(i);
                    else {focusTable=i;Open("点餐");}
                });
        }
        bool carrying=serving>=0 && active && !aiming && BestFood(life.tables[serving])>0;
        avatar.Carrying=carrying;
        if(carrying)SetPlates(tray,life.tables[serving].dish,1);
        tray.gameObject.SetActive(carrying);
    }
}
