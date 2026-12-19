using UnityEngine;
using UnityEngine.UI;
using RecipeInfo = KitchenOrders.Recipe;

public sealed partial class FarmInterface
{
    KitchenOrders orders;
    RecipeInfo selectedRecipe;
    Transform kitchen, cookpot, counter;
    StoveRound stoveRound;
    RectTransform heatMarker, greenProgress;
    Text heatStatus, heatClock, heatControls;
    AudioClip bell;

    void LocateKitchen()
    {
        kitchen = GameObject.Find("Farmhouse interior")?.transform;
        cookpot = GameObject.Find("Cast iron cookpot")?.transform;
        counter = GameObject.Find("Order handover counter")?.transform;
        if (!kitchen || !cookpot || !counter)
            Debug.LogError("HarvestFarm 缺少厨房、灶台或交付窗，请检查场景中的交互位置。");

        const int rate = 22050;
        var samples = new float[rate];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            float angle = 2 * Mathf.PI * 880 * t;
            samples[i] = (.34f * Mathf.Sin(angle) + .12f * Mathf.Sin(2.42f * angle)) * Mathf.Exp(-6 * t);
        }
        bell = AudioClip.Create("交付窗铜铃", samples.Length, 1, rate, false);
        bell.SetData(samples, 0);
    }

    bool At(Transform station)
    {
        if (!player.IsWalking || !kitchen || !station) return false;
        Vector3 position = player.transform.position;
        // The interior is scaled to fit the farmhouse. Exclude the far side of both walls.
        Vector3 local = kitchen.InverseTransformPoint(position);
        if (Mathf.Abs(local.x) > 4.2f || Mathf.Abs(local.z) > 3.7f || Mathf.Abs(local.y) > .8f)
            return false;
        return Vector3.ProjectOnPlane(position - station.position, Vector3.up).sqrMagnitude <= 1.65f * 1.65f;
    }

    void UpdateKitchenHint()
    {
        if (At(counter)) Offer(counter.position,"交付窗  查看订单",()=>Open("任务"));
        if (At(cookpot)) Offer(cookpot.position,"灶台  翻开菜谱",()=>Open("菜谱"));
        if (NearBench()) Offer(restBench.position,"长凳  休息 4 秒",()=>BeginRest(false),-.26f);
        if (NearBin()) Offer(bin.position,"厨余桶  处理食材",OpenBin,-.17f);
        if (player.door && Vector3.Distance(player.transform.position,player.door.transform.position)<2.5f)
            Offer(player.door.transform.position,"开关门",player.door.Toggle,.2f);
        OfferVillage();
        OfferPasture();
    }

    string OrderHint()
    {
        var recipe = orders.Current;
        if (recipe == null) return AfterHint();
        if (!orders.Accepted) return Invitation;
        if (orders.Dishes(recipe) > 0) return "去右窗交付  E";
        if (orders.CanCook(recipe)) return "去灶台开锅  E";
        if (recipe==KitchenOrders.Custard) return counts[KitchenOrders.Egg]==0?"东边鸡舍  取蛋":"西边草场  挤奶";
        if (recipe==KitchenOrders.Stew) return orders.Available(KitchenOrders.Mushroom)==0?"南路古书  入林采菇":"深林  寻找野猪";
        int ingredient = orders.Prepared(KitchenOrders.Carrot) < recipe.Carrots ? KitchenOrders.Carrot :
            orders.Prepared(KitchenOrders.Fish) < recipe.FishFillets ? KitchenOrders.Fish : KitchenOrders.Salt;
        if (ingredient == KitchenOrders.Salt) return AidItem==ingredient ? "找铜扣领盐  E" : "找铜扣买盐  E";
        if (WashedCount(ingredient) > 0) return $"砧板切{items[ingredient]}  E";
        if (counts[ingredient] > 0) return $"水槽洗{items[ingredient]}  E";
        if (ingredient==AidItem) return "到屋前找铜扣  E";
        return ingredient == KitchenOrders.Fish ? "去栈桥钓鱼  E" : "去菜地采萝卜  E";
    }

    void Recipe(RectTransform card)
    {
        if(cookPage>0){ Specials(card); return; }
        CookbookNav(card);
        var recipe = selectedRecipe;
        void Tab(RecipeInfo entry,int index)
        {
            bool known=orders.Unlocked(entry);
            Action(card,known?entry.Name:"尚未学习",-218,163-index*52,184,44,()=>
            {
                selectedRecipe=entry;
                Open("菜谱");
            }, entry==recipe && known?Amber:(Color?)null).interactable=known;
        }
        Tab(KitchenOrders.StirFry,0);
        Tab(KitchenOrders.Soup,1);
        Tab(KitchenOrders.FriedEgg,2);
        Tab(KitchenOrders.Custard,3);
        Tab(KitchenOrders.PumpkinSoup,4);
        Tab(KitchenOrders.Stew,5);
        if(!orders.Unlocked(recipe))
        {
            Icon(card,"Cookbook",100,73,102);
            Heading(card,"等待师傅传授",25,Ink,100,-13,390,44);
            Label(card,Controls.Caption(GiverPlace+"\n靠近按 E 交谈，接下委托后解锁"),19,Wood,100,-87,406,78);
            return;
        }
        Label(card,recipe.Direct?"直接下锅  留意火候":"水槽清洗 → 砧板切配",16,Wood,-218,-155,200,50);

        var sheet = Surface(card, "配方", Middle, 105, 0, 416, 384, Light, 18);
        ItemIcon(sheet, recipe.Dish(1), -113, 143, 62);
        Label(sheet, recipe.Name, 30, Ink, 30, 142, 248, 50).fontStyle = FontStyle.Bold;
        void Ingredient(string name, string icon, int have, int need, float y)
        {
            Icon(sheet,icon,-149,y,35);
            Label(sheet, name, 21, Ink, -29, y, 176, 34, TextAnchor.MiddleLeft);
            Label(sheet, $"{have} / {need}", 21, have >= need ? Green : Amber, 110, y, 112, 34);
        }
        if (recipe.Direct)
        {
            void Whole(int id, float y) => Ingredient(items[id], iconNames[id], orders.Available(id), 1, y);
            Whole(recipe.First, 76);
            Whole(recipe.Second, 36);
        }
        else
        {
            Ingredient("萝卜片", "CarrotCuts", orders.Prepared(KitchenOrders.Carrot), recipe.Carrots, 76);
            if (recipe.FishFillets > 0)
                Ingredient("湖鱼片", "Fillets", orders.Prepared(KitchenOrders.Fish), recipe.FishFillets, 36);
            Ingredient("盐", "SaltJar", counts[KitchenOrders.Salt], 1, recipe.FishFillets > 0 ? -4 : 36);
        }

        bool ready = orders.CanCook(recipe);
        bool near = At(cookpot);
        string advice = ready ? "按住左键或空格升温，松开降温。\n保持在绿区，听到提示后出锅。"
            : recipe == KitchenOrders.Stew ? "南路古书进入林谷，采菇、修桥找野猪。\n按住右键瞄准，左键发射果核弹。"
            : recipe == KitchenOrders.FriedEgg ? "东边鸡舍按 E 喂鸡，到草窝收蛋。\n盐可在杂货店购买。"
            : recipe == KitchenOrders.Custard ? "按 E 喂鸡和奶牛，等它们吃饱。\n到鸡窝收蛋，在奶牛身侧挤奶。"
            : recipe == KitchenOrders.PumpkinSoup ? "菜地收南瓜，西边草场按 E 喂牛。\n待奶牛准备好，在它身侧按 E 挤奶。"
            : recipe.FishFillets > 0 ? "湖畔栈桥按 E 钓鱼，或到商店买鱼。\n食材切到普通及以上即可使用。"
            : "菜地按 E 采摘，或找铜扣买食材。\n建议先洗三根萝卜，再一批切好。";
        Label(sheet, Controls.Caption(advice), 17, Ink, 0, -68, 390, 70);
        Action(sheet, !ready ? "还需备料" : near ? "开锅" : "请到厨房后方的灶台", 0, -140, 296, 51,
            StartCooking, Green).interactable = ready && near;
    }

    void StartCooking()
    {
        if (stoveRound != null || !At(cookpot) || !orders.CanCook(selectedRecipe)) return;
        stoveRound = new StoveRound(selectedRecipe);
        Remove(ref modal);
        modal = Full("灶台", new Color(.10f,.06f,.02f,.18f));
        var panel = Frame(modal, "火候", new Vector2(.5f,.5f), 0, -80, 566, 330);
        Icon(panel,"Flame",-122,117,42);
        Label(panel, selectedRecipe.Name, 28, Ink, 0, 117, 320, 42).fontStyle = FontStyle.Bold;
        heatStatus = Label(panel, "", 20, Ink, -110, 67, 248, 36);
        heatClock = Label(panel, "", 20, Ink, 117, 67, 213, 36);
        var track = Plate(panel, "火候刻度", new Vector2(.5f,.5f), 0, 23, 440, 28, Amber);
        Plate(track, "适宜火候", new Vector2(0,.5f), 220 * (StoveRound.Low + StoveRound.High), 0,
            440 * (StoveRound.High - StoveRound.Low), 28, Green);
        heatMarker = Plate(track, "当前火候", new Vector2(0,.5f), 0, 0, 8, 44, Ink);
        var progress = Plate(panel, "绿区累计", new Vector2(.5f,.5f), 0, -20, 440, 8, Light);
        greenProgress = Plate(progress, "有效时间", new Vector2(0,.5f), 0, 0, 0, 8, Green);
        greenProgress.pivot = new Vector2(0,.5f);
        heatControls = Label(panel, "", 20, Ink, 0, -72, 504, 66);
        Label(panel, "Esc 取消并保留食材", 16, Wood, 0, -123, 406, 26);
        ServePreview(modal,System.Array.IndexOf(classics,selectedRecipe),false);
        DisplayHeat();
    }

    void DisplayHeat()
    {
        var round = stoveRound;
        heatMarker.anchoredPosition = new Vector2(440 * round.Heat, 0);
        greenProgress.sizeDelta = new Vector2(440 * round.GreenTime / round.Duration, 8);
        heatStatus.text = round.Ready ? "现在出锅！" : round.InZone ? "火候正好" :
            round.Heat < StoveRound.Low ? "偏凉  加火" : "过热  松开";
        heatStatus.color = round.InZone || round.Ready ? Green : Amber;
        float left = round.Duration - round.Elapsed + (round.Ready ? StoveRound.ServeSeconds : 0);
        heatClock.text = $"剩余 {left:0.0} 秒";
        heatControls.text = round.Ready ? "单击左键或按空格出锅" :
            $"按住左键或空格升温，松开降温\n绿区累计 {round.GreenTime:0.0} 秒";
    }

    void UpdateCooking()
    {
        if (FarmControls.Cancel)
        {
            stoveRound = null;
            Back();
            return;
        }
        var round = stoveRound;
        Taste(round.Elapsed/round.Duration,round.Heat);
        round.Season(Flavoured);
        bool ready = round.Ready;
        bool inZone = round.InZone;
        bool serve = ready && (Input.GetMouseButtonDown(0) && !OverFlavour || Controls.Activated);
        if (!serve)
        {
            round.Advance(Time.unscaledDeltaTime, Input.GetMouseButton(0) && !OverFlavour || Controls.HeldAction);
            if (!ready && round.Ready) feedback.PlayOneShot(bell, soundVolume * .65f);
            else if (inZone != round.InZone) feedback.PlayOneShot(feedback.clip, soundVolume);
            DisplayHeat();
            if (!round.Expired) return;
        }
        stoveRound = null;
        var result = orders.Finish(round, capacity, out int score, out int grade);
        Back();
        if (result == KitchenOrders.Result.Success)
        {
            if(round.Recipe.Direct)
            {
                int a=round.Recipe.First,b=round.Recipe.Second;
                ConsumeWashed(a,Mathf.Max(0,washed[a]-counts[a]));
                ConsumeWashed(b,Mathf.Max(0,washed[b]-counts[b]));
            }
            Practice(0);Persist();
            Notice($"{round.Recipe.Name} ×1  {QualityName((ChopQuality)grade)}  {score} 分");
            return;
        }
        string reason = result == KitchenOrders.Result.Full ? "背包已满，请先腾出一格" :
            result == KitchenOrders.Result.TooLate ? "没及时出锅，听到铃声后再点一次" :
            result == KitchenOrders.Result.PoorHeat ? $"绿区停留太短（{score} 分），再试一次" : "食材不足";
        Open("菜谱");
        Notice(reason + "，未扣料");
    }

    static string CutNameForOrder(int id)=>id==3?"鱼片":"萝卜片";
    void Tasks(RectTransform card)
    {
        StoryTabs(card,false);
        var recipe = orders.Current;
        if(orders.Chef){AfterStory(card);return;}
        if(!orders.Accepted){Meet(card,QuestGiver);return;}
        bool near=At(counter);
        var ticket=Surface(card,"订单",Middle,0,65,688,143,Light,18);
        Model(ticket,PlateName(System.Array.IndexOf(classics,recipe)),-247,0,156);
        Heading(ticket,recipe.Customer+"想吃"+recipe.Name,25,Ink,77,38,492,47);
        Label(ticket,$"做好一份，送到厨房右边的交付窗。",18,Wood,77,0,455,34);
        Label(ticket,$"报酬从 {recipe.Coins} 金币起，另加 {recipe.Experience} 积分",17,Green,77,-36,459,34);
        if(orders.Dishes(recipe)==0)
        {
            int a=recipe.Direct?recipe.First:recipe==KitchenOrders.StirFry?0:3;
            int b=recipe.Direct?recipe.Second:recipe==KitchenOrders.StirFry?2:0;
            void Part(int id,float x)
            {
                if(id==21 || id==22)Model(card,id==21?"NestEgg":"FreshMilk",x,-50,67);
                else ItemIcon(card,id,x,-50,62);
                bool cut=!recipe.Direct && id!=2;
                int have=cut?orders.Prepared(id):orders.Available(id);
                int need=id==0?recipe.Carrots:1;
                Label(card,(cut?CutNameForOrder(id):items[id])+" "+have+"/"+need,17,have>=need?Green:Amber,x+89,-50,123,42);
            }
            Part(a,-295);Part(b,-80);
            if(!recipe.Direct && b!=2)Part(2,138);
            Label(card,Controls.Caption(OrderHint()),18,Ink,-135,-134,374,52);
            Action(card,"查看菜谱",155,-134,211,48,()=>{selectedRecipe=recipe;Open("菜谱");},Green);
            Journey(card);return;
        }
        Label(card,near?"选好要交的这份菜，再敲铃。":Controls.Caption("菜做好了。到厨房右窗按 E 交菜。"),20,Ink,0,-49,655,48);
        for (int i = 1; i <= 3; i++)
        {
            int grade = i;
            string quality = QualityName((ChopQuality)grade);
            int count = counts[recipe.Dish(grade)];
            Action(card, $"{quality} ×{count}", (grade - 2) * 179, -132, 158, 46, () =>
                Confirm($"交付{quality}{recipe.Name} ×1？\n获得 {recipe.Reward(grade)} 金币和 {recipe.Experience} 积分", () =>
                {
                    if (!At(counter) || !orders.TryDeliver(recipe, grade, out int payment)) { Back(); return; }
                    coins += payment;
                    EnsureTools();
                    selectedRecipe = orders.Current ?? recipe;
                    Persist();
                    feedback.PlayOneShot(bell, soundVolume);
                    Open("任务");
                    Notice($"已升到 {Level} 级。打开等级奖励领取金币。");
                }), Green).interactable = near && count > 0;
            Label(card, $"{recipe.Reward(grade)} 金币", 17, Wood, (grade - 2) * 179, -176, 162, 30);
        }
    }

    void Ceremony(RectTransform card)
    {
        Icon(card,"MasterChef",0,118,159);
        Heading(card,"长桌掌勺人  米团大厨",32,Ink,0,5,640,51);
        Label(card,"“掌勺的也得坐下吃。来，这一碗给你留着呢。”\n—— 萝卜婶",20,Wood,0,-71,620,82);
        Action(card,"继续自由烹饪",0,-165,239,51,Back,Green);
        Label(card,"十章完结  金厨帽已授予  村庄继续开放",16,Wood,0,-221,590,30);
    }
}
