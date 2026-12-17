using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    Transform cupboard,archive,crate,footbridge,bridgeEnd,scroll,oldMine,boxFlowers,footprints;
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
            boxFlowers=Outdoor("GardenFlowers",2.55f,-30.1f,.69f);
            footprints=BoxFootprints.Create(transform);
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
        MarkBoxStep();
        LoadFestival();
        waypoint=null;stockPage=0;withdraw=false;
        for(int i=0;i<life.decor.Length;i++)PlaceDecoration(i);
    }

    bool BoxStage=>life.lightOrder==3 && !life.solved;
    bool PushEast=>life.boxX<3;
    Vector2Int BoxStep=>PushEast?Vector2Int.right:Vector2Int.down;

    void MarkBoxStep()
    {
        footprints.gameObject.SetActive(BoxStage);
        boxFlowers.gameObject.SetActive(!life.solved);
        if(!BoxStage)return;
        var step=BoxStep;
        var p=BoxPoint(life.boxX-step.x,life.boxZ-step.y);
        footprints.SetPositionAndRotation(p+Vector3.up*.146f,Quaternion.Euler(0,PushEast?90:180,0));
    }

    void GuideTo(Transform point,string name)
    {
        waypoint=point;waypointName=name;
        Back();
    }

    void Journal(RectTransform card)
    {
        if(BoxStage){BoxGuide(card);return;}
        bool lamps=life.lightOrder<3;
        bool key=life.bridge && life.clues==0;
        string heading=life.legacy?"找回了外婆的手稿":lamps?"点亮三盏灯":!life.bridge?"修好林间木桥":
            key?"找到遗迹钥匙":"去石拱下取手稿";
        string note=life.legacy?"松露和鸡蛋可以做成煎蛋。\n现在可以提灯进矿洞了。":
            lamps?$"从石台往南，按月亮、星星、太阳的顺序点灯。\n已点亮 {life.lightOrder} / 3 盏。灯亮齐后，去推木箱。":
            !life.bridge?$"带两份羊毛去西南边的路牌旁修桥。\n喂羊后可以剪毛。背包里有 {counts[40]} 份羊毛。":
            key?"钥匙藏在林间的宝箱里。\n沿着小路找一个还没打开的木箱。":
            "穿过木桥，在深林右侧的石拱下翻开旧书。\n升到 4 级后才能进入深林。";
        Model(card,life.legacy?"LoreBook":lamps?"Lamplight":!life.bridge?"Footbridge":key?"TrailChest":"OldMine",-216,18,216);
        Heading(card,heading,25,Ink,133,116,427,48);
        Label(card,note,18,Wood,129,31,420,114);
        Label(card,"点灯      推木箱      修桥      找手稿      矿洞",18,Green,0,-191,696,39);
        Transform dest=lamps?lanterns[orderOfLight[life.lightOrder]]:!life.bridge?bridgeEnd:scroll;
        string target=lamps?runes[orderOfLight[life.lightOrder]]+"灯":!life.bridge?"修桥路牌":life.legacy?"旧矿洞":"石拱";
        if(key)
        {
            var chest=finds.FirstOrDefault(a=>a.Treasure && !Opened(a));
            if(chest!=null){dest=chest.root;target="林间宝箱";}
        }
        bool mine=life.legacy && Near(scroll);
        Action(card,mine?"提灯进矿洞":"指路到"+target,130,-83,239,53,()=>{
            if(mine)EnterMine();else GuideTo(dest,target);
        },Green);
    }

    void BoxGuide(RectTransform card)
    {
        Heading(card,"把木箱推到花丛，才能修桥过河",23,Ink,0,179,720,44);
        var board=Surface(card,"石板路",Middle,-163,7,395,270,Pine,20);
        int dx=3-life.boxX,dz=life.boxZ;
        var step=BoxStep;
        int sx=life.boxX-step.x,sz=life.boxZ-step.y;
        for(int x=0;x<4;x++)
        for(int z=0;z<3;z++)
        {
            bool stand=x==sx && z==sz, goal=x==3 && z==0;
            bool occupied=x==life.boxX && z==life.boxZ;
            bool route=z==life.boxZ && x>life.boxX || x==3 && z<life.boxZ;
            var tile=Surface(board,"踏石",Middle,(x-1.5f)*91,(z-1)*80,84,73,
                stand?Green:occupied?Gold:goal?Cream:route?new Color32(153,136,84,255):new Color32(66,87,74,255),11);
            if(occupied)Model(tile,"AppleCrate",0,0,80);
            else if(goal)Model(tile,"GardenFlowers",0,0,80);
            else if(stand)Heading(tile,"站这里",18,Cream,0,0,82,42);
            else if(route)
            {
                var arrow=Rect(tile,"方向",Middle,0,0,45,45);
                Surface(arrow,"箭身",Middle,-2,0,35,5,Cream,2);
                foreach(int sign in new[]{-1,1})
                    Surface(arrow,"箭头",Middle,10,sign*6,21,5,Cream,2).localRotation=Quaternion.Euler(0,0,-sign*39);
                arrow.transform.localRotation=Quaternion.Euler(0,0,x==3?-90:0);
            }
        }
        int pushes=PushEast?dx:dz;
        Heading(card,PushEast?"站到木箱西侧":"站到木箱北侧",23,Ink,205,104,302,43);
        string next=PushEast && dz>0?$"再绕到北侧，向南推 {dz} 格。":"把箱子推到花丛那一格。";
        Label(card,$"走到地上的金色脚印，面向箱子。\n按 {Controls.Name(FarmKey.Interact)} 向{(PushEast?"东":"南")}推 {pushes} 次，每次一格。\n{next}",18,Wood,203,17,312,124);
        Label(card,sx<0 || sz>2?"脚印在石板路外侧":"上北下南，左西右东",16,Green,202,-77,309,35);
        Action(card,"木箱复位",-204,-192,178,48,()=>{
            life.boxX=1;life.boxZ=1;
            crate.position=BoxPoint(1,1)+Vector3.up*.114f;
            MarkBoxStep();Persist();Open("林中手记");
        }).interactable=life.boxX!=1 || life.boxZ!=1;
        Action(card,"去推木箱",146,-192,239,51,()=>GuideTo(footprints,"木箱脚印"),Green);
    }

    void Ignite(int i)
    {
        if(life.lightOrder>=3)return;
        life.lightOrder=i==orderOfLight[life.lightOrder]?life.lightOrder+1:i==1?1:0;
        feedback.PlayOneShot(bell,soundVolume*.5f);
        Persist();
        MarkBoxStep();
        Notice(life.lightOrder==3?"三盏灯都亮了，跟着金色脚印把木箱推到花丛。":life.lightOrder==0?"星灯熄灭了  月、星、日":$"星灯 {life.lightOrder}/3");
    }

    Vector2Int PushDirection()
    {
        var d=crate.position-player.transform.position;
        return Mathf.Abs(d.x)>Mathf.Abs(d.z)?new Vector2Int(Math.Sign(d.x),0):new Vector2Int(0,Math.Sign(d.z));
    }

    void PushBox()
    {
        if(!BoxStage || !Near(crate,1.74f))return;
        var dir=PushDirection();
        int x=life.boxX+dir.x,z=life.boxZ+dir.y;
        if(dir==Vector2Int.zero || x<0 || z<0 || x>=4 || z>=3){Open("林中手记");return;}
        life.boxX=x;life.boxZ=z;
        if(x==3 && z==0)
        {
            life.solved=true;
            coins+=30;life.chefXP+=25;
            if(waypoint==footprints)waypoint=null;
            Notice("机关打开了，带两份羊毛去西南路牌修桥。");
        }
        else Notice(PushEast?$"跟着脚印，向东还要推 {3-x} 格。":$"站到箱子北侧，再向南推 {z} 格。");
        MarkBoxStep();
        Persist();
    }

    void RestoreBridge()
    {
        if(!life.solved || life.bridge){Open("林中手记");return;}
        if(!TryRemoveItem(40,2)){Notice("需要羊毛 ×2 编绳  喂羊后按 E 剪毛");return;}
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
            Notice("找回松露煎蛋手稿  金币 +90");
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
        if(Near(cupboard))Offer(cupboard.position,"储藏室  存取与出售",()=>Open("储藏室"));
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
            if(Near(l,1.66f))Offer(l.position,runes[i]+(lit?"灯  已点亮":"灯  点亮"),lit?null:(Action)(()=>Ignite(i)));
        }
        var goal=BoxPoint(life.boxX,life.boxZ)+Vector3.up*.114f;
        crate.position=Vector3.MoveTowards(crate.position,goal,Time.deltaTime*3.8f);
        if(!life.solved && Near(crate,1.74f) && crate.position==goal)
        {
            var dir=PushDirection();
            string push=dir.x>0?"东":dir.x<0?"西":dir.y>0?"北":"南";
            string hint=!BoxStage?"查看点灯顺序":dir==BoxStep?"向"+push+"推一格":"向"+push+"推  建议站到金色脚印上";
            Offer(goal,hint,()=>{if(BoxStage)PushBox();else Open("林中手记");},-.46f);
        }
        if(Near(bridgeEnd))Offer(bridgeEnd.position,life.bridge?"前往遗迹  线索":"修复木桥",RestoreBridge);
        if(Near(scroll))Offer(scroll.position,life.legacy?"提灯进旧矿洞":"打开石拱下的旧书",()=>{
            if(life.legacy)EnterMine();else ReadJournal();
        });
    }
}
