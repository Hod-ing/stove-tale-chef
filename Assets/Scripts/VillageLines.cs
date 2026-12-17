using System.Collections.Generic;
using UnityEngine;
using Role = FarmVillager.Role;

// The caption and the recording travel together. Never key audio by a translated
// string, the player's current key bindings, or position in the villagers array.
internal sealed class VillageLine
{
    internal readonly Role Actor;
    internal readonly string Words, Path;
    internal AudioClip Clip => Resources.Load<AudioClip>(Path);

    internal static readonly List<VillageLine> All = new List<VillageLine>();
    VillageLine(Role actor, string cue, string words)
    {
        Actor = actor;
        Words = words;
        Path = "Voices/" + actor + "_" + cue;
        All.Add(this);
    }

    internal static readonly VillageLine[] Hello = {
        new VillageLine(Role.Aunt, "Welcome", "米团，来。你外婆把钥匙留给你了。\n好久没闻着这灶上的菜香了，给婶炒个菜呗？"),
        new VillageLine(Role.Fisher, "Welcome", "听说你切的萝卜片，薄得能透光。\n晚上我来钓鱼，你来做菜，怎么样？"),
        new VillageLine(Role.Merchant, "Welcome", "鱼汤一碗都没剩！我闺女也馋了，你猜她想吃啥？"),
        new VillageLine(Role.Aunt, "Trial", "第一回，你给婶炒了盘萝卜。\n这回啊，咱试试长桌宴上的那道大菜。")
    };
    internal static readonly VillageLine[] Request = {
        new VillageLine(Role.Aunt, "Radish", "炒个萝卜吧。洗三根，搁砧板上切薄片。\n下锅用两份萝卜片，撒一撮盐，就行了。"),
        new VillageLine(Role.Fisher, "Soup", "想喝碗清汤鱼。鱼片、萝卜片各一份，放点盐。\n哎，别放蒜啊！"),
        new VillageLine(Role.Merchant, "Custard", "她想吃鲜奶蒸蛋。去东边喂鸡，捡个蛋。\n再去西边喂牛，挤点奶。蛋和奶直接下锅就行。"),
        new VillageLine(Role.Aunt, "Stew", "南边小路上有蘑菇，采点儿回来。\n再弄块深林里的野猪肉，一块儿炖，香着呢。")
    };
    internal static readonly VillageLine[] Chapter = {
        new VillageLine(Role.Aunt, "Bistro", "后院那几张桌子，也该坐人了。\n先给头一位客人上菜。等人吃完了，你再收桌啊。"),
        new VillageLine(Role.Merchant, "Tools", "工坊里有几样好东西，挑一样升个级吧。\n再拿三回四星好评，咱这小店就有名气了。"),
        new VillageLine(Role.Fisher, "Signature", "我以前就会煮个鱼。你多试试，做三道新菜。\n哪道最拿手，就拿哪道当招牌。"),
        new VillageLine(Role.Fisher, "Festival", "村里办比赛呢，钓鱼、做菜都行。\n挑一场试试呗，我等着看你的奖章啊！"),
        new VillageLine(Role.Merchant, "Critic", "白露要来尝你的招牌菜。她写食评可挑了。\n要是能给四颗星，那就真不错了。"),
        new VillageLine(Role.Aunt, "Banquet", "还记得那盘萝卜吗？今晚再炒一盘，蒸碗蛋。\n加上你那道招牌菜，咱就开席。")
    };

