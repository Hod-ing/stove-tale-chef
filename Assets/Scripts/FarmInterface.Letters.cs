using UnityEngine;

public sealed partial class FarmInterface
{
    static readonly string[] writers={"萝卜婶","阿鲤","铜扣"};
    static readonly string[] perks={"采菜额外增产","更快等到鱼咬钩","商店九折"};
    static readonly int[,] needs={{0,8,10,11},{3,1,21,2},{1,22,0,8}};
    static readonly string[,] reasons={
        {"想给邻居炖一锅汤。","给菜园的帮工备午饭。","打算腌一坛脆菜。","今晚烤点甜的给大家。"},
        {"想和徒弟讲讲湖鱼。","天亮就出船，带点水果。","夜钓前想先煎个蛋。","晒鱼干还缺一撮盐。"},
        {"明早出发，路上想吃个果子。","给赶早市的人做热饮。","货车的马儿最爱吃这个。","想给远道来的客人做凉菜。"}
    };
    bool Trusted(int i)=>life!=null && life.friends[i]>=6;
    internal int HarvestExtras(int id)
    {
        int bonus=Trusted(0) && TryAddItem(id)?1:0;
        if(itemsInSeason[Season]==id && TryAddItem(id))bonus++;
        return bonus;
    }
    int ShopCost(int id)=>Trusted(2)?Mathf.Max(1,prices[id]*9/10):prices[id];
    bool Pending(int i)=>life.errandDay[i]==life.day && life.deliveredDay[i]!=life.day;
    int RequestIndex(int i)=>((life.day-1)*(i==1?3:1))%4;
    int ParcelId(int i)=>Pending(i)?life.parcel[i]:needs[i,RequestIndex(i)];
    int Reward(int id)=>prices[id]+14+4*Skill(5)+(life.hour<12?8:0);

    void VillageDaily(RectTransform card)
    {
        Heading(card,$"{Hour}    ·    已帮街坊送货 {life.errands} 次",20,Wood,0,178,700,41);
        void Link(string title,string icon,int x,int y)
        {
            var button=Action(card,title,x,y,320,73,()=>Open(title),Light);
            Icon(button.transform,icon,-116,0,50);
        }
        Link("街坊来信","Order",-172,99);Link("今日菜单","InnSign",172,99);
        Link("牧场手账","Wool",-172,11);Link("鱼类图鉴","Koi",172,11);
        Link("村庄地图","Basket",-172,-77);Link("升级工坊","Gear",172,-77);
        Link("四季农历","HoneyMilk",-172,-165);Link("成长手册","MasterChef",172,-165);
    }

    FarmVillager Recipient(int i)=>villagers[i==0?0:3-i];
    void LettersPage(RectTransform card)
    {
        Heading(card,"当天送达一份   ·   正午前多得 8 金   ·   好感满 6 解锁回礼",18,Wood,0,184,702,41);
        for(int j=0;j<3;j++)
        {
            int i=j,id=ParcelId(i);
            bool done=life.deliveredDay[i]==life.day;
            var row=Surface(card,"来信",Middle,0,102-i*111,727,102,Light,14);
            ItemIcon(row,id,-314,0,63);
            Heading(row,writers[i]+"  ·  "+items[id]+"  ×1    "+Reward(id)+" 金",19,Ink,-79,27,389,34,TextAnchor.MiddleLeft);
            Label(row,reasons[i,RequestIndex(i)],17,Wood,-66,-1,417,32,TextAnchor.MiddleLeft);
            Label(row,$"好感 {life.friends[i]}   ·   "+(Trusted(i)?"已解锁 ":"")+perks[i],16,Green,-66,-28,417,30,TextAnchor.MiddleLeft);
            var dest=Recipient(i).transform;
            bool close=Near(dest,2.55f);
            Action(row,done?"已送达":i==1&&Level<2?"二级开放":Pending(i)?close?"当面交付":"带我去找":"接下送货",247,0,172,49,()=>{
                if(done)return;
                if(!Pending(i))
                {
                    life.errandDay[i]=life.day;life.parcel[i]=id;Persist();Open("街坊来信");return;
                }
                if(close)Deliver(i);
                else {waypoint=dest;waypointName=writers[i];Back();}
            },Pending(i)?Gold:Green).interactable=!done && (i!=1||Level>=2);
        }
        Action(card,"返回",0,-203,188,40,ReturnLayer);
    }

    void Deliver(int i)
    {
        if(!Pending(i) || !Near(Recipient(i).transform,2.65f))return;
        int id=life.parcel[i];
        if(!TryRemoveItem(id,1)){Notice("还缺一份"+items[id]+"，请放进背包");return;}
        if(waypoint==Recipient(i).transform)waypoint=null;
        life.deliveredDay[i]=life.day;life.errands++;life.friends[i]+=2;
        Practice(5);int reward=Reward(id);coins+=reward;life.chefXP+=12;
        Persist();Back();feedback.PlayOneShot(bell,soundVolume);
        Notice(writers[i]+"收到"+items[id]+" · 好感 +2   经验 +12   金币 +"+reward);
    }
}
