using System;
using System.Text.RegularExpressions;
using UnityEngine;

public enum FarmKey
{
    Forward,Back,Left,Right,Run,Crouch,Jump,Interact,Book,Bag,Recipe,Task,Map,Layout,Album,View,Help
}

// Keyboard bindings are machine preferences. Save slots only contain the player's progress.
public sealed class FarmControls
{
    const string Prefix="KitchenStory.Controls.";
    public static readonly string[] Titles={
        "前进","后退","向左","向右","奔跑","潜行","跳跃","互动",
        "村庄手册","背包","菜谱","任务","地图","庭院布置","图鉴","全景","帮助"};
    static readonly KeyCode[] defaults={
        KeyCode.W,KeyCode.S,KeyCode.A,KeyCode.D,KeyCode.LeftShift,KeyCode.LeftControl,
        KeyCode.Space,KeyCode.E,KeyCode.Tab,KeyCode.B,KeyCode.R,KeyCode.J,
        KeyCode.M,KeyCode.G,KeyCode.L,KeyCode.F3,KeyCode.F1};
    readonly KeyCode[] keys=(KeyCode[])defaults.Clone();
    public bool smart=true, toggleRun, hints=true, invert;
    public bool Running { get; private set; }
    public bool Crouching=>Held(FarmKey.Crouch);
    public KeyCode this[FarmKey id]=>keys[(int)id];
    public string Name(FarmKey id)=>Pretty(this[id]);
    public bool Down(FarmKey id)=>Pressed(this[id]);
    public bool Held(FarmKey id)=>Holding(this[id]);
    public bool Activated=>Down(FarmKey.Jump) || Input.GetKeyDown(KeyCode.Space);
    public bool HeldAction=>Held(FarmKey.Jump) || Input.GetKey(KeyCode.Space);
    public static bool Enter=>Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    public static bool Cancel=>Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1);
    public static int Digit()
    {
        for(int i=0;i<6;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i) || Input.GetKeyDown(KeyCode.Keypad1+i))return i;
        return -1;
    }
    public Vector3 Direction=>Vector3.ClampMagnitude(new Vector3(
        (Held(FarmKey.Right)?1:0)-(Held(FarmKey.Left)?1:0),0,
        (Held(FarmKey.Forward)?1:0)-(Held(FarmKey.Back)?1:0)),1);
    public void StopRun()=>Running=false;
    public bool UpdateRun(bool moving)
    {
        if(toggleRun){if(Down(FarmKey.Run))Running=!Running;}
        else Running=Held(FarmKey.Run);
        if(Crouching)Running=false;
        return moving && Running;
    }
    static KeyCode Other(KeyCode k)=>k==KeyCode.LeftShift?KeyCode.RightShift:
        k==KeyCode.LeftControl?KeyCode.RightControl:k;
    static bool Pressed(KeyCode k)=>Input.GetKeyDown(k) || (k!=Other(k) && Input.GetKeyDown(Other(k)));
    static bool Holding(KeyCode k)=>Input.GetKey(k) || (k!=Other(k) && Input.GetKey(Other(k)));
    public static KeyCode Normalize(KeyCode k)=>k==KeyCode.RightShift?KeyCode.LeftShift:k==KeyCode.RightControl?KeyCode.LeftControl:k;
    static string Pretty(KeyCode k)=>k==KeyCode.Space?"空格":k==KeyCode.LeftControl?"Ctrl":k==KeyCode.LeftShift?"Shift":k.ToString();
    public static bool Rebindable(KeyCode key)=>key>=KeyCode.A && key<=KeyCode.Z ||
        key>=KeyCode.F1 && key<=KeyCode.F12 || key==KeyCode.Tab || key==KeyCode.LeftControl ||
        key==KeyCode.LeftShift || key==KeyCode.Space;
    public bool Assign(int index,KeyCode key,out string reason)
    {
        key=Normalize(key);
        reason="仅支持字母、F1–F12、Tab、空格、Shift 和 Ctrl";
        if(index<0 || index>=keys.Length || !Rebindable(key))return false;
        int other=Array.IndexOf(keys,key);
        if(other>=0 && other!=index){reason=Pretty(key)+" 已用于"+Titles[other];return false;}
        keys[index]=key;
        reason="";
        return true;
    }
    public void Defaults()
    {
        Array.Copy(defaults,keys,keys.Length);
        smart=hints=true;toggleRun=invert=Running=false;
    }
    public void Load()
    {
        Defaults();
        var copy=new KeyCode[keys.Length];
        for(int i=0;i<keys.Length;i++)
        {
            copy[i]=(KeyCode)PlayerPrefs.GetInt(Prefix+(FarmKey)i,(int)defaults[i]);
            if(!Rebindable(copy[i]) || Array.IndexOf(copy,copy[i],0,i)>=0)return;
        }
        Array.Copy(copy,keys,keys.Length);
        smart=PlayerPrefs.GetInt(Prefix+"Smart",1)>0;
        hints=PlayerPrefs.GetInt(Prefix+"Hints",1)>0;
        toggleRun=PlayerPrefs.GetInt(Prefix+"Toggle",0)>0;
        invert=PlayerPrefs.GetInt(Prefix+"Invert",0)>0;
    }
    public void Save()
    {
        for(int i=0;i<keys.Length;i++)PlayerPrefs.SetInt(Prefix+(FarmKey)i,(int)keys[i]);
        PlayerPrefs.SetInt(Prefix+"Smart",smart?1:0);
        PlayerPrefs.SetInt(Prefix+"Hints",hints?1:0);
        PlayerPrefs.SetInt(Prefix+"Toggle",toggleRun?1:0);
        PlayerPrefs.SetInt(Prefix+"Invert",invert?1:0);
        PlayerPrefs.Save();
    }

    // Convert only complete shortcut tokens, never letters in names or user text.
    static readonly Regex shortcut=new Regex(@"(?<![A-Za-z0-9])(Tab|Shift|WASD|[EBJRGMLF])(?![A-Za-z0-9])");
    public string Caption(string text)
    {
        if(string.IsNullOrEmpty(text))return text;
        return shortcut.Replace(text,m=>{
            switch(m.Value)
            {
                case "E":return Name(FarmKey.Interact);
                case "B":return Name(FarmKey.Bag);
                case "R":return Name(FarmKey.Recipe);
                case "J":return Name(FarmKey.Task);
                case "M":return Name(FarmKey.Map);
                case "G":return Name(FarmKey.Layout);
                case "L":return Name(FarmKey.Album);
                case "F":return Name(FarmKey.View);
                case "Shift":return Name(FarmKey.Run);
                case "Tab":return Name(FarmKey.Book);
                case "WASD":return Name(FarmKey.Forward)+Name(FarmKey.Left)+Name(FarmKey.Back)+Name(FarmKey.Right);
                default:return m.Value;
            }
        });
    }
    public static bool CanUseJump(bool enabled,bool priorPrompt,bool facing,bool running,float speed,bool airborne)
        =>enabled && priorPrompt && facing && !running && speed<1.1f && !airborne;
}
