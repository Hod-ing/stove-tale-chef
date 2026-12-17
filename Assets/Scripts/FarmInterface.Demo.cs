using UnityEngine;

public sealed partial class FarmInterface
{
    const int DemoSlot=3;
    int playerSlot;

    void Homecoming(RectTransform card)
    {
        Model(card,"Face0",-206,12,270);
        Heading(card,"外婆的厨房",28,Ink,139,119,380,54);
        Label(card,"窗边还摆着外婆种的花。\n厨房锁着，钥匙在萝卜婶手里。",21,Wood,140,39,390,95);
        Label(card,"看着门口的人，按 "+Controls.Name(FarmKey.Interact)+" 交谈。",18,Green,137,-43,375,40);
        void Begin()
        {
            StartGame(false);
            waypoint=villagers[0].transform;
            waypointName=villagers[0].name;
        }
        Action(card,"去找萝卜婶",138,-118,243,54,()=>{
            if(PlayerPrefs.HasKey(Save+"Game"))
                Confirm("重新开始会覆盖存档 "+(slot+1)+" 的进度。确定吗？",Begin);
            else Begin();
        },Green);
    }

    void DemoPage(RectTransform card)
    {
        Heading(card,"选一段直接试玩，三个正式存档都会保留",20,Ink,0,175,680,44);
        string[] art={"Plate06","Freshwater0","StormLamp","GoldenChef"};
        string[] titles={"庭院开店","湖畔庆典","矿洞寻宝","长桌晚宴"};
        string[] hints={"菜单和菜品都已备好","庆典结束后再报名","沿着灯光挖出宝箱","上齐三道菜，听大家祝酒"};
        for(int i=0;i<4;i++)
        {
            int mode=i;
            var row=Surface(card,titles[i],Middle,i%2==0?-178:178,73-i/2*158,340,145,Light,18,2,1,Hairline);
            Model(row,art[i],-100,0,119);
            Action(row,titles[i],59,23,181,52,()=>StartDemo(mode),mode==3?Gold:Green);
            Label(row,hints[i],16,Wood,55,-31,219,50);
        }
        Label(card,"按 Esc 返回主菜单即可换场。每次进入演示都会重新准备物品。",16,Wood,0,-204,696,36);
    }

    void StartDemo(int mode)
    {
        if(playing || mode<0 || mode>3)return;
        playerSlot=slot;
        // Garden, belt and automatic saves all use Save. Switch before even the
        // first StartGame write, and restore the selected slot only in ShowMenu.
        slot=DemoSlot;
        StartGame(false);
        orders=new KitchenOrders(counts,chopped,4);
        life.chapters=mode==3?5:mode==1?4:0;
        life.accepted=mode!=1;
        life.signature=0;
        for(int i=0;i<3;i++)life.mastery[i]=3;
        life.discoveries=3;
        if(life.chapters>=4)
        {
            life.goodReviews=life.sales=3;
            life.eventWins=life.medals=life.improvements=1;
            life.critic=mode==3;
        }
        capacity=52;
        coins=500;
        life.owned=life.placed=7;
        Furnish();
        for(int r=0;r<9;r++)counts[DishId(r,3)]=3;
        foreach(int id in new[]{0,1,2,3,8,9,10,11,21,22,23,38,39,41})counts[id]=5;
        if(mode==2)
        {
            life.bridge=life.solved=life.legacy=true;
            life.lightOrder=3;
            footbridge.gameObject.SetActive(true);
            player.Relocate(scroll.position+Vector3.forward*1.45f,Quaternion.Euler(0,180,0));
        }
        else if(mode==1)
            player.Relocate(new Vector3(-12.9f,.35f,1.35f),Quaternion.identity);
        else player.Relocate(sign.position+Vector3.left*1.65f,Quaternion.Euler(0,90,0));
        Persist();
        if(mode==2)EnterMine();
        else Open(mode==0?"庭院餐厅":mode==1?"村庄庆典":"任务");
    }
}
