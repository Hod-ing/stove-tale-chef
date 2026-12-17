using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Method=VillageLife.Technique;

public sealed partial class FarmInterface
{
    int cookPage, special, first=-1, second=-1;
    static readonly string[] methods={"翻炒","双面煎","分段慢炖","蒸制","烧烤","烘焙","调饮","摆盘"};
    static readonly int[] pantry={1,2,3,8,9,10,11,21,22,33,34,38,39,41,42,43,44,52,53};
    void CookbookNav(RectTransform card)
    {
        string[] tabs={"家常菜","新菜图鉴","自由研发"};
        for(int j=0;j<tabs.Length;j++)
        {
            int page=j;
            Action(card,tabs[j],(j-1)*187,-224,172,41,()=>{
                cookPage=page;
                Open("菜谱");
            },j==cookPage?Green:Paper);
        }
    }

    int ReadyForDish(int id)=>VillageLife.ReadyCount(counts,washed,chopped,id);

    string PreparationHint(int id)
    {
        if(id<0)return "再选一种食材";
        if(ReadyForDish(id)>0)return null;
        if(counts[id]<1)return "缺少"+items[id];
        if(VillageLife.NeedsCut(id) && BoardCount(id)>0)return "到砧板切配"+items[id];
        return "到水槽清洗"+items[id];
    }

    void Specials(RectTransform card)
    {
        CookbookNav(card);
        if(orders.Completed==0)
        {
            Icon(card,"Cookbook",0,68,138);
            Heading(card,"完成第一份委托后开放试菜",24,Ink,0,-58,480,46);
            return;
        }
        var book=VillageLife.Menu;
        bool research=cookPage==2;
        Heading(card,research?"挑两种食材，查看备菜步骤":$"已学会   {life.discoveries} / {book.Length}",20,Wood,-163,174,407,38);
        for(int j=0;j<(research?pantry.Length:book.Length);j++)
        {
            int id=j, food=research?pantry[id]:VillageLife.Result(j,1);
            bool known=research || life.Knows(id);
            var button=Action(card,"",-321+j%5*79,111-j/5*84,72,77,()=>{
                if(!research) special=id;
                else if(first==food) first=-1;
                else if(second==food) second=-1;
                else if(first<0) first=food;
                else second=food;
                Open("菜谱");
            },(research?first==food || second==food:special==id)?Gold:Light);
            if(known) ItemIcon(button.transform,food,0,9,48);
            else
            {
                Icon(button.transform,iconNames[food],0,8,44);
                button.transform.GetChild(1).GetComponent<Image>().color=new Color(.19f,.23f,.17f,.53f);
            }
            string label=research?items[food]+" "+ReadyForDish(food):known?book[j].name:"未发现";
            var txt=Label(button.transform,label,14,Ink,0,-23,70,22);
            txt.resizeTextForBestFit=true;txt.resizeTextMinSize=10;txt.resizeTextMaxSize=14;
            button.interactable=!research || counts[food]>0 || ReadyForDish(food)>0 || first==food || second==food;
        }
        var paper=Surface(card,"研发笔记",Middle,220,-3,305,389,Light,21);
        int i=research?VillageLife.Pair(first,second):special;
        bool learned=i>=0 && life.Knows(i);
        var recipe=i<0?null:book[i];
        int a=research?first:recipe.a,b=research?second:recipe.b;
        if(learned)ItemIcon(paper,VillageLife.Result(i,1),0,139,77);
        else Icon(paper,"RecipePage",0,139,72);
        Heading(paper,learned?recipe.name:research?"试一试新搭配":"残页上的线索",22,Ink,0,80,288,34);
        void Ingredient(int id,int y)
        {
            if(id<0){Label(paper,"请选择食材",16,Wood,0,y,265,33);return;}
            bool cut=VillageLife.NeedsCut(id);
            string name=cut?CutName(id):VillageLife.Prep(id)==VillageLife.Preparation.Rinse?"已洗"+items[id]:items[id];
            Icon(paper,cut?CutIcon(id):iconNames[id],-107,y,36);
            Label(paper,name,17,Ink,-9,y,145,34,TextAnchor.MiddleLeft);
            int ready=ReadyForDish(id);
            Label(paper,ready+" / 1",17,ready>0?Green:Amber,89,y,75,32);
        }
        Ingredient(a,39);Ingredient(b,-2);
        string missing=PreparationHint(a)??PreparationHint(b);
        bool stocked=missing==null;
        string tip=a<0 || b<0?"数字表示已备好的份数":!stocked?missing:
            recipe==null?"未知搭配，可能烧焦":
            (recipe.setup!=null?"先"+recipe.setup+"，再":"")+methods[(int)recipe.technique]+"  做过 "+life.mastery[i]+" 次";
        Label(paper,tip,16,stocked?Green:Wood,0,-52,293,48);
        if(learned && life.mastery[i]>=3)
            Action(paper,life.signature==i?"本店招牌":"设为招牌",0,-97,162,34,()=>{life.signature=i;Persist();Open("菜谱");},Gold);
        else Label(paper,learned?"制作三次后可设为招牌":"",15,Edge,0,-97,271,28);
        bool near=At(cookpot);
        Action(paper,!stocked?"还需备料":!near?"请到灶台前":recipe?.setup!=null?"开始备料":learned?"开始制作":"试制新菜",0,-148,226,46,()=>{
            if(!At(cookpot))return;
            if(i<0) Confirm("这组搭配可能会烧焦，仍要尝试吗？",()=>FinishExperiment(a,b,-1,0));
            else BeginLesson(i);
        },Green).interactable=stocked && near;
    }

