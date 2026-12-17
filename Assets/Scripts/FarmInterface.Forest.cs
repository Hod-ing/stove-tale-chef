using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    Transform cupboard,archive,crate,footbridge,bridgeEnd,scroll,oldMine;
    readonly Transform[] herbs=new Transform[6],lanterns=new Transform[3];
    readonly Light[] lanternGlow=new Light[3];
    static readonly int[] orderOfLight={1,2,0};
    static readonly string[] runes={"日","月","星"};
    Vector3 BoxPoint(int x,int z)=>FloorPoint(-.6f+x*1.05f,-30.1f+z*1.05f);
    Vector3[] homes;
    Quaternion[] homeYaw;
    BistroGuest[] neighbours;

    void LoadVillage()
    {
        if(!cupboard)
        {
            cupboard=Outdoor("Pantry",2.08f,-.48f,1,180,1.18f,.97f,.83f);
            archive=Outdoor("LoreBook",.9f,-21.4f,1,8,.8f,.8f,1.1f);
            for(int j=0;j<6;j++)
            {
                float z=-22.5f-j*4.54f;
                herbs[j]=Outdoor(j%2==0?"BerryBush":"WildHerb",2+5*Mathf.Sin((z+18)*.084f)+(j%2==0?-2.21f:2.22f),z,1,j*47);
            }
            for(int i=0;i<3;i++)
            {
                var pos=lanterns[i]=Outdoor("Lamplight",-3.5f+i*1.92f,-26.18f,1.68f,0,.32f,.32f,.58f);
                var l=lanternGlow[i]=new GameObject(runes[i]).AddComponent<Light>();
                l.transform.SetParent(pos,false);l.transform.localPosition=Vector3.up*.51f;
                l.range=2.5f;l.color=Gold;l.intensity=1.2f;
            }
            for(int x=0;x<4;x++)for(int z=0;z<3;z++)
            {
                var p=BoxPoint(x,z);
                Outdoor("Pathstone",p.x,p.z,.96f,15*x);
            }
            Outdoor("GardenFlowers",2.55f,-30.1f,.69f);
            crate=Outdoor("AppleCrate",0,0,.93f,0,.79f,.83f,.77f);
            footbridge=Outdoor("Footbridge",-3.73f,-33.43f);
            var deck=footbridge.gameObject.AddComponent<BoxCollider>();
            deck.center=Vector3.up*.039f;deck.size=new Vector3(1.6f,.141f,3.19f);
            foreach(int side in new[]{-1,1})
            {
                var rail=footbridge.gameObject.AddComponent<BoxCollider>();
                rail.center=new Vector3(.86f*side,.48f,0);rail.size=new Vector3(.13f,.85f,3);
            }
            bridgeEnd=Outdoor("BistroSign",-4.96f,-31.98f,.9f);
            oldMine=Outdoor("OldMine",-5.9f,-49,1,0);
            scroll=Outdoor("LoreBook",-5.9f,-49,1,180,.81f,.79f,1);
            homes=villagers.Select(a=>a.transform.position).ToArray();
            homeYaw=villagers.Select(a=>a.transform.rotation).ToArray();
            neighbours=villagers.Select(a=>a.gameObject.AddComponent<BistroGuest>()).ToArray();
        }
        for(int j=0;j<villagers.Length;j++)villagers[j].transform.SetPositionAndRotation(homes[j],homeYaw[j]);
        // Older saves already contain a permanent bit per opened chest.
        life.clues=finds.Count(f=>f.Treasure && Opened(f));
        crate.position=BoxPoint(life.boxX,life.boxZ)+Vector3.up*.114f;
        footbridge.gameObject.SetActive(life.bridge);
        LoadFestival();
        waypoint=null;stockPage=0;withdraw=false;
        for(int i=0;i<life.decor.Length;i++)PlaceDecoration(i);
    }

    string Riddle=>life.legacy?"外婆的笔记已找回。松露和鸡蛋的搭配值得试试。":
        life.lightOrder<3?"依次点亮三盏灯。月亮升起，繁星跟随，太阳最后醒来。":
        !life.solved?"站在木箱相反的一侧按 E，推到东南角的花丛。卡住可在手记中复位。":
        !life.bridge?"到踏石西南侧的木牌修桥，准备 2 份羊毛编绳。":
        life.clues==0?"沿南路找宝箱，里面有遗迹的钥匙。":"往南经过野猪出没的地方，右侧石拱下藏着手稿。";

    void Journal(RectTransform card)
    {
        Icon(card,"BottleNote",0,126,95);
        Heading(card,"林中旧事    ·    "+(life.legacy?"已完成":life.bridge?"遗迹":life.solved?"修桥":life.lightOrder==3?"推箱子":"星灯"),25,Ink,0,42,672,46);
        Label(card,Controls.Caption(Riddle),20,Wood,0,-36,611,100);
        Action(card,"木箱复位",-145,-147,227,50,()=>{
            life.boxX=1;life.boxZ=1;Back();Persist();
        }).interactable=!life.solved;
        Action(card,"回到林间",145,-147,227,50,Back,Green);
        if(life.legacy)Action(card,Near(scroll)?"提灯进矿洞":"指路到旧矿洞",0,-207,230,40,()=>{
            if(Near(scroll))EnterMine();
            else {waypoint=scroll;waypointName="旧矿洞";Back();}
        },Gold);
    }

    void Ignite(int i)
    {
        if(life.lightOrder>=3)return;
        life.lightOrder=i==orderOfLight[life.lightOrder]?life.lightOrder+1:i==1?1:0;
        feedback.PlayOneShot(bell,soundVolume*.5f);
        Persist();
        Notice(life.lightOrder==3?"星灯亮了！向南推木箱到花丛":life.lightOrder==0?"星灯熄灭了 · 月、星、日":$"星灯 {life.lightOrder}/3");
    }

    void PushBox()
    {
        if(life.lightOrder!=3 || life.solved)return;
        var d=crate.position-player.transform.position;
        bool across=Mathf.Abs(d.x)>Mathf.Abs(d.z);
        int x=life.boxX+(across?Math.Sign(d.x):0),z=life.boxZ+(across?0:Math.Sign(d.z));
        if(x<0 || z<0 || x>=4 || z>=3){Open("林中手记");return;}
        life.boxX=x;life.boxZ=z;
        if(x==3 && z==0)
        {
            life.solved=true;
            coins+=30;life.chefXP+=25;
            Notice("机关打开了 · 带两份羊毛前往西南路牌修桥");
        }
        Persist();
    }

    void RestoreBridge()
    {
        if(!life.solved || life.bridge){Open("林中手记");return;}
        if(!TryRemoveItem(40,2)){Notice("需要羊毛 ×2 编绳 · 喂羊后按 E 剪毛");return;}
        life.bridge=true;footbridge.gameObject.SetActive(true);life.chefXP+=35;Persist();
        Notice("木桥已修好，带宝箱里的钥匙去深林石拱");
    }

    void ReadJournal()
    {
        if(!life.legacy && life.bridge && life.clues>0)
        {
            life.legacy=true;
            if(life.mastery[15]==0){life.mastery[15]++;life.discoveries++;}
            coins+=90;life.chefXP+=80;Persist();
            Notice("找回松露煎蛋手稿 · 金币 +90");
        }
        Open("林中手记");
    }

    void Explore()
    {
        if(!CanApproachBoard)return;
        for(int j=0;j<villagers.Length;j++)
        {
            var a=villagers[j].transform;
            var span=j==0?Vector3.left*.72f:j==1?Vector3.right*.61f:Vector3.forward*1.17f;
            // Rain brings the villagers back to their sheltered positions.
            bool away=Today!=Weather.Rain && ((life.hour>=12+j && life.hour<19) ||
                (j==2 && life.hour>=6 && life.hour<9) || (j==0 && life.hour>=9 && life.hour<11));
            var delta=homes[j]+(away?span:Vector3.zero)-a.position;
            bool walk=delta.sqrMagnitude>.0004f && !Near(a,1.55f);
            neighbours[j].walking=Mathf.MoveTowards(neighbours[j].walking,walk?1:0,6*Time.deltaTime);
            if(walk)a.position+=Vector3.ClampMagnitude(delta,.58f*Time.deltaTime);
            var visitor=PastureVisit.Flat(player.transform.position-a.position);
            bool look=visitor.magnitude<2.5f && visitor.magnitude>.15f && Vector3.Dot(visitor.normalized,homeYaw[j]*Vector3.forward)>.2f;
            a.rotation=Quaternion.RotateTowards(a.rotation,look?Quaternion.LookRotation(visitor):walk?Quaternion.LookRotation(delta):homeYaw[j],150*Time.deltaTime);
        }
        if(Near(cupboard))Offer(cupboard.position,"储藏室 · 存取与出售",()=>Open("储藏室"));
        if(Level<3)return;
        for(int j=0;j<6;j++)
        {
            int i=j, id=i%2==0?43:44;
            var h=herbs[i];
            h.gameObject.SetActive(life.picked[i]!=life.day);
            if(h.gameObject.activeSelf && Near(h,1.7f))Offer(h.position,"采集"+items[id],()=>{
                if(!TryPickCrop(id))return;
                life.picked[i]=life.day;Persist();Notice(items[id]+" ×1 已入包");
            });
        }
        if(Near(archive))Offer(archive.position,"翻看林中手记",()=>Open("林中手记"));
        for(int j=0;j<3;j++)
        {
            int i=j;
            var l=lanterns[i];
            bool lit=Array.IndexOf(orderOfLight,i)<life.lightOrder;
            lanternGlow[i].enabled=lit;
            if(Near(l,1.66f))Offer(l.position,runes[i]+(lit?"灯 · 已点亮":"灯 · 点亮"),lit?null:(Action)(()=>Ignite(i)));
        }
        var goal=BoxPoint(life.boxX,life.boxZ)+Vector3.up*.114f;
        crate.position=Vector3.MoveTowards(crate.position,goal,Time.deltaTime*3.8f);
        if(!life.solved && Near(crate,1.74f) && crate.position==goal)
            Offer(goal,life.lightOrder==3?"推动木箱 · 目标是花丛":"查看机关",()=>{if(life.lightOrder==3)PushBox();else Open("林中手记");},-.46f);
        if(Near(bridgeEnd))Offer(bridgeEnd.position,life.bridge?"前往遗迹 · 线索":"修复木桥",RestoreBridge);
        if(Near(scroll))Offer(scroll.position,life.legacy?"提灯进旧矿洞":"打开石拱下的旧书",()=>{
            if(life.legacy)EnterMine();else ReadJournal();
        });
    }
}
