using UnityEngine;
using Role = FarmVillager.Role;

public sealed partial class FarmInterface
{
    FarmVillager[] villagers;
    FarmVillager speaker;
    bool saltClaimed;
    Vector3 previousEyePosition;
    Quaternion previousEyeRotation;
    float previousFov;
    Material contactShade;
    PortraitLens lens;
    readonly System.Collections.Generic.List<Renderer> hiddenChef = new System.Collections.Generic.List<Renderer>();

    void InstallVillagers()
    {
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

    string VillagerHint()
    {
        var walker = player.transform;
        foreach (var villager in villagers)
        {
            if (!villager) continue;
            var delta = villager.transform.position - walker.position;
            if (delta.sqrMagnitude > 2.25f * 2.25f || Vector3.Dot(walker.forward, delta.normalized) < .45f)
                continue;
            if (Physics.Linecast(walker.position + Vector3.up * 1.25f, villager.Face, out var hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.transform != villager.transform)
                continue;
            if (!Input.GetKeyDown(KeyCode.T)) return $"T  和{villager.name}说话";
            Talk(villager);
            break;
        }
        return null;
    }

    void Talk(FarmVillager villager)
    {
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
        Plate(card,"分隔线",Middle,135,64,568,1,Hairline);
        var words=Label(card,Dialogue(role),24,Cream,0,-2,838,82,TextAnchor.MiddleLeft);
        words.lineSpacing=1.15f;

        Action(card,"Esc   结束交谈",-326,-76,186,47,Back,Pine);
        if (role == Role.Merchant)
        {
            Action(card,"看看货物",322,-76,194,52,()=>SelectShopTab(false),Gold);
            if (CanClaimSalt) Action(card,"收下盐 ×1",116,-76,184,52,TakeSalt,Green);
        }
        else
        {
            Action(card,"查看订单",322,-76,194,52,()=>Open("任务"),Gold);
            if (aunt || orders.Completed > 0)
                Action(card,"翻开菜谱",116,-76,184,52,()=>
                {
                    selectedRecipe = aunt ? KitchenOrders.StirFry : KitchenOrders.Soup;
                    Open("菜谱");
                },Green);
        }
    }

    string Dialogue(Role role)
    {
        if (role == Role.Merchant)
        {
            if (CanClaimSalt) return "第一单的铜板还热乎吧？栈桥上的竿借你使。这包盐也拿去。\n差价嘛，记在我的围裙上。";
            if (orders.Completed == 1) return "鱼竿就在栈桥尽头。竿能借，鱼要是也能借，我早发财了。";
            return orders.Completed == 0 ? "米团，锅和盐都带齐了？缺什么就来找我，菜籽也有。"
                : "阿鲤又添了一碗汤！下回你开锅，我拿自家的大碗来。";
        }
        if (role == Role.Aunt)
        {
            if (orders.Completed > 0) return "这萝卜还留着脆劲儿。下回记得，掌勺的也得坐下吃，别让锅比你先歇了。";
            if (orders.Dishes(KitchenOrders.StirFry) > 0) return "闻着就香！快去厨房右边的交付窗敲个铃，趁热上桌。";
            if (orders.CanCook(KitchenOrders.StirFry)) return "锅热了再下菜。瞧着火，标记进了绿格就松一松手。";
            return "米团，先洗三根萝卜，一起切。两份萝卜片配一撮盐，就够炒一盘。\n剩下的留着给阿鲤煮汤。";
        }
        if (orders.Completed == 0) return "这边的木板刚钉牢。你先去忙萝卜婶那一单，等会儿咱们再说鱼汤的事。";
        if (orders.Completed > 1) return "连碗底那片萝卜都鲜得很！下次开锅，记得也给自己留一碗。";
        if (orders.Dishes(KitchenOrders.Soup) > 0) return "汤好了？我这就去厨房右窗等着。听见铃声我就来端。";
        if (orders.CanCook(KitchenOrders.Soup)) return "鱼片、萝卜片，再撒一撮盐。小火慢慢煨，别放大蒜。";
        return "我叫阿鲤，点鱼的时候不用替我为难。去栈桥尽头右键拿竿。\n见到感叹号就点左键收线。汤里别放蒜。";
    }

    bool CanClaimSalt => orders.Completed == 1 && !saltClaimed;

    void TakeSalt()
    {
        if (!CanClaimSalt) return;
        if (!TryAddItem(KitchenOrders.Salt))
        {
            Notice("背包已满，腾出位置再来取盐吧");
            return;
        }
        saltClaimed = true;
        Back();
        Persist();
        Notice("铜扣送了你一包盐 ×1");
    }

    void FrameSpeaker()
    {
        var eyes = player.eyes;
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
        eyes.fieldOfView = 42;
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
        if (!speaker) return;
        if (lens) lens.enabled=false;
        foreach (var part in hiddenChef)
            if (part) part.forceRenderingOff = false;
        hiddenChef.Clear();
        speaker.Listener = player.transform;
        speaker = null;
        var eyes = player.eyes;
        eyes.transform.localPosition = previousEyePosition;
        eyes.transform.localRotation = previousEyeRotation;
        eyes.fieldOfView = previousFov;
        hud.gameObject.SetActive(true);
    }
}
