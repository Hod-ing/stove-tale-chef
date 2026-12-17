using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using K=FarmKey;

public sealed partial class FarmInterface
{
    Text speech,conversationHint;
    string line;
    VillageLine activeCue;
    float typeTime,zoomTime,confirmAfter;
    Vector3 portraitPosition;
    Quaternion portraitRotation;
    float portraitZoom;
    bool framed;
    Button[] choices;
    int highlighted;
    void Say(VillageLine cue)
    {
        activeCue=cue;
        PlayVoice(cue,speaker);
        line=cue.Words;typeTime=0;highlighted=-1;
        speech.text="";ClearFocus();
        confirmAfter=Time.unscaledTime+.22f;
    }

    void RevealLine()
    {
        typeTime=line.Length;
        speech.text=line;
        confirmAfter=Time.unscaledTime+.2f;
    }
    bool CanCommitRequest()
    {
        if(typeTime<line.Length){RevealLine();return false;}
        return Time.unscaledTime>=confirmAfter;
    }

    void Chat()
    {
        switch(speaker.Identity)
        {
            case FarmVillager.Role.Fisher: Say(Dark?VillageLine.Night:VillageLine.Rainbow);break;
            case FarmVillager.Role.Merchant: Say(MarketOpen?VillageLine.Market:VillageLine.Offer);break;
            default: Say(Season==3?VillageLine.Snow:Today==Weather.Rain?VillageLine.Rain:VillageLine.Compost);break;
        }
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
        // Keep subtitles readable ahead of speech, and allow an immediate reveal.
        float rate=voice.clip?Mathf.Clamp(line.Length*1.85f/voice.clip.length,10,24):32;
        typeTime+=Time.unscaledDeltaTime*rate;
        if(typeTime<line.Length)
        {
            conversationHint.text="空格   显示全文";
            if(submit){RevealLine();return;}
            speech.text=line.Substring(0,Mathf.Min((int)typeTime,line.Length));
            return;
        }
        speech.text=line;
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
