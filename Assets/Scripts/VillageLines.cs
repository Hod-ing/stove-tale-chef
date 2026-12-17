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
        new VillageLine(Role.Aunt, "Welcome", "米团，认得这把钥匙吗？你外婆让我交给你的。\n这厨房好久没开火了，今天给婶做道菜吧？"),
        new VillageLine(Role.Fisher, "Welcome", "米团！听萝卜婶说，你切的萝卜片，薄得能透光。\n今晚我出鱼，你掌勺，怎么样？"),
        new VillageLine(Role.Merchant, "Welcome", "鱼汤卖光啦！我家小丫头也想点道菜，你猜她想吃什么？"),
        new VillageLine(Role.Aunt, "Trial", "还记得第一天那盘萝卜吗？\n这回咱们试道大菜，长桌宴上要用的。")
    };
    internal static readonly VillageLine[] Request = {
        new VillageLine(Role.Aunt, "Radish", "就炒个萝卜吧。先洗三根萝卜，再到砧板上切片。\n两份萝卜片，一撮盐，别炒老了。"),
        new VillageLine(Role.Fisher, "Soup", "给我煮碗清汤鱼吧。鱼片、萝卜片各一份，再添点盐。\n对了，可别放蒜啊！"),
        new VillageLine(Role.Merchant, "Custard", "她想吃鲜奶蒸蛋。去东边喂鸡捡个蛋，西边草场喂牛挤点奶。\n这两样直接下锅就行。"),
        new VillageLine(Role.Aunt, "Stew", "沿南边小径采些蘑菇，再去深林带点野猪肉回来。\n炖上一锅，隔壁都能闻见香。")
    };
    internal static readonly VillageLine[] Chapter = {
        new VillageLine(Role.Aunt, "Bistro", "后院那几张桌子，该开张啦。给第一位客人端道菜，等他吃完再收桌。"),
        new VillageLine(Role.Merchant, "Tools", "工坊里给你留了几样好工具。挑一样升个级，再攒三次四星好评。"),
        new VillageLine(Role.Fisher, "Signature", "我从前也只会煮鱼。试出三道新菜，把最拿手的一道挂到招牌上吧。"),
        new VillageLine(Role.Fisher, "Festival", "庆典开始啦！钓鱼、做菜，都能比赛。挑一场试试，赢枚奖章回来！"),
        new VillageLine(Role.Merchant, "Critic", "食评人白露要来尝你的招牌菜。她嘴可刁，拿到四星就很了不起了。"),
        new VillageLine(Role.Aunt, "Banquet", "还记得那盘萝卜吗？炒盘萝卜，蒸碗蛋，再加一道招牌菜。今晚你来掌勺。")
    };

    // These arrays follow FarmVillager.Role, including the seated actors.
    internal static readonly VillageLine[] Ready = {
        new VillageLine(Role.Aunt, "Ready", "我都闻见香味儿了！快端到厨房右边的交付窗来，趁热吃。"),
        new VillageLine(Role.Fisher, "Ready", "汤好了？我这就去厨房右边的交付窗等你！"),
        new VillageLine(Role.Merchant, "Ready", "蒸蛋可别放凉了。端到厨房右边的交付窗，我这就来。")
    };
    internal static readonly VillageLine[] Master = {
        new VillageLine(Role.Aunt, "Master", "大厨，给你留了张椅子。今天不用站在灶边吃了！"),
        new VillageLine(Role.Fisher, "Master", "连汤底我都没剩。米团大厨，下回再来湖边坐坐。"),
        new VillageLine(Role.Merchant, "Master", "大厨来了！下回宴席，我还要点那道山菌炖肉。")
    };
    internal static readonly VillageLine[] Feast = {
        new VillageLine(Role.Fisher, "Toast", "第一碗清汤鱼，是我在码头等来的。"),
        new VillageLine(Role.Merchant, "Toast", "后来每次赶集，我都想早点回村，等你开门。"),
        new VillageLine(Role.Aunt, "Toast", "米团大厨，别忙了。桌上这把椅子，是给你留的。")
    };
    internal static readonly VillageLine[] Orders = {
        new VillageLine(Role.Sage, "Qinghe", "我歇会儿再走。少放点油吧。"),
        new VillageLine(Role.Honey, "Xiaotang", "我想尝个甜的，能快一点吗？"),
        new VillageLine(Role.Sage, "Chunmiao", "今天干活多，给我来两份。"),
        new VillageLine(Role.Honey, "Aqing", "我还得赶车，能快点上吗？"),
        new VillageLine(Role.Sage, "Zisu", "想尝尝你家的地方菜。"),
        new VillageLine(Role.Honey, "Bailu", "听说这是你店里的招牌，我来尝尝。")
    };
    internal static readonly VillageLine Recommendation = new VillageLine(Role.Honey, "Recommend", "来一份今天的推荐吧。");
    internal static readonly VillageLine Snow = new VillageLine(Role.Aunt, "Snow", "冬天的雪浇不透土，记得给菜地浇水。");
    internal static readonly VillageLine Rain = new VillageLine(Role.Aunt, "Rain", "听这雨声，菜园今天省了浇水的工夫。");
    internal static readonly VillageLine Compost = new VillageLine(Role.Aunt, "Compost", "菜做坏了别急着扔。堆成肥，明天的菜就长得好。");
    internal static readonly VillageLine Night = new VillageLine(Role.Fisher, "Night", "夜深了，鱼漂要盯紧。鲶鱼这会儿最活跃。");
    internal static readonly VillageLine Rainbow = new VillageLine(Role.Fisher, "Rainbow", "下过雨再来栈桥吧。金色的鱼有时会跟着彩虹一起出现。");
    internal static readonly VillageLine Market = new VillageLine(Role.Merchant, "Market", "夜市正热闹。煎个蛋去吧，摊主还没吃晚饭。");
    internal static readonly VillageLine Offer = new VillageLine(Role.Merchant, "Offer", "晚上六点来餐厅南边看看，夜市的特价每天都不一样。");
    internal static readonly VillageLine Radish = new VillageLine(Role.Merchant, "Radish", "手头紧吧？这根萝卜你拿去，先把手头这单做好。");
    internal static readonly VillageLine Salt = new VillageLine(Role.Merchant, "Salt", "这包盐送你，省下钱买点种子吧。");
    internal static readonly VillageLine Shop = new VillageLine(Role.Merchant, "Shop", "缺种子、盐或饲料，都可以来我的铺子看看。");

    static readonly VillageLine[,] Directions = {
        { null, new VillageLine(Role.Aunt, "Pier", "阿鲤在西边栈桥等你，去问问他今天想吃什么。"),
          new VillageLine(Role.Aunt, "Shop", "看见厨房门前的货箱了吗？铜扣在那儿等你呢。") },
        { new VillageLine(Role.Fisher, "Garden", "萝卜婶找你呢。回厨房看看，就在门口左边。"), null,
          new VillageLine(Role.Fisher, "Shop", "铜扣在厨房门前的货箱旁，快去吧。") },
        { new VillageLine(Role.Merchant, "Garden", "米团，萝卜婶在厨房门口左边等你呢。"),
          new VillageLine(Role.Merchant, "Pier", "去西边栈桥找阿鲤吧，他刚收了竿。"), null }
    };
    internal static VillageLine To(Role speaker, Role target) => Directions[(int)speaker, (int)target];
}
