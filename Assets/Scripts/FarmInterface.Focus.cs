using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using K=FarmKey;
using Job=PastureVisit.Action;
using Kind=FarmWildlife.Species;

public sealed partial class FarmInterface
{
    RectTransform jumpBox,focusMarker;
    Text jumpLabel,helpLabel,runLabel;
    readonly Text[] beltShortcuts=new Text[5];
    Light targetGlow;
    Vector3 focusPoint,lastPoint;
    string lastPrompt;
    bool promptedJump;
    int focusStock=-1;
    PastureAnimal focusAnimal,heldAnimal;
    float heldFor;
    internal bool CameraOwned=>speaker || care!=null || ChoppingActive || restPanel || feast || preview;
    readonly string[] beltNames={"背包","菜谱","任务","地图","暂停"};
    void RefreshKeyHints()
    {
        if(!hud || !jumpLabel)return;
        helpLabel.text=Controls.Name(K.Help)+"   操作说明";
        jumpLabel.text=Controls.Name(K.Jump)+"   跳跃";
        if(!runLabel)
        {
            var run=hud.Find("跑步提示");
            if(run)
            {
                foreach(Transform child in run)child.gameObject.SetActive(false);
                runLabel=Heading(run,"",17,Cream,0,0,143,40);
            }
        }
        if(runLabel)runLabel.text=Controls.Name(K.Run)+"   奔跑";
        if(!beltShortcuts[0])
        {
            var strip=beltCounts[0].transform.parent.parent;
            foreach(Transform child in strip)
                if(!beltCounts.Any(t=>t.transform.parent==child))child.gameObject.SetActive(false);
            for(int j=0;j<5;j++)
            {
                var label=Heading(strip,"",16,Cream,-216+j*108,-30,104,29);
                label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=16;
                beltShortcuts[j]=label;
            }
        }
        var keys=new[]{K.Bag,K.Recipe,K.Task,K.Map};
        for(int j=0;j<5;j++)
            beltShortcuts[j].text=(j==4?"Esc":Controls.Name(keys[j]))+"  "+beltNames[j];
        order.text=Controls.Caption(OrderHint());
    }

    void ShowTarget(bool visible,Vector3 point)
    {
        if(visible && !focusMarker)
        {
            focusMarker=Rect(hud,"当前交互目标",Middle,0,0,26,26);
            Diamond(focusMarker,0,0,18,Pine);Diamond(focusMarker,0,0,12,Gold);
        }
        if(visible && !targetGlow)
        {
            targetGlow=new GameObject("交互高亮").AddComponent<Light>();
            targetGlow.transform.SetParent(transform);
            targetGlow.color=new Color(1,.85f,.45f);targetGlow.range=1.26f;
            targetGlow.shadows=LightShadows.None;
        }
        if(targetGlow)targetGlow.enabled=visible;
        if(focusMarker)focusMarker.gameObject.SetActive(visible);
        if(!visible)return;
        float pulse=Mathf.Sin(Time.time*4);
        targetGlow.transform.position=point+Vector3.up*.4f;
        targetGlow.intensity=.57f+.12f*pulse;
        var coord=player.eyes.WorldToViewportPoint(point+Vector3.up*(.63f+.026f*pulse));
        focusMarker.gameObject.SetActive(coord.z>0 && coord.x>.04f && coord.x<.96f && coord.y>.28f && coord.y<.89f);
        focusMarker.anchoredPosition=new Vector2((coord.x-.5f)*hud.rect.width,(coord.y-.5f)*hud.rect.height);
    }