    // These arrays follow FarmVillager.Role, including the seated actors.
    internal static readonly VillageLine[] Ready = {
        new VillageLine(Role.Aunt, "Ready", "哎哟，真香！从厨房右边的窗口递给我吧。"),
        new VillageLine(Role.Fisher, "Ready", "鱼汤好了？我去厨房右边的窗口等你！"),
        new VillageLine(Role.Merchant, "Ready", "快，趁热从厨房右边的窗口递给我，别凉了。")
    };
    internal static readonly VillageLine[] Master = {
        new VillageLine(Role.Aunt, "Master", "坐下吃吧，大厨。今儿可别又站在灶边吃了。"),
        new VillageLine(Role.Fisher, "Master", "那碗鱼汤，我连汤底都喝了。改天来湖边坐坐啊。"),
        new VillageLine(Role.Merchant, "Master", "哟，大厨来啦！下回我还点你那道山菌炖肉。")
    };
    internal static readonly VillageLine[] Feast = {
        new VillageLine(Role.Fisher, "Toast", "你头一回给我煮鱼，我端着碗，早早就在码头等着了。"),
        new VillageLine(Role.Merchant, "Toast", "打那以后啊，我每回赶集都急着往回走。就怕错过你家这顿饭。"),
        new VillageLine(Role.Aunt, "Toast", "米团，别忙了。来，坐婶这儿。\n这把椅子，一直给你留着呢。")
    };
    internal static readonly VillageLine[] Orders = {
        new VillageLine(Role.Sage, "Qinghe", "我不赶时间。麻烦少放点油啊。"),
        new VillageLine(Role.Honey, "Xiaotang", "想吃点甜的。能先给我做吗？"),
        new VillageLine(Role.Sage, "Chunmiao", "忙了一上午，饿坏了。给我来两份！"),
        new VillageLine(Role.Honey, "Aqing", "我还得赶车呢，能快点儿吗？"),
        new VillageLine(Role.Sage, "Zisu", "头一回来，想尝尝你们这儿的家常菜。"),
        new VillageLine(Role.Honey, "Bailu", "听说这是你们家的招牌？好，我尝尝。")
    };
    internal static readonly VillageLine Recommendation = new VillageLine(Role.Honey, "Recommend", "今天推荐哪道呀？给我来一份吧。");
    internal static readonly VillageLine Snow = new VillageLine(Role.Aunt, "Snow", "雪看着厚，底下的土还干着呢。记着浇水啊。");
    internal static readonly VillageLine Rain = new VillageLine(Role.Aunt, "Rain", "听听，这雨下得正好。今儿不用浇菜了。");
    internal static readonly VillageLine Compost = new VillageLine(Role.Aunt, "Compost", "菜做坏了？别扔，留着堆肥，种菜用得上。");
    internal static readonly VillageLine Night = new VillageLine(Role.Fisher, "Night", "盯着点浮漂。这会儿啊，鲶鱼最爱咬钩了。");
    internal static readonly VillageLine Rainbow = new VillageLine(Role.Fisher, "Rainbow", "等雨停了再来吧。上回出彩虹，我还钓了条金色的鱼呢。");
    internal static readonly VillageLine Market = new VillageLine(Role.Merchant, "Market", "夜市正热闹呢。煎个蛋带过去吧，摊主还没吃晚饭呢。");
    internal static readonly VillageLine Offer = new VillageLine(Role.Merchant, "Offer", "晚上六点，去餐厅南边逛逛吧。夜市天天都有便宜货。");
    internal static readonly VillageLine Radish = new VillageLine(Role.Merchant, "Radish", "这根萝卜你先拿着。别耽误了手头这单。");
    internal static readonly VillageLine Salt = new VillageLine(Role.Merchant, "Salt", "这包盐送你。钱留着买种子吧。");
    internal static readonly VillageLine Shop = new VillageLine(Role.Merchant, "Shop", "缺盐了？我这儿还有种子和饲料，看看？");

    static readonly VillageLine[,] Directions = {
        { null, new VillageLine(Role.Aunt, "Pier", "阿鲤在西边栈桥等你呢，去问问他想吃啥。"),
          new VillageLine(Role.Aunt, "Shop", "瞧见厨房门口那堆货箱了吗？铜扣就在那儿。") },
        { new VillageLine(Role.Fisher, "Garden", "萝卜婶正找你呢。回厨房看看，门口左边。"), null,
          new VillageLine(Role.Fisher, "Shop", "铜扣还在厨房门前呢，就在货箱旁边。") },
        { new VillageLine(Role.Merchant, "Garden", "米团，萝卜婶找你。就在厨房门口左边。"),
          new VillageLine(Role.Merchant, "Pier", "去西边栈桥找阿鲤吧，他刚收了竿。"), null }
    };
    internal static VillageLine To(Role speaker, Role target) => Directions[(int)speaker, (int)target];
}
