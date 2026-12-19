using UnityEngine;
using Role = FarmVillager.Role;

public sealed partial class FarmInterface
{
    [SerializeField] FarmVillager[] villagers;
    FarmVillager speaker;
    bool trading;
    Transform Trader=>villagers[1].transform;
    void Trade()
    {
        if(!speaker || speaker.Identity!=Role.Merchant || !Near(Trader,2.6f))return;
        trading=true;SelectShopTab(false);
    }
    bool saltClaimed;
    Vector3 previousEyePosition;
    Quaternion previousEyeRotation;
    float previousFov;
    Material contactShade;
    PortraitLens lens;
    readonly System.Collections.Generic.List<Renderer> hiddenChef = new System.Collections.Generic.List<Renderer>();

    void InstallVillagers()
    {
        if(villagers!=null && villagers.Length==3){
            foreach(var v in villagers)v.Listener=player.transform;
            return;
        }
        contactShade = new Material(Resources.Load<Shader>("Villagers/ContactShade"));
        FarmVillager Place(Role role, float x, float z, float yaw)
        {
            // The meadow and pier are meshes. The active terrain is the distant forest.
            var point = new Vector3(x, role == Role.Fisher ? .325f : -.03f, z);
            if (Physics.Raycast(point + Vector3.up * .55f, Vector3.down, out var hit, 1f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !(hit.collider is CharacterController))
                point.y = hit.point.y;
            var villager = FarmVillager.Spawn(role, point, yaw, player.transform);
            if (villager)
            {
                villager.transform.SetParent(transform, true);
                var shade = GameObject.CreatePrimitive(PrimitiveType.Quad);
                shade.name = "脚下阴影";
                shade.GetComponent<Collider>().enabled = false;
                shade.transform.SetParent(villager.transform, false);
                shade.transform.localPosition = new Vector3(0, .006f, .053f);
                shade.transform.localRotation = Quaternion.Euler(90, 0, 0);
                shade.transform.localScale = new Vector3(1.12f, .78f, 1);
                shade.GetComponent<Renderer>().sharedMaterial = contactShade;
            }
            return villager;
        }
        villagers = new[]
        {
            Place(Role.Aunt, 3.70f, -.46f, 132),
            Place(Role.Merchant, 8f, -1.05f, -118),
            Place(Role.Fisher, -13.43f, .14f, 153)
        };
    }

    RectTransform guide;
    void InitGuide()
    {
        guide=Surface(hud,"委托人",Middle,0,0,37,37,Gold,19,3,2,Pine);
        Heading(guide,"!",27,Pine,0,1,30,32);
        guide.gameObject.SetActive(false);
    }

    void TrackVillager()
    {
        if (!guide) return;
        if (CanApproachBoard && (orders.Chef?!Master && !life.accepted:!orders.Accepted))
        {
            foreach(var person in villagers)
            {
                if (!person || person.Identity!=(orders.Chef?Patron:QuestGiver)) continue;
                Vector3 v=player.eyes.WorldToViewportPoint(person.Face+Vector3.up*.45f);
                if(v.z<=0 || v.z>24 || v.x<.04f || v.x>.96f || v.y<.19f || v.y>.85f) break;
                var rect=hud.rect;
                guide.anchoredPosition=new Vector2((v.x-.5f)*rect.width,(v.y-.5f)*rect.height+5*Mathf.Sin(Time.time*3));
                guide.gameObject.SetActive(true);
                return;
            }
        }
        guide.gameObject.SetActive(false);
    }

    void OfferVillage()
    {
        foreach (var npc in villagers)
        {
            if (!npc) continue;
            var to=npc.transform.position-player.transform.position;
            if(to.sqrMagnitude>5.1f || Vector3.Dot(player.transform.forward,to.normalized)<.36f) continue;
            if(Physics.Linecast(player.transform.position+Vector3.up*1.25f,npc.Face,out var hit,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.transform!=npc.transform) continue;
            Offer(npc.transform.position,"与"+npc.name+"交谈",()=>Talk(npc),-.38f);
        }
    }

    Role QuestGiver => orders.Completed==1 ? Role.Fisher : orders.Completed==2 ? Role.Merchant : Role.Aunt;
    string GiverPlace => QuestGiver==Role.Aunt?"厨房门口左边找萝卜婶":QuestGiver==Role.Fisher?"西边栈桥找阿鲤":"门前货箱旁找铜扣";
    string Invitation => $"去找{orders.Current.Customer}  E 交谈";

    void Talk(FarmVillager villager)
    {
        if(stationHint)stationHint.gameObject.SetActive(false);
        BlockFrame();choices=null;zoomTime=0;
        speaker = villager;
        player.MenusOpen = true;
        player.SetCursor();
        Time.timeScale = 0;
        hud.gameObject.SetActive(false);
        if (toast) toast.gameObject.SetActive(false);
        screen = "村民对话";
        modal = Full(screen, new Color(0,0,0,.015f));
        Fade(modal,Color.clear,new Color(.025f,.062f,.05f,.52f));
        FrameSpeaker();
        var card = Surface(modal, villager.name, new Vector2(.5f,0), 0,152,920,238,Pine,25,15,1.5f);
        var mark = Surface(card, "身份标记", Middle, -395,64,58,58,Cream,29,0,2,Gold);
        var role = villager.Identity;
        ItemIcon(mark, role == Role.Merchant ? 7 : role == Role.Aunt ? 0 : 3,0,0,45);
        bool aunt = role == Role.Aunt;
        string job = role == Role.Merchant ? "杂货商人" : aunt ? "菜园主人" : "湖畔渔夫";
        Heading(card, villager.name,30,Gold,-244,65,214,46,TextAnchor.MiddleLeft);
        float divider = aunt ? -237 : -264;
        Diamond(card, divider,64,6,Hairline);
        Label(card,job,19,Sage,divider+90,64,139,38,TextAnchor.MiddleLeft);
        int sender=(int)role;
        bool ready=Pending(sender);
        Action(card,ready?"送达"+items[life.parcel[sender]]:"随便聊聊",-37,64,148,37,()=>{
            if(ready)Deliver(sender);
            else Chat();
        },ready?Gold:Green);
        conversationHint=Label(card,"空格   显示全文",16,Sage,181,64,273,41);
        Action(card,"重听",372,64,90,37,ReplayVoice,Green).interactable=voiceLevel>0;
        speech=Label(card,"",23,Cream,0,-2,838,82,TextAnchor.MiddleLeft);
        speech.lineSpacing=1.13f;
        Say(Dialogue(role));

        int who=(int)role;
        var gift=Action(card,"送礼  "+life.friends[who],-103,-76,190,47,()=>Gift(role),Green);
        gift.interactable=life.gifted[who]!=life.day;
        Action(card,"Esc   结束交谈",-326,-76,186,47,Back,Pine);
        if(orders.Chef && !Master && role==Patron && !life.accepted)
        {
            Action(card,"接下委托",322,-76,194,52,()=>{
                if(activeCue!=VillageLine.Chapter[life.chapters]){Say(VillageLine.Chapter[life.chapters]);return;}
                if(!CanCommitRequest())return;
                life.accepted=true;Persist();Open("任务");
            },Gold);
            if(role==Role.Merchant)Action(card,"看看货物",116,-76,184,52,Trade,Green);
            return;
        }
        if (!orders.Chef && !orders.Accepted && role==QuestGiver)
        {
            var request=orders.Current;
            UnityEngine.UI.Button next=null;
            next=Action(card,"听听委托",322,-76,194,52,()=>
            {
                if (activeCue!=VillageLine.Request[orders.Completed])
                {
                    Say(VillageLine.Request[orders.Completed]);
                    next.GetComponentInChildren<UnityEngine.UI.Text>().text="接下委托";
                    return;
                }
                if (!speaker || speaker.Identity!=QuestGiver || !CanCommitRequest() || !orders.Accept(request)) return;
                selectedRecipe=request;
                Persist();
                Open("任务");
                Notice(request==KitchenOrders.Custard ? "已学会三道农场料理" : "已解锁  "+request.Name);
            },Gold);
            if (role==Role.Merchant) Action(card,"看看货物",116,-76,184,52,Trade,Green);
            return;
        }
        if (role == Role.Merchant)
        {
            Action(card,"看看货物",322,-76,194,52,Trade,Gold);
            if (AidItem>=0) Action(card,"收下"+items[AidItem]+" ×1",116,-76,184,52,TakeAid,Green);
        }
        else
        {
            Action(card,"查看订单",322,-76,194,52,()=>Open("任务"),Gold);
            if (orders.Unlocked(aunt?KitchenOrders.StirFry:KitchenOrders.Soup))
                Action(card,"翻开菜谱",116,-76,184,52,()=>
                {
                    selectedRecipe = aunt ? KitchenOrders.StirFry : KitchenOrders.Soup;
                    Open("菜谱");
                },Green);
        }
    }

    VillageLine Dialogue(Role role)
    {
        if(Master)return VillageLine.Master[(int)role];
        if(orders.Chef)
            return role==Patron?VillageLine.Chapter[life.chapters]:VillageLine.To(role,Patron);
        if(role==QuestGiver)
        {
            if(!orders.Accepted)return VillageLine.Hello[orders.Completed];
            if(orders.Dishes(orders.Current)>0)return VillageLine.Ready[(int)role];
            return VillageLine.Request[orders.Completed];
        }
        if(role==Role.Merchant)
        {
            if(AidItem==0)return VillageLine.Radish;
            return AidItem==KitchenOrders.Salt?VillageLine.Salt:VillageLine.Shop;
        }
        return VillageLine.To(role,QuestGiver);
    }

    bool CanClaimSalt => orders.Completed == 1 && !saltClaimed;

    // Replace only missing essentials when a player cannot afford them.
    int AidItem
    {
        get
        {
            var recipe=orders.Current;
            if (recipe!=null && orders.Accepted && !recipe.Direct && orders.Dishes(recipe)==0)
            {
                if (counts[0]+orders.Prepared(0)<recipe.Carrots && coins<prices[0]) return 0;
                if (counts[2]==0 && coins<prices[2]) return 2;
            }
            return CanClaimSalt ? KitchenOrders.Salt : -1;
        }
    }

    void TakeAid()
    {
        int id=AidItem;
        if (id<0) return;
        if (!TryAddItem(id))
        {
            Notice("背包已满，腾出位置再来吧");
            return;
        }
        if (id==KitchenOrders.Salt && CanClaimSalt) saltClaimed=true;
        Back();
        Persist();
        Notice("铜扣送了你"+items[id]+" ×1");
    }

    void FrameSpeaker()
    {
        var eyes = player.eyes;
        player.FinishPortrait();
        previousEyePosition = eyes.transform.localPosition;
        previousEyeRotation = eyes.transform.localRotation;
        previousFov = eyes.fieldOfView;
        // Shoot from the side opposite the chef, clear of the third-person character.
        var actor = speaker.transform;
        float side = actor.InverseTransformPoint(player.transform.position).x > 0 ? -1 : 1;
        var face = speaker.Face;
        var camera = face + actor.forward * 1.52f + actor.right * (.54f * side) + Vector3.up * .10f;
        if (KitchenCameraController.Blocked(face + actor.forward * .48f, camera, Physics.DefaultRaycastLayers))
            return;
        eyes.transform.SetPositionAndRotation(camera, Quaternion.LookRotation(face - Vector3.up * .255f - camera));
        portraitPosition=eyes.transform.localPosition;
        portraitRotation=eyes.transform.localRotation;
        portraitZoom=42;framed=true;
        eyes.transform.SetLocalPositionAndRotation(previousEyePosition,previousEyeRotation);
        if (!lens) lens = eyes.gameObject.AddComponent<PortraitLens>();
        lens.enabled=true;
        speaker.Listener = eyes.transform;
        if (!player.chef) return;
        foreach (var part in player.chef.GetComponentsInChildren<Renderer>())
        {
            if (part.forceRenderingOff) continue;
            part.forceRenderingOff = true;
            hiddenChef.Add(part);
        }
    }

    void LeaveConversation()
    {
        StopVoice();
        if (!speaker) return;
        speaker.Speaking=false;
        if(framed)player.ReturnFromPortrait(previousEyePosition,previousEyeRotation,previousFov);
        framed=false;
        if (lens) lens.enabled=false;
        foreach (var part in hiddenChef)
            if (part) part.forceRenderingOff = false;
        hiddenChef.Clear();
        speaker.Listener = player.transform;
        speaker = null;
        hud.gameObject.SetActive(true);
    }
}