    void DispatchWorld()
    {
        var use=interact;var pet=focusAnimal;var caption=prompt;
        int stock=focusStock;Vector3 point=focusPoint;
        interact=null;prompt=null;focusStock=-1;focusAnimal=null;bestOffer=float.PositiveInfinity;
        bool available=CanApproachBoard && !InputBlocked && !aiming && !player.MenusOpen;
        if(!available)
        {
            ShowTarget(false,point);HintAtBoard(null,this);
            heldAnimal=null;lastPrompt=null;promptedJump=false;
            if(!InputBlocked && player.Jumping && !player.MenusOpen && Controls.Down(K.Jump))player.QueueJump();
            return;
        }
        var delta=PastureVisit.Flat(point-player.transform.position);
        bool facing=delta.magnitude<2.25f && Vector3.Dot(player.transform.forward,delta.normalized)>.55f;
        bool stable=caption!=null && lastPrompt==caption && (point-lastPoint).sqrMagnitude<.14f;
        bool smart=use!=null && FarmControls.CanUseJump(Controls.smart && Controls.hints,stable,facing,
            player.Sprinting,player.GroundSpeed,player.Jumping);
        // Never accept a shortcut before the player has seen it on this target.
        bool acceptJump=smart && promptedJump;
        promptedJump=smart;
        lastPrompt=caption;lastPoint=point;
        string key=Controls.Name(K.Interact);
        bool hasTool=stock!=-1 && ActiveStock==stock && Grade(belt[cursor])<0;
        string hint=Controls.Caption(caption);
        if(use!=null)
        {
            hint=(smart?Controls.Name(K.Jump)+" / ":"")+key+"   "+hint;
            if(hasTool)hint+="  左键使用";
            if(pet)hint+="\n"+life.petNames[(int)pet.Kind]+"  长按 "+key+" 查看更多";
        }
        if(heldAnimal && heldAnimal!=pet)heldAnimal=null;
        if(pet && use==null)hint+="\n长按 "+key+" 查看更多";
        if(pet && Controls.Down(K.Interact)){heldAnimal=pet;heldFor=0;}
        if(heldAnimal && Controls.Held(K.Interact))
        {
            heldFor+=Time.unscaledDeltaTime;
            if(heldFor>.1f)hint=caption+"\n"+new string('◆',Mathf.Clamp((int)(heldFor*15),1,6))+"   更多互动";
        }
        jumpBox.gameObject.SetActive(!smart);
        HintAtBoard(Controls.hints?hint:null,this);
        ShowTarget(Controls.hints && use!=null && facing,point);
        if(heldAnimal && heldFor>=.4f)
        {
            heldAnimal=null;lastPrompt=null;promptedJump=false;HintAtBoard(null,this);ShowTarget(false,point);
            PetOptions(pet,use,caption);return;
        }
        bool tap=heldAnimal && !Controls.Held(K.Interact);
        if(tap)heldAnimal=null;
        bool jump=Controls.Down(K.Jump);
        if(jump && !acceptJump){heldAnimal=null;player.QueueJump();return;}
        bool click=Input.GetMouseButtonDown(0);
        if(use!=null && (smart && jump || tap || !pet && Controls.Down(K.Interact) || hasTool && click))
        {
            heldAnimal=null;lastPrompt=null;promptedJump=false;HintAtBoard(null,this);ShowTarget(false,point);
            use();BlockFrame();
        }
        else if(click && !hasTool && !Input.GetMouseButton(1))UseStock(belt[cursor],false);
    }

    void PetOptions(PastureAnimal animal,Action primary,string caption)
    {
        int i=(int)animal.Kind;
        modal=Full("牧场选项",new Color(.05f,.08f,.06f,.46f));screen="牧场选项";
        player.MenusOpen=true;player.SetCursor();hud.gameObject.SetActive(false);Time.timeScale=0;
        BlockFrame();
        var panel=Frame(modal,"牧场",Middle,0,0,647,409);
        Heading(panel,PetName(animal)+"  亲密 "+life.petTrust[animal.Tag]+(life.fedPet[animal.Tag]==life.day?"  今天喂过":""),24,Ink,0,144,542,44);
        Label(panel,caption,18,Wood,0,92,524,44);
        int[] icons={22,40,21,41};
        ItemIcon(panel,icons[i],0,23,79);
        Action(panel,"查看手账",-177,15,181,51,()=>{
            petParent=()=>PetOptions(animal,primary,caption);
            Open("牧场手账");
        });
        Action(panel,"抚摸梳毛",177,15,181,51,()=>{
            Back();if(animal && Near(animal.transform,2.8f))BeginCare(Job.Brush,animal);
        },Green).interactable=CanGroom(animal) && !animal.Guide;
        Action(panel,caption,0,-63,420,52,()=>{
            Back();if(animal && Near(animal.transform,2.8f))primary?.Invoke();
        },Green).interactable=primary!=null;
        Action(panel,"返回",0,-138,153,46,Back);
    }
}