    sealed class Lesson
    {
        public int index, step, points;
        public float time, gauge, stroke;
        public bool held,preparing;
        public RectTransform rail,mark,goal;
        public Image food;
        public Text words,stage;
    }
    Lesson lesson;
    static readonly string[] directions={
        "按住左键，按箭头方向快速划动翻锅","等颜色金黄、指针进入绿区，点击翻面",
        "按住左键煨汤，松开后等余温进入绿区","按住加压，松开排气，保持在绿区",
        "按 A / D 翻转烤串，空格确认熟度","按住左键来回揉面，再按空格入炉",
        "按住左键倒入，液面到绿区时松手","点击下方指定的餐盘位置完成摆盘"
    };

    void BeginLesson(int index)
    {
        var recipe=VillageLife.Menu[index];
        if(ReadyForDish(recipe.a)<1 || ReadyForDish(recipe.b)<1){Notice("先按菜谱把两份食材备好");return;}
        var round=lesson=new Lesson{index=index,preparing=recipe.setup!=null};
        Remove(ref modal);
        modal=Full("烹饪",new Color(.04f,.08f,.05f,.52f));
        var panel=Frame(modal,"料理台",Middle,-140,0,674,535);
        ServePreview(modal,index+6,true);
        Heading(panel,methods[(int)recipe.technique]+"  "+recipe.name,28,Ink,0,209,524,48);
        var dish=Plate(panel,"菜肴",Middle,0,95,152,152,Color.white);
        round.food=dish.GetComponent<Image>();round.food.sprite=skin[iconNames[round.preparing?recipe.a:VillageLife.Result(index,1)]];
        round.stage=Heading(panel,"",21,Wood,0,-4,560,36);
        round.words=Label(panel,"",19,Ink,0,-123,594,64);
        round.rail=Surface(panel,"操作区",Middle,0,-61,432,24,Wood,11);
        round.goal=Surface(round.rail,"目标",Middle,0,0,100,22,Green,9);
        round.mark=Surface(round.rail,"指针",Middle,0,0,9,40,Gold,4,1,1,Wood);
        if(recipe.technique==Method.Plate)
        {
            round.rail.gameObject.SetActive(false);
            for(int j=0;j<3;j++)
            {
                int place=j;
                Action(panel,new[]{"左侧","中心","右侧"}[j],(j-1)*151,-64,135,48,
                    ()=>{if(lesson==round) StepLesson(place==(round.step+round.index)%3?1:0);},Green);
            }
        }
        Action(panel,"Esc   保留食材",0,-198,210,42,()=>{lesson=null; Back();});
    }

