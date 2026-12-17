using UnityEngine;
using System.Linq;

public sealed partial class FarmInterface
{
    int PendingLevels=>Enumerable.Range(2,9).Count(CanClaim);
    bool CanClaim(int level)=>level>=2 && level<=Level && (life.levelGifts&(1<<level))==0;
    static int Bonus(int level)=>10+5*level;
    void CollectBonus(int level)
    {
        if(!CanClaim(level))return;
        life.levelGifts|=1<<level;coins+=Bonus(level);
        Persist();Open("等级奖励");feedback.PlayOneShot(bell,soundVolume);
        Notice("收到了 "+Bonus(level)+" 金币");
    }
    void StoryTabs(RectTransform card,bool awards)
    {
        int pending=PendingLevels;
        Action(card,"当前委托",-269,180,158,48,()=>Open("任务"),awards?Paper:Green);
        var tab=Action(card,pending>0?"等级奖励  ("+pending+")":"等级奖励",-88,180,191,48,()=>Open("等级奖励"),awards?Green:pending>0?Gold:Paper);
        if(pending==0)Model(tab.transform,"CoinStack",-69,0,43);
        Action(card,life.challenge<0?"活动报名":"活动进度",96,180,162,48,()=>Open("村庄庆典"),life.challenge<0?Paper:Gold);
        Action(card,"升级工坊",268,180,163,48,()=>Open("升级工坊"),Paper);
    }
    void Rewards(RectTransform card)
    {
        StoryTabs(card,true);
        Heading(card,$"厨师 {Level} 级      已完成 {orders.Completed+life.chapters} / 10 份主线委托      {coins} 金币",18,Ink,0,124,720,37);
        for(int i=0;i<9;i++)
        {
            int lv=i+2;
            bool claimed=(life.levelGifts&(1<<lv))!=0,ready=CanClaim(lv);
            var box=Surface(card,"等级 "+lv,Middle,(i%3-1)*234,57-(i/3)*92,223,82,ready?new Color32(255,238,186,255):Light,13,2,1,ready?Gold:Hairline);
            Model(box,"CoinStack",-78,0,58);
            Heading(box,lv+" 级     "+Bonus(lv)+" 金币",17,Ink,27,18,156,30);
            Action(box,claimed?"已领取":ready?"领取金币":"未解锁",27,-17,124,31,()=>CollectBonus(lv),ready?Green:Paper).interactable=ready;
        }
        Label(card,"完成一份主线委托升一级，最高 10 级。最后一场长桌宴决定谁来掌勺。",16,Wood,0,-203,736,33);
    }
    void Meet(RectTransform card,FarmVillager.Role role)
    {
        var npc=Recipient((int)role);
        var area=role==FarmVillager.Role.Aunt?"厨房门口左边":role==FarmVillager.Role.Fisher?"西边的栈桥":"厨房门前的货箱旁";
        var scene=Surface(card,"委托人",Middle,-207,-17,276,272,new Color32(236,218,178,255),24,5,2,Gold);
        Model(scene,"Face"+(int)role,0,5,254);
        var badge=Surface(scene,"姓名",Middle,0,-113,192,44,Pine,15);
        Heading(badge,npc.name,23,Cream,0,0,181,37);
        Heading(card,"去找"+npc.name,30,Ink,145,77,362,47);
        Label(card,area,21,Wood,145,24,364,41);
        Label(card,"到跟前按 "+Controls.Name(FarmKey.Interact)+"，听听要做什么。",18,Ink,145,-25,386,42);
        Action(card,"带我去找"+npc.name,145,-98,260,56,()=>{
            waypoint=npc.transform;waypointName=npc.name;Back();
        },Green);
        Journey(card);
    }
    void Journey(RectTransform card)
    {
        int done=orders.Completed+life.chapters;
        string hint=Level<10?"下次升级到 "+(Level+1)+" 级":"厨师等级已满";
        Label(card,$"厨师 {Level} 级        主线委托 {done} / 10        "+hint,17,Wood,0,-209,723,32);
    }
}
