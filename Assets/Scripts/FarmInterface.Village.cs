using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    int stockPage;
    bool withdraw;
    bool Improved(int index)=>life!=null && (life.improvements&(1<<index))!=0;
    int SellPrice(int i)=>KitchenOrders.IsDish(i)?19:Mathf.Max(prices[i]/2,2);

    void Transfer(int item,bool take,bool sell,int part=Empty)
    {
        if(!Near(cupboard) || item<0 || item>=counts.Length || item==5 || item==6 || item==7)return;
        if(take)
        {
            if(life.stockroom[item]==0 || !TryAddItem(item)){Notice("背包没有空位");return;}
            life.stockroom[item]--;
        }
        else
        {
            if(!sell && life.stockroom.Sum()>=(Improved(4)?90:30)){Notice("储藏室已满");return;}
            if(UnwashedCount(item)<1 || !(part==Empty?TryRemoveItem(item,1):ConsumePart(part,1)))return;
            if(sell)coins+=SellPrice(item);else life.stockroom[item]++;
        }
        swapSource=Empty;previousClick=-1;
        Persist();
        Open(part==Empty?"储藏室":"背包");
    }

    void StoreRoom(RectTransform card)
    {
        var available=Enumerable.Range(0,counts.Length).Where(i=>i!=5 && i!=6 && i!=7 &&
            (withdraw?life.stockroom[i]:UnwashedCount(i))>0).ToArray();
        int pages=Mathf.Max(1,(available.Length+3)/4);
        stockPage=Mathf.Min(stockPage,pages-1);
        Action(card,"存入或出售",-245,163,165,43,()=>{withdraw=false;stockPage=0;Open("储藏室");},withdraw?Paper:Green);
        Action(card,"取出",-60,163,161,43,()=>{withdraw=true;stockPage=0;Open("储藏室");},withdraw?Green:Paper);
        Label(card,$"已存 {life.stockroom.Sum()}/{(Improved(4)?90:30)}   ·   {coins} 金",19,Wood,179,163,312,45);
        if(available.Length==0)Label(card,withdraw?"储藏室是空的":"没有可存放的物品",22,Wood,0,8,620,49);
        for(int j=0;j<4 && j+4*stockPage<available.Length;j++)
        {
            int id=available[j+4*stockPage];
            var row=Surface(card,"仓格",Middle,0,100-60*j,680,56,Light,12);
            var quick=row.GetComponent<Image>();quick.raycastTarget=true;
            var tap=row.gameObject.AddComponent<Button>();tap.targetGraphic=quick;
            tap.onClick.AddListener(()=>{if(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))Transfer(id,withdraw,false);});
            ItemIcon(row,id,-296,0,49);
            Label(row,items[id]+"  ×"+(withdraw?life.stockroom[id]:UnwashedCount(id)),18,Ink,-110,0,306,45,TextAnchor.MiddleLeft);
            Action(row,withdraw?"取出一个":"存入一个",118,0,131,42,()=>Transfer(id,withdraw,false),Green);
            if(!withdraw)Action(row,"卖 "+SellPrice(id)+" 金",262,0,132,42,()=>Transfer(id,false,true));
        }
        Action(card,"上一页",-254,-152,143,45,()=>{stockPage--;Open("储藏室");}).interactable=stockPage>0;
        Heading(card,$"{stockPage+1} / {pages}",19,Wood,0,-153,130,40);
        Action(card,"下一页",254,-152,143,45,()=>{stockPage++;Open("储藏室");}).interactable=stockPage+1<pages;
        Label(card,"Shift 点击一行快速存取 · 洗切过的食材留在背包里",16,Wood,0,-205,599,36);
    }

    void Gift(FarmVillager.Role role)
    {
        int i=(int)role;
        int[] tastes={0,3,1};
        int id=ActiveStock;
        bool dish=id>=0 && KitchenOrders.IsDish(id);
        if(life.gifted[i]==life.day)return;
        if((id!=tastes[i] && !dish) || Grade(belt[cursor])>=0)
        {
            Notice("先在快捷栏选中"+items[tastes[i]]+"或一道成品菜");return;
        }
        if(!TryRemoveItem(id,1))return;
        life.gifted[i]=life.day;
        int gain=dish?2:1;
        Practice(5);life.friends[i]+=gain;
        bool present=life.friends[i]/3>(life.friends[i]-gain)/3;
        if(present)coins+=18;
        Back();Persist();
        Notice("心意收到啦 · 好感 +"+gain+(present?"   收到回礼 18 金":""));
    }

    void Upgrades(RectTransform card)
    {
        string[] names={"轻巧钓竿","园艺手套","铸铁灶台","舒适座垫","储藏柜扩建"};
        string[] effects={"等待咬钩缩短 36%","采集体力消耗降到 1","研发操作评分增加 6 分","客人点单后多等 65 秒","储藏上限增至 90"};
        int[] cost={70,50,125,95,75};
        int[] icons={5,12,6,40,7};
        Heading(card,$"铜扣的工坊    ·    持有 {coins} 金币",21,Wood,0,170,651,40);
        for(int j=0;j<5;j++)
        {
            int i=j;
            var row=Surface(card,"升级",Middle,0,105-i*64,686,58,Light,11);
            ItemIcon(row,icons[i],-302,0,49);
            Heading(row,names[i],19,Ink,-199,0,155,38);
            Label(row,effects[i],17,Wood,18,0,296,45);
            Action(row,Improved(i)?"已升级":cost[i]+" 金",244,0,146,43,()=>{
                if(Improved(i) || coins<cost[i])return;
                life.improvements|=1<<i;coins-=cost[i];Persist();Open("升级工坊");
            },Green).interactable=!Improved(i) && coins>=cost[i];
        }
    }

    Transform waypoint;
    string waypointName;
    void WorldMap(RectTransform card)
    {
        var map=Surface(card,"青篱村",Middle,-108,0,472,376,Pine,16);
        var p=player.transform.position;
        Vector2 Map(Vector3 v)=>new Vector2(v.x*8,(v.z+23)*4.25f);
        var route=new[]{new Vector3(4,0,3),new Vector3(1,0,-18),archive.position,bridgeEnd.position,scroll.position,new Vector3(0,0,-60)};
        for(int i=1;i<route.Length;i++)
        {
            var a=Map(route[i-1]);var b=Map(route[i]);
            var line=Plate(map,"南路",Middle,(a.x+b.x)/2,(a.y+b.y)/2,(a-b).magnitude,5,Gold);
            line.localEulerAngles=Vector3.forward*Vector2.SignedAngle(Vector2.right,b-a);
        }
        void Pin(string title,Transform obj,int level,float offset)
        {
            var v=Map(obj.position);
            var btn=Action(map,title,v.x+offset,v.y,98,33,()=>{
                waypoint=obj;waypointName=title;Back();
            },level<=Level?Cream:Paper);
            btn.interactable=level<=Level;
        }
        Pin("栈桥",villagers[2].transform,2,-31);Pin("厨房",restBench,1,26);
        Pin("牧场",pasture.Nest,2,59);Pin("餐厅",sign,2,-44);
        Pin("手记",archive,3,-82);Pin("木桥",bridgeEnd,3,69);Pin("遗迹",scroll,4,-70);
        var mark=Map(p);
        Diamond(map,mark.x,mark.y,14,Gold);
        Heading(card,"青篱村",24,Ink,242,148,196,46);
        Label(card,"上北下南\n金色标出你的位置\n点地名开启指路",17,Wood,242,72,183,97);
        Action(card,"储藏室",242,-21,168,45,()=>Open("储藏室")).interactable=Near(cupboard);
        Action(card,"林中手记",242,-80,168,45,()=>Open("林中手记")).interactable=Level>=3;
        Action(card,"清除指路",242,-141,168,45,()=>{waypoint=null;Back();});
    }
    void FollowRoute()
    {
        if(!waypoint)return;
        var d=PastureVisit.Flat(waypoint.position-player.transform.position);
        if(d.magnitude<2){waypoint=null;return;}
        float angle=Vector3.SignedAngle(player.transform.forward,d,Vector3.up);
        string face=Mathf.Abs(angle)<14?"前方":Mathf.Abs(angle)>155?"身后":angle>0?"右转":"左转";
        sessionText.text=$"{face} · {waypointName}  {d.magnitude:0} 米";
    }
}
