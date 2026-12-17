using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using K=FarmKey;

public sealed partial class FarmInterface
{
    Text speech,conversationHint;
    string line;
    float typeTime,zoomTime,confirmAfter;
    Vector3 portraitPosition;
    Quaternion portraitRotation;
    float portraitZoom;
    bool framed;
    Button[] choices;
    int highlighted;
    void Say(string words)
    {
        line=Controls.Caption(words);typeTime=0;highlighted=-1;
        speech.text="";ClearFocus();
        confirmAfter=Time.unscaledTime+.22f;
        speaker.Speaking=true;
    }

    void RevealLine()
    {
        typeTime=line.Length;
        speech.text=line;
        speaker.Speaking=false;
        confirmAfter=Time.unscaledTime+.2f;
    }
    bool CanCommitRequest()
    {
        if(typeTime<line.Length){RevealLine();return false;}
        return Time.unscaledTime>=confirmAfter;
    }

    void Chat()
    {
        if(speaker.Identity==FarmVillager.Role.Fisher)
            Say(Dark?"夜深了，鱼漂要盯紧。鲶鱼这会儿最活跃。":"下过雨再来栈桥吧。金色的鱼有时会跟着彩虹一起出现。");
        else if(speaker.Identity==FarmVillager.Role.Merchant)
            Say(MarketOpen?"夜市正热闹。煎个蛋去吧，摊主还没吃晚饭。":"晚六点来餐厅南边看看，夜市的特价每天都不一样。");
        else Say(Season==3?"冬天的雪浇不透土，记得给菜地浇水。":Today==Weather.Rain?"听这雨声，菜园今天省了浇水的工夫。":"有些菜做坏了也别急着扔。堆成肥，明天的菜就长得好。");
    }
    void TalkInput()
    {
        if(!speaker || !speech)return;
        if(FarmControls.Cancel){Back();return;}
        if(framed)
        {
            zoomTime=Mathf.Min(1,zoomTime+Time.unscaledDeltaTime/.34f);
            var eye=player.eyes;
            float t=Mathf.SmoothStep(0,1,zoomTime);
            eye.transform.SetLocalPositionAndRotation(Vector3.Lerp(previousEyePosition,portraitPosition,t),
                Quaternion.Slerp(previousEyeRotation,portraitRotation,t));
            eye.fieldOfView=Mathf.Lerp(previousFov,portraitZoom,t);
        }
        bool submit=Input.GetKeyDown(KeyCode.Space) || FarmControls.Enter || Controls.Down(K.Interact);
        typeTime+=Time.unscaledDeltaTime*32;
        if(typeTime<line.Length)
        {
            conversationHint.text="空格   显示全文";
            if(submit){RevealLine();return;}
            speech.text=line.Substring(0,Mathf.Min((int)typeTime,line.Length));
            return;
        }
        speech.text=line;speaker.Speaking=false;
        if(choices==null)
            choices=modal.GetComponentsInChildren<Button>().Where(b=>b.IsInteractable())
                .OrderByDescending(b=>b.name=="听听委托" || b.name=="接下委托")
                .ThenBy(b=>b.name=="Esc   结束交谈").ToArray();
        if(choices.Length==0)return;
        int dir=NavVertical();if(dir==0)dir=NavHorizontal();
        conversationHint.text="↑ ↓ 选择    空格 确认    Esc 返回";
        if(dir!=0)
        {
            highlighted=highlighted<0?(dir>0?0:choices.Length-1):(highlighted+dir+choices.Length)%choices.Length;
            Focus(choices[highlighted]);return;
        }
        if(!submit || Time.unscaledTime<confirmAfter)return;
        if(highlighted<0)
        {
            if(choices[0].GetComponentInChildren<Text>().text=="听听委托")choices[0].onClick.Invoke();
            else conversationHint.text="请先按 ↑ ↓ 选中一个选项";
            return;
        }
        var target=choices[highlighted];
        highlighted=-1;BlockFrame();
        if(target && target.IsInteractable())target.onClick.Invoke();
    }
}
