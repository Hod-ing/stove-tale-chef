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
        int code=(tile*17+life.day*7+tile/5*4)%11;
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
            case 0:life.fuel+=2;msg="捡到灯油 · 补充 2 格";break;
            case 1:life.ore++;msg="捡到一块铁矿";break;
            case 2:life.quartz++;msg="凿出一枚水晶";break;
            case 3:coins+=12;msg="古钱币 +12";break;
            default:life.ore+=2;life.quartz++;life.hoard++;coins+=42;life.chefXP+=18;
                msg="秘藏 · 铁矿 +2   水晶 +1   金币 +42";break;
        }
        Persist();Open("旧矿洞");Notice(msg);feedback.PlayOneShot(bell,soundVolume);
    }
    void MineMap(RectTransform card)
    {
        Heading(card,$"灯油  {life.fuel}     体力  {stamina}     铁矿  {life.ore}     水晶  {life.quartz}     秘藏  {life.hoard}",20,Ink,0,183,702,42);
        string[] kind={"灯油","铁矿","水晶","古钱","秘藏"};
        var field=Surface(card,"矿道",Middle,-110,16,488,272,Pine,17);
        for(int j=0;j<20;j++)
        {
            int i=j,x=(i%5-2)*93,y=96-(i/5)*64;
            if(Lit(i))
            {
                if(i%5<4 && Lit(i+1))Surface(field,"隧道",Middle,x+47,y,94,6,Gold,3);
                if(Lit(i+5))Surface(field,"隧道",Middle,x,y-32,6,64,Gold,3);
                Diamond(field,x,y,16,Gold);
                if(i==Shaft)Diamond(field,x,y,8,Pine);
                continue;
            }
            bool seen=Reachable(i);
            if(!seen){Label(field,i==Vault?"秘藏":"·",19,i==Vault?Gold:Sage,x,y,80,50);continue;}
            Action(field,kind[Seam(i)]+" "+DigCost(i),x,y,84,50,()=>Dig(i),i==Vault?Gold:Cream)
                .interactable=life.fuel>=DigCost(i) && stamina>=2;
        }
        Icon(card,"Coins",251,109,63);
        Label(card,"沿亮点向相邻格开凿\n每次消耗 2 体力\n数字是灯油消耗\n灯油格额外补充 2 格\n每天更换矿脉",17,Wood,249,3,207,142);
        Heading(card,stamina<2?"先恢复体力":life.fuel==0?"明日再来":Lit(Vault)?"秘藏已经打开":"找到最下层秘藏",17,Green,250,-94,203,38);
        void Forge(bool lamp)
        {
            int iron=lamp?3:2,crystal=lamp?1:2;
            if(life.ore<iron || life.quartz<crystal || (lamp?life.mineLamp:life.braid))return;
            life.ore-=iron;life.quartz-=crystal;
            if(lamp){life.mineLamp=true;life.fuel+=3;}else life.braid=true;
            Persist();Open("旧矿洞");
        }
        Action(card,life.mineLamp?"矿灯已升级":"长明灯  3 铁 1 晶",-237,-166,218,44,()=>Forge(true),Green).interactable=!life.mineLamp && life.ore>=3 && life.quartz>=1;
        Action(card,life.braid?"鱼线已加固":"编织线  2 铁 2 晶",0,-166,218,44,()=>Forge(false),Green).interactable=!life.braid && life.ore>=2 && life.quartz>=2;
        Action(card,"离开矿洞",237,-166,175,44,Back);
        Label(card,"长明灯每天多 3 格油，编织线让鱼多挣扎半秒才会逃脱。",16,Wood,0,-211,682,30);
    }
}
