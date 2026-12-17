using UnityEngine;

public sealed partial class FarmInterface
{
    // Each bit denotes an excavated tile. The lamp can extend any open tunnel.
    const int Shaft=2;
    int Vault=>15+((life.day*3)%5);
    bool Lit(int tile)=>tile>=0 && tile<20 && (life.litTiles&(1<<tile))!=0;
    bool Reachable(int tile)=>tile>=0 && tile<20 && !Lit(tile) &&
        (Lit(tile-5) || Lit(tile+5) || (tile%5>0 && Lit(tile-1)) || (tile%5<4 && Lit(tile+1)));
    int Seam(int tile)
    {
        if(tile==Vault)return 4;
        int code=(tile*17+life.day*7+tile/5*4+tile%5*tile*3)%11;
        return code<2?0:code<6?1:code<9?2:3;
    }
    int DigCost(int tile)=>Seam(tile)==2?2:1;
    void EnterMine()
    {
        if(Level<4 || !life.legacy || !Near(scroll))return;
        if(life.mineDay!=life.day)
        {
            life.mineDay=life.day;life.litTiles=1<<Shaft;life.fuel=life.mineLamp?11:8;Persist();
        }
        Open("旧矿洞");
    }
    void Dig(int tile)
    {
        if(!life.legacy || life.mineDay!=life.day || !Near(scroll) || !Reachable(tile))return;
        int cost=DigCost(tile);
        if(cost>life.fuel || !HasStamina(2))return;
        life.litTiles|=1<<tile;life.fuel-=cost;stamina-=2;life.shafts++;life.chefXP+=3;
        string msg;
        switch(Seam(tile))
        {
            case 0:life.fuel+=2;msg="捡到灯油  补充 2 格";break;
            case 1:life.ore++;msg="捡到一块铁矿";break;
            case 2:life.quartz++;msg="凿出一枚水晶";break;
            case 3:coins+=12;msg="古钱币 +12";break;
            default:life.ore+=2;life.quartz++;life.hoard++;coins+=42;life.chefXP+=18;
                msg="秘藏  铁矿 +2   水晶 +1   金币 +42";break;
        }
        Persist();Open("旧矿洞");Notice(msg);feedback.PlayOneShot(tile==Vault?bell:strike,soundVolume*.65f);
    }
    void MineMap(RectTransform card)
    {
        string[] props={"OilFlask","Hematite","Amethyst","CoinStack","MinerCache"};
        string[] kind={"灯油","铁矿","水晶","古钱","宝箱"};
        int[] amounts={life.fuel,life.ore,life.quartz,coins,life.hoard};
        for(int i=0;i<5;i++)
        {
            int x=(i-2)*139;
            Model(card,props[i],x-44,178,51);
            Heading(card,kind[i]+" "+amounts[i],17,Ink,x+21,178,96,38);
        }
        var field=Surface(card,"矿道",Middle,-109,7,491,278,Pine,18);
        for(int j=0;j<20;j++)
        {
            int i=j,x=(i%5-2)*94,y=97-(i/5)*64;
            if(Lit(i))
            {
                if(i%5<4 && Lit(i+1))Surface(field,"隧道",Middle,x+47,y,94,6,Gold,3);
                if(Lit(i+5))Surface(field,"隧道",Middle,x,y-32,6,64,Gold,3);
                if(i==Shaft)Model(field,"StormLamp",x,y,57);
                else Diamond(field,x,y,16,Gold);
                continue;
            }
            if(!Reachable(i))
            {
                if(i==Vault)Model(field,"MinerCache",x,y,63);
                else Surface(field,"岩层",Middle,x,y,78,51,new Color32(63,82,71,255),12,2,1,Hairline);
                continue;
            }
            var button=Action(field,"",x,y,84,55,()=>Dig(i),i==Vault?Gold:Cream);
            Model(button.transform,props[Seam(i)],-13,0,55);
            Heading(button.transform,DigCost(i).ToString(),18,Ink,23,0,26,32);
            button.interactable=life.fuel>=DigCost(i) && stamina>=2;
        }
        Model(card,"MinerCache",248,99,103);
        Heading(card,stamina<2?"先恢复体力":life.fuel==0?"明天再来":Lit(Vault)?"已找到今天的宝箱":"找出底层的宝箱",20,Ink,249,39,222,38);
        Label(card,"从矿灯旁边开始挖。\n数字表示要花多少灯油。\n每挖一次消耗 2 点体力，\n找到油瓶可以补 2 格油。",16,Wood,249,-41,221,118);
        Heading(card,"剩余体力  "+stamina,17,Green,250,-111,186,32);
        void Forge(bool lamp)
        {
            int iron=lamp?3:2,crystal=lamp?1:2;
            if(life.ore<iron || life.quartz<crystal || (lamp?life.mineLamp:life.braid))return;
            life.ore-=iron;life.quartz-=crystal;
            if(lamp){life.mineLamp=true;life.fuel+=3;}else life.braid=true;
            Persist();Open("旧矿洞");
        }
        Model(card,"StormLamp",-340,-166,56);Model(card,"FishingSpool",-99,-166,56);
        Action(card,life.mineLamp?"矿灯已升级":"长明灯  3 铁 1 晶",-224,-166,184,44,()=>Forge(true),Green).interactable=!life.mineLamp && life.ore>=3 && life.quartz>=1;
        Action(card,life.braid?"鱼线已加固":"编织线  2 铁 2 晶",20,-166,184,44,()=>Forge(false),Green).interactable=!life.braid && life.ore>=2 && life.quartz>=2;
        Action(card,"离开矿洞",237,-166,175,44,Back);
        Label(card,"长明灯每天多装 3 格油。换上编织线，鱼挣扎时你能多反应半秒。",16,Wood,0,-211,682,30);
    }
}