    void StepLesson(float value)
    {
        var r=lesson;
        if(r.preparing)return;
        r.points+=Mathf.RoundToInt(100*Mathf.Clamp01(value));
        r.time=0;r.gauge=0;r.stroke=0;r.held=false;
        feedback.PlayOneShot(feedback.clip,soundVolume);
        if(++r.step<3) return;
        lesson=null;
        var dish=VillageLife.Menu[r.index];
        FinishExperiment(dish.a,dish.b,r.index,Mathf.Min(100,r.points/3+(Flavoured?6:0)));
    }

    void UpdateLesson()
    {
        if(FarmControls.Cancel){lesson=null;Back();return;}
        var r=lesson;
        float dt=Time.unscaledDeltaTime;
        r.time+=dt;
        var recipe=VillageLife.Menu[r.index];
        if(r.preparing)
        {
            // Portion the ingredient before starting the cooking timer. A miss
            // only resets the measure, so there is no risk of losing stock.
            bool pressed=Input.GetMouseButton(0) || Controls.HeldAction;
            if(pressed)
            {
                r.held=true;
                r.gauge=Mathf.MoveTowards(r.gauge,1,dt*.48f);
            }
            r.goal.sizeDelta=new Vector2(105,22);
            r.goal.anchoredPosition=Vector2.right*63;
            r.mark.anchoredPosition=Vector2.right*(r.gauge-.5f)*420;
            r.stage.text="备料    "+recipe.setup;
            r.words.text="按住左键或空格，指针进入绿区时松开";
            if(!pressed && r.held)
            {
                if(r.gauge>=.525f && r.gauge<=.775f)
                {
                    r.preparing=false;
                    r.food.sprite=skin[iconNames[VillageLife.Result(r.index,1)]];
                    feedback.PlayOneShot(bell,soundVolume*.45f);
                }
                else Notice("再试一次，在绿色范围内松开");
                r.held=false;r.gauge=0;r.time=0;
            }
            return;
        }
        var m=recipe.technique;
        int sign=r.step%2==0?1:-1;
        float target=.42f+((r.index+r.step)%3)*.16f;
        Taste((r.step+Mathf.Clamp01(r.time/6))/3,.45f+r.gauge*.45f);
        bool down=Input.GetMouseButtonDown(0) && !OverFlavour || Controls.Activated,hold=Input.GetMouseButton(0) && !OverFlavour || Controls.HeldAction;
        bool submit=false;
        string text=directions[(int)m].Replace("A / D",Controls.Name(FarmKey.Left)+" / "+Controls.Name(FarmKey.Right)), label=$"第 {r.step+1} 步   /   3";
        float move=Input.GetAxisRaw("Mouse X")*.044f;
        r.goal.sizeDelta=new Vector2(106,22);
        switch(m)
        {
            case Method.Stir:
                if(hold) r.gauge=Mathf.Clamp01(r.gauge+move*sign);
                target=.9f;
                label=sign>0?"向右翻锅 →":"← 向左翻锅";
                r.food.rectTransform.localRotation=Quaternion.Euler(0,0,sign*24*Mathf.Sin(r.gauge*Mathf.PI));
                submit=r.gauge>=.83f;
                break;
            case Method.Pan:
                r.gauge=Mathf.PingPong(r.time*.57f,1);
                submit=down && r.time>.15f;
                label=new[]{"煎至金黄","翻面再煎","起锅装盘"}[r.step];
                r.food.color=Color.Lerp(Color.white,new Color(.85f,.49f,.22f),r.gauge);
                break;
            case Method.Stew:
                // The pot retains heat after the flame is turned off.
                if(hold){r.held=true;r.stroke=Mathf.MoveTowards(r.stroke,.54f,dt*.91f);}
                else r.stroke=Mathf.MoveTowards(r.stroke,0,dt*1.45f);
                r.gauge=Mathf.Min(1,r.gauge+r.stroke*dt);
                label=new[]{"放入"+items[recipe.a],"加入"+items[recipe.b],"小火收汁"}[r.step];
                submit=r.held && !hold && r.stroke==0;
                break;
            case Method.Steam:
                r.gauge=Mathf.Clamp01(r.gauge+(hold?.69f:-.46f)*dt);
                if(Mathf.Abs(r.gauge-target)<.13f) r.stroke+=dt;
                label=$"保持蒸汽   {r.stroke:0.0} / 0.8 秒";
                submit=r.stroke>=.8f;
                break;
            case Method.Grill:
                r.gauge=Mathf.Clamp01(r.gauge+Controls.Direction.x*dt*.66f);
                r.food.rectTransform.localRotation=Quaternion.Euler(0,0,180*r.gauge);
                submit=Controls.Activated;
                break;
            case Method.Bake:
                if(hold) r.gauge=Mathf.Clamp01(r.gauge+Mathf.Abs(move)*.49f);
                label=new[]{"揉合面团","擀开饼皮","送入烤炉"}[r.step];
                r.food.rectTransform.localScale=new Vector3(.68f+r.gauge*.58f,1.13f-r.gauge*.34f,1);
                submit=Controls.Activated;
                break;
            case Method.Pour:
                if(hold){r.gauge=Mathf.Min(1,r.gauge+dt*.56f);r.held=true;}
                submit=r.held && !hold;
                r.food.type=Image.Type.Filled;r.food.fillMethod=Image.FillMethod.Vertical;r.food.fillAmount=r.gauge;
                break;
            case Method.Plate:
                label="请放在"+new[]{"左侧","中心","右侧"}[(r.index+r.step)%3];
                break;
        }
        r.stage.text=label;
        r.words.text=text+"\n已完成 "+r.step+" / 3  本步剩余 "+Mathf.CeilToInt(9-r.time)+" 秒";
        r.mark.anchoredPosition=Vector2.right*(r.gauge-.5f)*420;
        r.goal.anchoredPosition=Vector2.right*(target-.5f)*420;
        if(submit) StepLesson(1-Mathf.Max(0,Mathf.Abs(r.gauge-target)-.075f)*3);
        else if(r.time>=9) StepLesson(0);
    }

    void FinishExperiment(int a,int b,int index,int score)
    {
        Back();
        if(index>=0)score=Mathf.Min(100,score+(Improved(2)?6:0)+2*Skill(0));
        if(index>=0 && score<40){Notice("火候不合适  已保留食材");return;}
        int product=index<0?45:VillageLife.Result(index,VillageLife.Grade(score));
        if(!life.Exchange(counts,washed,chopped,capacity,a,b,product)){Notice("请检查材料和背包空间  未扣料");return;}
        pristine[a]=Mathf.Min(pristine[a],washed[a]);
        pristine[b]=Mathf.Min(pristine[b],washed[b]);
        bool found=index>=0 && life.mastery[index]++==0;
        if(index>=0)Practice(0);
        if(found) life.discoveries++;
        if(index>=0 && score>=65)
        {
            AdvanceFestival(1);
            if(index==life.goal)AdvanceFestival(3);
        }
        if(index>=0)life.chefXP+=found?24:6;
        first=second=-1;
        Persist();
        feedback.PlayOneShot(bell,soundVolume);
        Notice((found?"发现新菜谱  ":"获得 ")+items[product]);
    }
}
