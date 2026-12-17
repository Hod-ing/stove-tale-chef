using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using K=FarmKey;

public sealed partial class FarmInterface
{
    internal readonly FarmControls Controls=new FarmControls();
    readonly Stack<string> history=new Stack<string>();
    int blockedFrame=-1,bind=-1,controlPage;
    internal bool InputBlocked=>Time.frameCount==blockedFrame;
    bool returning;
    FarmVillager dialogueParent;
    Action petParent;
    Text keyMessage;
    Action confirmationCancel;
    static readonly string[] pages={"村庄手册","背包","菜谱","任务","村庄地图","庭院布置","鱼类图鉴","操作说明"};
    static readonly K[] pageKeys={K.Book,K.Bag,K.Recipe,K.Task,K.Map,K.Layout,K.Album,K.Help};
    static readonly KeyCode[] allCodes=(KeyCode[])Enum.GetValues(typeof(KeyCode));

    void BlockFrame()
    {
        blockedFrame=Time.frameCount;
        ClearFocus();
    }
    RectTransform focusRing;
    void ClearFocus()
    {
        Remove(ref focusRing);
        if(EventSystem.current && !EventSystem.current.alreadySelecting && EventSystem.current.currentSelectedGameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }
    void ResetMenus()
    {
        dialogueParent=null;petParent=null;
        bind=-1;history.Clear();confirmationCancel=null;CloseBagExtras();
        previousClick=-1;heldAnimal=null;promptedJump=false;lastPrompt=null;
        BlockFrame();
    }
    void RememberPage(string name)
    {
        // A refresh (e.g. claim, purchase or withdraw) replaces this page.
        // Following a tab back to an ancestor must not create a navigation loop.
        if(!returning && screen!=null && screen!=name && modal)
        {
            if(history.Contains(name))
            {
                while(history.Pop()!=name) { }
            }
            else if(screen=="村民对话" && speaker)
            {
                dialogueParent=speaker;
                history.Push(screen);
            }
            else if(screen=="牧场选项" && petParent!=null)history.Push(screen);
            else if(screen=="村庄手册" || screen=="游戏暂停" || screen=="设置" || screen=="操作说明" ||
                    screen=="商店" || screen=="村庄生活" || screen=="村庄地图" || screen=="任务" || screen=="等级奖励" ||
                    screen=="背包" || screen=="相关菜谱" || screen=="庭院餐厅" || screen=="成长手册" || screen=="林中手记")
                history.Push(screen);
        }
        returning=false;confirmationCancel=null;bind=-1;
        BlockFrame();CloseBagExtras();
    }
    void ReturnLayer()
    {
        if(bind>=0){bind=-1;Open("操作设置");return;}
        if(discardPanel){CancelDiscard();BlockFrame();return;}
        if(bagPopup){ReturnBagLayer();return;}
        if(confirmationCancel!=null){var cancel=confirmationCancel;confirmationCancel=null;cancel();return;}
        if(screen=="设置")PlayerPrefs.Save();
        if(history.Count==0){Back();return;}
        var previous=history.Pop();
        if(screen=="庭院布置")RestoreLayout();
        if(previous=="村民对话" && dialogueParent)
        {
            Remove(ref modal);
            Talk(dialogueParent);
            return;
        }
        if(previous=="牧场选项" && petParent!=null)
        {
            Remove(ref modal);
            petParent();
            return;
        }
        returning=true;
        Open(previous);
    }
    bool TextEntry()
    {
        var current=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
        return current && current.TryGetComponent<InputField>(out var field) && field.isFocused;
    }
    void MenuControls()
    {
        if(InputBlocked)return;
        if(focusRing && (!EventSystem.current || focusRing.parent.gameObject!=EventSystem.current.currentSelectedGameObject))
            Remove(ref focusRing);
        if(bind>=0){ListenKey();return;}
        if(TextEntry())return;
        if(screen=="村民对话"){TalkInput();return;}
        if(screen=="背包" && !discardPanel && BagControls())return;
        if(discardPanel && FarmControls.Cancel){ReturnLayer();return;}
        if(Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1) &&
            screen!="庭院布置" && screen!="背包")
        {
            if(modal)ReturnLayer();
            return;
        }
        if(playing && modal && !discardPanel && !bagPopup && !confirmationActive)
            for(int j=0;j<pages.Length;j++)
                if(screen==pages[j] && Controls.Down(pageKeys[j])){ReturnLayer();return;}
        if(screen=="庭院布置" && !confirmationActive){TickLayout();return;}
        var scope=discardPanel?discardPanel:bagPopup?bagPopup:modal?modal:menu;
        if(scope)Navigate(scope);
    }
    bool confirmationActive=>confirmationCancel!=null;
    void Focus(Button button)
    {
        if(!button || !EventSystem.current)return;
        Remove(ref focusRing);
        button.Select();
        var target=(RectTransform)button.transform;
        focusRing=Surface(target,"键盘选中",Middle,0,0,target.rect.width+8,target.rect.height+8,
            Color.clear,16,0,3,new Color32(240,145,53,255));
    }
    bool DirectionKey(K key)=>Controls[key]!=KeyCode.Space && Controls.Down(key);
    int NavVertical()=>Input.GetKeyDown(KeyCode.UpArrow) || DirectionKey(K.Forward)?-1:
        Input.GetKeyDown(KeyCode.DownArrow) || DirectionKey(K.Back)?1:0;
    int NavHorizontal()=>Input.GetKeyDown(KeyCode.LeftArrow) || DirectionKey(K.Left)?-1:
        Input.GetKeyDown(KeyCode.RightArrow) || DirectionKey(K.Right)?1:0;
    void Navigate(RectTransform scope)
    {
        int step=NavVertical();
        if(step==0)step=NavHorizontal();
        bool submit=FarmControls.Enter || Input.GetKeyDown(KeyCode.Space);
        if(step==0 && !submit)return;
        var buttons=scope.GetComponentsInChildren<Button>().Where(b=>b.IsInteractable() && b.isActiveAndEnabled && b.name!="×").ToArray();
        if(buttons.Length==0)return;
        int index=Array.FindIndex(buttons,b=>b.gameObject==EventSystem.current.currentSelectedGameObject);
        if(step!=0 || index<0)
        {
            int target=index<0?(step<0?buttons.Length-1:0):(index+step+buttons.Length)%buttons.Length;
            Focus(buttons[target]);return;
        }
        // A purchase, gift or destructive operation always needs explicit focus.
        if(submit && !Input.GetMouseButton(0)){BlockFrame();buttons[index].onClick.Invoke();}
    }
    bool Shortcut()
    {
        if(Input.GetKeyDown(KeyCode.Escape)){Open("游戏暂停");return true;}
        for(int i=0;i<pages.Length;i++)
        {
            if(!Controls.Down(pageKeys[i]))continue;
            SwitchModule(pages[i]);return true;
        }
        return false;
    }
    void ListenKey()
    {
        if(Input.GetKeyDown(KeyCode.Escape)){bind=-1;Open("操作设置");return;}
        if(!Input.anyKeyDown)return;
        foreach(var code in allCodes)
        {
            if(code==KeyCode.None || code>=KeyCode.Mouse0 || !Input.GetKeyDown(code))continue;
            if(!Controls.Assign(bind,code,out string issue)){keyMessage.text=issue+"  Esc 取消";return;}
            bind=-1;ApplyControls();return;
        }
    }
    void ApplyControls()
    {
        Controls.Save();Controls.StopRun();RefreshKeyHints();Open("操作设置");
    }
    void ControlPage(RectTransform card)
    {
        keyMessage=Heading(card,"点选按键后按下新键  更改自动保存在本机",17,Wood,0,178,679,34);
        for(int n=0;n<10;n++)
        {
            int index=n+controlPage*10;
            if(index>=FarmControls.Titles.Length)break;
            float x=n%2==0?-171:171,y=126-n/2*54;
            var row=Surface(card,"键位",Middle,x,y,323,47,Light,11);
            Heading(row,FarmControls.Titles[index],18,Ink,-71,0,144,37);
            Button btn=null;
            btn=Action(row,Controls.Name((K)index),73,0,151,38,()=>{
                bind=index;keyMessage.text="请按新键  Esc 取消";
                btn.GetComponentInChildren<Text>().text="等待输入";
            },Green);
        }
        if(controlPage==1)
        {
            void Option(string title,bool yes,float x,float y,Action change)
            {
                Action(card,title+(yes?"  开":"  关"),x,y,154,44,()=>{change();ApplyControls();},yes?Green:Paper);
            }
            Option("智能互动",Controls.smart,86,-36,()=>Controls.smart=!Controls.smart);
            Option("交互提示",Controls.hints,252,-36,()=>Controls.hints=!Controls.hints);
            Option("切换跑步",Controls.toggleRun,-252,-90,()=>Controls.toggleRun=!Controls.toggleRun);
            Option("反转 Y 轴",Controls.invert,-86,-90,()=>Controls.invert=!Controls.invert);
            Label(card,"Esc、回车和数字键保留",16,Wood,171,-90,321,37);
        }
        Action(card,controlPage==0?"更多键位与选项":"常用键位",-225,-169,209,49,()=>{controlPage=1-controlPage;Open("操作设置");},Green);
        Action(card,"恢复默认",0,-169,190,49,()=>Confirm("恢复全部默认键位和操作选项？",()=>{Controls.Defaults();ApplyControls();}));
        Action(card,"完成",225,-169,190,49,ReturnLayer,Green);
    }
    int helpPage;
    void HelpPage(RectTransform card)
    {
        string[] sections={"探索","物品","做菜","垂钓"};
        for(int n=0;n<sections.Length;n++)
        {
            int i=n;
            Action(card,sections[i],(i-1.5f)*166,160,151,44,()=>{helpPage=i;Open("操作说明");},i==helpPage?Green:Paper);
        }
        string jump=Controls.Name(K.Jump),use=Controls.Name(K.Interact);
        var rows=new[]{
            new[]{Controls.Caption("WASD")+"   移动  "+Controls.Name(K.Run)+(Controls.toggleRun?" 切换奔跑":" 按住奔跑")+"  "+Controls.Name(K.Crouch)+" 潜行",
                jump+" 跳跃  "+use+" 和当前目标互动",
                Controls.smart && Controls.hints?"站稳并正对目标，看到双键提示时也可以按 "+jump:"已使用独立互动键，跳跃不会触发互动",
                "长按 "+use+" 打开动物选项  鼠标左键使用手持物品",
                Controls.Caption("M 地图  J 委托和活动报名  Tab 村庄手册")},
            new[]{Controls.Name(K.Bag)+" 打开背包  滚轮换物品，背包内滚动列表","单击选中，再点另一格交换  拖放也可交换","双击使用  右键拆分、查看菜谱或丢弃","选中物品后按 1–6 绑定快捷栏  Shift 点击快速存取","找铜扣购货  "+Controls.Caption("L 图鉴     R 菜谱     G 布置")},
            new[]{"先听萝卜婶交代委托，选中接单才解锁菜谱","在水槽按住左键来回洗，留意背包蓝色水滴","砧板指针进入绿区，按左键或空格切配","灶台按住升温，松开降温，响铃后再按一次出锅","制作中按 Esc 取消  移到交付窗交菜"},
            new[]{"升至 2 级后到栈桥，面朝湖水开始垂钓","长按空格或左键蓄力，松开抛竿","看到咬钩提示时按一下，按住收线，松开减压","方向键挑选渔获处理方式，回车确认","结算后可继续抛竿，按 Esc 结束"}};
        for(int j=0;j<5;j++)
        {
            var row=Surface(card,"操作说明",Middle,0,93-j*50,664,44,j%2==0?Light:Paper,9);
            Heading(row,(j+1).ToString("00"),16,Edge,-295,0,49,35);
            Label(row,rows[helpPage][j],18,Ink,28,0,573,41,TextAnchor.MiddleLeft);
        }
        Action(card,"操作设置",-119,-175,207,49,()=>Open("操作设置"));
        Action(card,"知道了",119,-175,207,49,ReturnLayer,Green);
    }
}
