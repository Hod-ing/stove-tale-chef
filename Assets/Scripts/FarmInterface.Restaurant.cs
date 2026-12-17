using System;
using System.Linq;
using UnityEngine;
using Ticket=VillageLife.Ticket;

public sealed partial class FarmInterface
{
    int TableCount=>life.expanded?4:3;
    int pricePage;
    static int Fair(int dish)=>dish<6?33:44;
    int Price(int dish)=>life.menuPrices[dish]>0?life.menuPrices[dish]:Fair(dish);
    bool Learned(int dish)=>dish<6?orders.Unlocked(classics[dish]):life.Knows(dish-6);
    float Patience(Ticket t)=>(t.guest==1?125:t.guest==0?300:210)+(Improved(3)?65:0)
        -Mathf.Max(0,t.quoted-Fair(t.dish))*2;
    int ChooseDish(int guest,int seat)
    {
        // Critics always sample the signature dish, even with a restricted menu.
        if(life.signature>=0 && guest==5)return 6+life.signature;
        int best=0,highest=int.MinValue;
        for(int i=0;i<26;i++)
        {
            if(!Learned(i) || life.menuPrices[i]<0)continue;
            int score=(i*7+seat*3+life.day+life.sales*5)%11;
            if(i==favourites[guest])score+=guest==1?4:17;
            if(guest==1 && preferred[i]==1)score+=22;
            if(i==life.signature+6 && life.signature>=0)score+=guest==4?18:6;
            if(i==life.recommended)score+=15;
            if(Today==Weather.Rain && (i==1 || i==4 || i==8 || i==14))score+=6;
            score+=(Fair(i)-Price(i))*(guest==3?1:2);
            if(score>highest){highest=score;best=i;}
        }
        return best;
    }
    void MenuBoard(RectTransform card)
    {
        var dishes=Enumerable.Range(0,26).Where(Learned).ToArray();
        int pages=Math.Max(1,(dishes.Length+3)/4);
        pricePage=Mathf.Clamp(pricePage,0,pages-1);
        Heading(card,$"备菜 / 已售  基础价另加品质、小费  {coins} 金",18,Ink,0,182,688,34);
        for(int j=0;j<4 && pricePage*4+j<dishes.Length;j++)
        {
            int id=dishes[pricePage*4+j];
            var row=Surface(card,"菜品",Middle,0,127-j*62,733,56,Light,13);
            ItemIcon(row,DishId(id,2),-332,0,49);
            int stock=Enumerable.Range(1,3).Sum(g=>counts[DishId(id,g)]);
            Label(row,DishTitle(id)+"  "+stock+" / "+life.portionsSold[id],17,Ink,-213,0,184,48);
            void Change(int delta){life.menuPrices[id]=Mathf.Clamp(Price(id)+delta,Fair(id)-15,Fair(id)+20);RefreshDiner();}
            Action(row,"−",-90,0,42,38,()=>Change(-5));
            Label(row,Price(id)+" 金",17,Wood,-29,0,71,39);
            Action(row,"+",31,0,42,38,()=>Change(5));
            bool on=life.menuPrices[id]>=0;
            Action(row,on?"供应中":"已下架",130,0,120,39,()=>{
                if(on && dishes.Count(x=>life.menuPrices[x]>=0)==1){Notice("至少保留一道菜");return;}
                life.menuPrices[id]=on?-1:0;
                if(life.recommended==id)life.recommended=-1;
                RefreshDiner();
            },on?Green:Paper);
            bool star=life.recommended==id;
            Action(row,star?"今日推荐":"设为推荐",277,0,136,39,()=>{
                life.menuPrices[id]=Price(id);life.recommended=star?-1:id;RefreshDiner();
            },star?Gold:Paper);
        }
        Action(card,"上一页",-244,-119,148,41,()=>{pricePage--;Open("今日菜单");}).interactable=pricePage>0;
        Heading(card,$"{pricePage+1}  /  {pages}",18,Ink,0,-119,118,42);
        Action(card,"下一页",244,-119,148,41,()=>{pricePage++;Open("今日菜单");}).interactable=pricePage+1<pages;
        void Expand(bool seat)
        {
            int price=seat?145:180;
            if(life.open || coins<price || (seat?life.expanded:life.assistant))return;
            coins-=price;
            if(seat){life.expanded=true;tables[3].gameObject.SetActive(true);}
            else life.assistant=true;
            RefreshDiner();
        }
        Action(card,life.expanded?"已有四桌":"增设一桌 145 金",-229,-186,206,44,()=>Expand(true)).interactable=!life.open&&!life.expanded&&coins>=145;
        Action(card,life.assistant?"已雇店员":"雇人接单清桌 180 金",0,-186,225,44,()=>Expand(false)).interactable=!life.open&&!life.assistant&&coins>=180;
        Action(card,history.Count>0?"完成":"关闭",229,-186,181,44,ReturnLayer,Green);
    }
    void RefreshDiner(){Persist();Open("今日菜单");}
}
