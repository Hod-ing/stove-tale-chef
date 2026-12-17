using System;
using static KitchenOrders;

// These checks use isolated arrays and never read or write the player's save.
public static class KitchenOrderChecks
{
    static void Check(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }

    static StoveRound Cook(Recipe recipe, float controlledSeconds = 10, float step = 1f / 60)
    {
        var round = new StoveRound(recipe);
        while (!round.Ready)
            round.Advance(step, round.Elapsed < controlledSeconds && round.Heat < .55f);
        return round;
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Kitchen Story/Check kitchen orders")]
#endif
    public static void Run()
    {
        var stock = new int[ItemCount];
        var cuts = new int[ItemCount, 4];
        var orders = new KitchenOrders(stock, cuts, 0, true);
        stock[Carrot] = 4;
        stock[Salt] = 2;
        cuts[Carrot, 0] = 2;
        cuts[Fish, 3] = 1;
        Check(!orders.CanCook(StirFry), "Raw or damaged carrots counted as cuts");
        cuts[Carrot, 1] = 1;
        cuts[Carrot, 3] = 2;
        Check(orders.CanCook(StirFry) && !orders.CanCook(Soup), "Wrong unlock conditions");
        Check(orders.Finish(Cook(Soup), 8, out _, out _) == Result.Missing, "Cooked locked soup");

        var cold = Cook(StirFry, 0);
        var hot = new StoveRound(StirFry);
        hot.Advance(hot.Duration, true);
        Check(orders.Finish(cold, 8, out _, out _) == Result.PoorHeat, "Cold pan passed");
        Check(orders.Finish(hot, 8, out _, out _) == Result.PoorHeat, "Overheating passed");
        var late = Cook(StirFry);
        late.Advance(StoveRound.ServeSeconds, false);
        Check(orders.Finish(late, 8, out _, out _) == Result.TooLate, "Late serving passed");
        var interrupted = new StoveRound(StirFry);
        interrupted.Advance(2, true);
        Check(orders.Finish(interrupted, 8, out _, out _) != Result.Success, "Served before ready");
        Check(stock[Salt] == 2 && cuts[Carrot, 3] == 2 && orders.Dishes(StirFry) == 0,
            "Lost ingredients before a successful finish");

        var good = Cook(StirFry);
        Check(orders.Finish(good, 8, out int score, out int grade) == Result.Success &&
            grade == 3 && score >= 85 && score <= 100, "Expected a perfect dish");
        Check(stock[Salt] == 1 && stock[Carrot] == 4 && cuts[Carrot, 1] == 1 &&
            cuts[Carrot, 3] == 0 && cuts[Carrot, 0] == 2, "Consumed the wrong cut stack");
        cuts[Carrot, 1]++;
        Check(orders.Finish(good, 8, out _, out _) != Result.Success &&
            stock[Salt] == 1 && cuts[Carrot, 1] == 2, "Settled twice");
        cuts[Carrot, 1]--;
        Check(!orders.TryDeliver(StirFry, 1, out _) && !orders.TryDeliver(Soup, 3, out _), "Wrong delivery accepted");
        Check(orders.TryDeliver(StirFry, grade, out int coins) && coins == 40 &&
            orders.Experience == 100 && orders.Current == Soup, "First reward mismatch");
        stock[StirFry.Dish(grade)]++;
        Check(!orders.TryDeliver(StirFry, grade, out _) && stock[StirFry.Dish(grade)] == 1, "Duplicate first reward");

        // Reload the completed count as the UI does for an old Delivered=1 save.
        orders = new KitchenOrders(stock, cuts, orders.Completed);
        Check(!orders.CanCook(Soup) && orders.Accept(Soup) && orders.CanCook(Soup), "Second dialogue gate");
        Check(orders.Finish(Cook(Soup), 8, out _, out grade) == Result.Success &&
            stock[Salt] == 0 && cuts[Fish, 3] == 0 && cuts[Carrot, 1] == 0, "Wrong soup exchange");
        Check(orders.TryDeliver(Soup, grade, out coins) && coins == Soup.Reward(grade) &&
            orders.Experience == 220 && orders.Current == Custard && !orders.Accepted, "Second reward mismatch");
        orders = new KitchenOrders(stock, cuts, orders.Completed);
        Check(!orders.TryDeliver(Soup, grade, out _) && orders.Experience == 220, "Duplicate second reward");

        stock = new int[ItemCount];
        cuts = new int[ItemCount, 4];
        orders = new KitchenOrders(stock, cuts, 0, true);
        stock[Salt] = 2;
        cuts[Carrot, 1] = 3;
        Check(orders.Finish(Cook(StirFry), 2, out _, out _) == Result.Full &&
            stock[Salt] == 2 && cuts[Carrot, 1] == 3 && orders.Dishes(StirFry) == 0, "Full bag lost items");
        cuts[Carrot, 1] = 2;
        Check(orders.Finish(Cook(StirFry), 2, out _, out grade) == Result.Success && grade == 2 &&
            UsedSlots(stock, cuts) == 2, "Freed slot wasn't reused");
        stock[4] = 1;
        Check(orders.TryDeliver(StirFry, 1, out coins) && coins == 30 &&
            stock[4] == 0 && stock[StirFry.Dish(2)] == 1, "Old dish or selected grade failed");

        Check(!IsDish(Egg) && !IsDish(Milk) && !IsDish(Feed), "Pasture supplies classified as dishes");
        foreach (var recipe in new[] { FriedEgg, Custard, PumpkinSoup, Stew })
        {
            stock = new int[ItemCount];
            cuts = new int[ItemCount, 4];
            orders = new KitchenOrders(stock, cuts, 4);
            stock[recipe.First] = 2;
            Check(!orders.CanCook(recipe), "Missing dairy recipe ingredient");
            stock[recipe.Second] = 2;
            Check(orders.CanCook(recipe), "Dairy recipe incorrectly gated by a delivery");
            Check(orders.Finish(Cook(recipe, 0), 8, out _, out _) == Result.PoorHeat, "Cold dairy dish");
            Check(orders.Finish(Cook(recipe), 2, out _, out _) == Result.Full &&
                stock[recipe.First] == 2 && stock[recipe.Second] == 2, "Failed dinner consumed ingredients");
            stock[recipe.First] = 1;
            var meal = Cook(recipe);
            Check(orders.Finish(meal, 2, out score, out grade) == Result.Success &&
                grade == 3 && IsDish(recipe.Dish(grade)) && orders.Dishes(recipe) == 1 &&
                stock[recipe.First] == 0 && stock[recipe.Second] == 1, "Dinner exchange failed");
            Check(orders.Finish(meal, 2, out _, out _) == Result.TooLate &&
                !orders.TryDeliver(recipe, grade, out _) && orders.Chef,
                "Dairy recipes duplicated stock or changed the order");
        }

        stock = new int[ItemCount];
        orders = new KitchenOrders(stock, cuts, 0);
        foreach (var story in new[]{StirFry, Soup, Custard, Stew})
        {
            stock[story.Dish(1)] = 1;
            Check(!orders.Unlocked(story) && !orders.TryDeliver(story,1,out _) &&
                orders.Accept(story) && !orders.Accept(story), "Dialogue bypass");
            orders = new KitchenOrders(stock, cuts, orders.Completed, orders.Accepted);
            Check(orders.Unlocked(story) && orders.TryDeliver(story,1,out _) &&
                !orders.TryDeliver(story,1,out _), "Story replay or missing recipe");
        }
        Check(orders.Chef && orders.Current == null && orders.Experience == 570, "Missing chef rank");
        var village=new VillageLife();
        for (int i=0;i<VillageLife.Menu.Length;i++)
        {
            var dish=VillageLife.Menu[i];
            Check(VillageLife.Pair(dish.b,dish.a)==i,"Ambiguous dish");
            stock=new int[ItemCount];
            cuts=new int[ItemCount,4];
            int result=VillageLife.Result(i,3);
            var washed=new int[ItemCount];
            stock[dish.a]=stock[dish.b]=2;
            bool station=VillageLife.Prep(dish.a)!=VillageLife.Preparation.Ready ||
                         VillageLife.Prep(dish.b)!=VillageLife.Preparation.Ready;
            Check(station || !string.IsNullOrEmpty(dish.setup),"Missing preparation for "+dish.name);
            if(station)Check(!village.Exchange(stock,washed,cuts,5,dish.a,dish.b,result),"Unprepared ingredients accepted");
            foreach(int id in new[]{dish.a,dish.b})
            {
                if(VillageLife.NeedsCut(id)){stock[id]=0;cuts[id,3]=2;}
                else if(VillageLife.Prep(id)==VillageLife.Preparation.Rinse)washed[id]=2;
            }
            int Ready(int id)=>VillageLife.ReadyCount(stock,washed,cuts,id);
            Check(!village.Exchange(stock,washed,cuts,2,dish.a,dish.b,result) &&
                Ready(dish.a)==2 && Ready(dish.b)==2 && stock[result]==0,"Lost ingredients on a full backpack");
            Check(village.Exchange(stock,washed,cuts,3,dish.b,dish.a,result) && stock[result]==1 &&
                Ready(dish.a)==1 && Ready(dish.b)==1 && IsDish(result),"Failed experiment exchange");
        }
        Check(VillageLife.Pair(38,41)==-1 && !IsDish(38),"Unknown combination");
        foreach (int fps in new[] { 15, 30, 60, 120 })
        {
            stock = new int[ItemCount];
            cuts = new int[ItemCount, 4];
            orders = new KitchenOrders(stock, cuts, 0, true);
            stock[Salt] = 1;
            cuts[Carrot, 1] = 2;
            var ordinary = Cook(StirFry, 3, 1f / fps);
            Check(orders.Finish(ordinary, 8, out _, out grade) == Result.Success && grade == 1,
                $"Ordinary result changed at {fps} fps");
        }
#if UNITY_EDITOR
        UnityEngine.Debug.Log("灶台与交付检查通过。");
#endif
    }
}
