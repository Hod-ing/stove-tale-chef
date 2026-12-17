using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Role=FarmVillager.Role;

public sealed partial class FarmInterface
{
    static readonly string[] ChapterLines={
        "后院那几张桌子，该开张啦。给第一位客人端道菜，等他吃完再收桌。",
        "我给你留了几样好工具。升一次级，再攒三次四星以上的评价，看看街坊们怎么说。",
        "我从前也只会煮鱼。试出三道新菜，把最拿手的一道挂到招牌上吧。",
        "今年庆典有好几场比赛。选一场感兴趣的，带一枚奖章回来！",
        "有位客人专程来尝你的招牌菜。给评论家留个好印象，至少拿到四星。",
        "还记得那盘萝卜吗？做盘萝卜，再加一碗蒸蛋、一道招牌。今晚你来掌勺。"};
    static readonly string[] chapterTitles={"小馆开张","街坊口碑","独家招牌","庆典夺魁","挑剔的食客","全村长桌宴"};
    static readonly string[] chapterIcons={"InnSign","Coins","RecipePage","Koi","Cloche","MasterChef"};
    static readonly Role[] patrons={Role.Aunt,Role.Merchant,Role.Fisher,Role.Fisher,Role.Merchant,Role.Aunt};
    bool Master=>life!=null && life.chapters==6;
    bool NeedsCritic=>life.chapters==4 && life.accepted && !life.critic;
    Role Patron=>patrons[Mathf.Clamp(life.chapters,0,5)];
    string PatronName=>Patron==Role.Aunt?"萝卜婶":Patron==Role.Merchant?"铜扣":"阿鲤";
    string AfterHint()=>Master?"大厨 · 自由经营":!life.accepted?"去找"+PatronName+" · E 交谈":
        ChapterReady?"J · "+(life.chapters==5?"准备开席":"领取奖励"):chapterTitles[life.chapters]+" · J 查看";

    int BestCourse(int recipe)
    {
        for(int grade=3;grade>=1;grade--)
        {
            int id=DishId(recipe,grade);
            if(counts[id]>0)return id;
        }
        return -1;
    }
    int[] Courses()=>new[]{BestCourse(0),BestCourse(3),life.signature<0?-1:BestCourse(6+life.signature)};
    bool ChapterReady
    {
        get
        {
            if(!orders.Chef || !life.accepted)return false;
            switch(life.chapters)
            {
                case 0:return life.sales>0;
                case 1:return life.improvements!=0 && life.goodReviews>=3;
                case 2:return life.discoveries>=3 && life.signature>=0;
                case 3:return life.eventWins>0;
                case 4:return life.critic;
                case 5:return !life.open && Courses().All(id=>id>=0);
                default:return false;
            }
        }
    }
    string ChapterGoal()
    {
        switch(life.chapters)
        {
            case 0:return $"南瓜地外木牌开店，在桌边接单，用 Tab 端菜。\n已服务 {life.sales} 位客人，目标 1 位。";
            case 1:return $"四星以上评价 {life.goodReviews}/3    ·    工坊升级 {(life.improvements!=0?1:0)}/1\n高品质、快速上菜能得到更好的评价。";
            case 2:return $"新菜 {life.discoveries}/3    ·    招牌 {(life.signature<0?"待选":DishTitle(life.signature+6))}\n同一道新菜成功制作三次，在新菜图鉴中设为招牌。";
            case 3:return $"打开庆典，任选一项挑战并达成目标。\n已获奖 {life.eventWins} 次，失败可重试。";
            case 4:return "开店后下一位新客人是美食评论家。\n端上良好或完美的招牌菜，收到四星评价。";
            default:
                string[] course={"盐炒萝卜","鲜奶蒸蛋",life.signature<0?"招牌菜":DishTitle(life.signature+6)};
                var ids=Courses();
                return string.Join("   ",course.Select((s,i)=>s+(ids[i]<0?"  缺":"  齐")))+"\n"+(life.open?"先停止迎客，清桌后打烊。":"各备一份，到庭院木牌旁按 J 开席。");
        }
    }
    void AfterStory(RectTransform card)
    {
        if(Master)
        {
            Icon(card,"MasterChef",0,114,124);
            Heading(card,life.restaurant+"   ·   全村长桌宴",26,Ink,0,19,651,41);
            Label(card,$"已完成全部十章    ·    发现新菜 {life.discoveries}/20\n累计招待 {life.sales} 位客人    ·    庆典获奖 {life.eventWins} 次",19,Wood,0,-52,664,78);
            Action(card,"回看授勋",-136,-150,221,49,()=>Open("大厨授勋"),Green);
            Action(card,"村庄庆典",136,-150,221,49,()=>Open("村庄庆典"));
            return;
        }
        int j=life.chapters;
        Icon(card,chapterIcons[j],0,128,102);
        Heading(card,$"第 {5+j} 章   ·   {chapterTitles[j]}",27,Ink,0,46,644,46);
        if(!life.accepted)
        {
            Label(card,"有人给你留了口信，去和"+PatronName+"交谈。\n"+(Patron==Role.Fisher?"西边栈桥":Patron==Role.Aunt?"小屋前左侧":"屋前的货箱旁"),20,Wood,0,-38,671,90);
            Action(card,"去找"+PatronName,0,-151,270,54,()=>{
                waypoint=villagers.First(v=>v.Identity==Patron).transform;waypointName=PatronName;Back();
            },Green);
            return;
        }
        Label(card,Controls.Caption(ChapterGoal()),19,Wood,0,-36,697,99);
        var dest=new[]{"庭院餐厅","升级工坊","菜谱","村庄庆典","庭院餐厅","菜谱"}[j];
        Action(card,dest,-153,-151,250,53,()=>SwitchModule(dest));
        bool near=Near(sign,2.45f);
        Action(card,j==5?(near?"全村开席":"请到餐厅木牌旁"):"领取奖励",147,-151,259,53,()=>{
            if(j!=life.chapters || !ChapterReady)return;
            if(j==5)Confirm("使用三份料理，邀请大家入席？",FinishChapter);
            else FinishChapter();
        },Green).interactable=ChapterReady && (j!=5 || near);
    }

    void FinishChapter()
    {
        if(!ChapterReady)return;
        bool end=life.chapters==5;
        if(end)
        {
            if(!Near(sign,2.45f))return;
            foreach(int id in Courses())counts[id]--;
        }
        life.accepted=false;life.chapters++;coins+=end?200:55;life.chefXP+=100;
        Persist();feedback.PlayOneShot(bell,soundVolume);
        if(end)BeginFeast();
        else {Open("任务");Notice("章节完成 · 55 金币   100 经验");}
    }
}
