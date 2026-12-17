using System;

// Pure gameplay rules. Existing saves use item 4 for the original, ungraded dish.
public sealed class KitchenOrders
{
    public const int Carrot = 0, Salt = 2, Fish = 3;
    public const int Pumpkin = 11, Egg = 21, Milk = 22, Feed = 23;
    public const int Mushroom = 33, BoarMeat = 34;
    public const int ItemCount = 116;

    public sealed class Recipe
    {
        public readonly string Name, Customer;
        public readonly int Carrots, FishFillets, Coins, Experience;
        readonly int[] dishes;
        public readonly int First, Second;
        public bool Direct => Carrots + FishFillets == 0;

        internal Recipe(string name, int first, int second, int dish, string customer = null, int coins = 0, int xp = 0)
            : this(name, customer, 0, 0, coins, xp, dish, dish + 1, dish + 2)
        {
            First = first;
            Second = second;
        }

        internal Recipe(string name, string customer, int carrots, int fish, int coins, int xp, params int[] dishes)
        {
            Name = name;
            Customer = customer;
            Carrots = carrots;
            FishFillets = fish;
            Coins = coins;
            Experience = xp;
            this.dishes = dishes;
        }

        public int Dish(int grade) => dishes[grade - 1];
        public int Reward(int grade) => Coins + (grade - 1) * 5;
    }

    // Never reorder the original raw material, tool and seed IDs (0–15).
    public static readonly Recipe StirFry = new Recipe("盐炒萝卜", "萝卜婶", 2, 0, 30, 100, 4, 16, 17);
    public static readonly Recipe Soup = new Recipe("清汤鱼", "阿鲤", 1, 1, 45, 120, 18, 19, 20);
    public static readonly Recipe FriedEgg = new Recipe("田园煎蛋", Egg, Salt, 24);
    public static readonly Recipe Custard = new Recipe("鲜奶蒸蛋", Egg, Milk, 27, "铜扣", 60, 150);
    public static readonly Recipe PumpkinSoup = new Recipe("奶香南瓜羹", Pumpkin, Milk, 30);
    public static readonly Recipe Stew = new Recipe("山菌炖肉", Mushroom, BoarMeat, 35, "萝卜婶", 100, 200);
    static readonly Recipe[] Story = { StirFry, Soup, Custard, Stew };
    public static bool IsDish(int item) => item == 4 || (item >= 16 && item <= 20) || (item >= 24 && item <= 32) || (item >= 35 && item < 38) || (item>=VillageLife.First && item<ItemCount);

    readonly int[] stock;
    readonly int[,] chopped;
    public int Completed { get; private set; }
    public bool Accepted { get; private set; }
    public bool Chef => Completed == Story.Length;
    public Recipe Current => Chef ? null : Story[Completed];
    public int Experience
    {
        get
        {
            int xp = 0;
            for (int i=0; i<Completed; i++) xp += Story[i].Experience;
            return xp;
        }
    }
    public KitchenOrders(int[] stock, int[,] chopped, int completed, bool accepted = false)
    {
        this.stock = stock;
        this.chopped = chopped;
        Completed = Math.Max(0, Math.Min(Story.Length, completed));
        Accepted = !Chef && accepted;
    }

    public bool Accept(Recipe request)
    {
        if (Chef || Accepted || Current != request) return false;
        Accepted = true;
        return true;
    }

    public bool Unlocked(Recipe recipe)
    {
        int chapter = (recipe == FriedEgg || recipe == PumpkinSoup) ? 2 : Array.IndexOf(Story, recipe);
        return chapter >= 0 && (Completed > chapter || (Accepted && Completed == chapter));
    }

    public int Prepared(int item) => chopped[item, 1] + chopped[item, 2] + chopped[item, 3];
    public int Dishes(Recipe recipe) => stock[recipe.Dish(1)] + stock[recipe.Dish(2)] + stock[recipe.Dish(3)];

    public int Available(int id) => stock[id]+(id==Mushroom || id==BoarMeat?Prepared(id):0);

    public bool CanCook(Recipe recipe)
    {
        if (!Unlocked(recipe)) return false;
        if (recipe.Direct) return Available(recipe.First) > 0 && Available(recipe.Second) > 0;
        return Prepared(Carrot) >= recipe.Carrots && Prepared(Fish) >= recipe.FishFillets && stock[Salt] >= 1;
    }

    // Use the best cuts first. Grade 0 is damaged and never goes into a dish.
    internal static int TakeCuts(int[,] cuts, int item, int required)
    {
        int points = 0;
        for (int grade = 3; grade > 0 && required > 0; grade--)
        {
            int take = Math.Min(required, cuts[item, grade]);
            cuts[item, grade] -= take;
            points += take * grade * 10;
            required -= take;
        }
        return points;
    }

    public static int UsedSlots(int[] stock, int[,] cuts)
    {
        int slots = 0;
        // The rod has a permanent mount. Slot 6 is retired.
        for(int i=0;i<stock.Length;i++)if(i!=5 && i!=6)slots+=(stock[i]+4)/5;
        foreach (int count in cuts) slots += (count + 4) / 5;
        return slots;
    }

    public enum Result { Success, Missing, PoorHeat, TooLate, Full }

    public Result Finish(StoveRound round, int capacity, out int score, out int grade)
    {
        score = grade = 0;
        if (!round.TryClose()) return Result.TooLate;
        var recipe = round.Recipe;
        if (!CanCook(recipe)) return Result.Missing;

        // Stage the complete exchange so a freed stack can accommodate the dish.
        var cuts = (int[,])chopped.Clone();
        int prep = TakeCuts(cuts, Carrot, recipe.Carrots) + TakeCuts(cuts, Fish, recipe.FishFillets);
        score = recipe.Direct ? (int)Math.Round(round.GreenTime * 100 / round.Duration)
            : prep / (recipe.Carrots + recipe.FishFillets) + round.HeatPoints;
        score = Math.Min(100,score+round.Flavour);
        grade = score >= 85 ? 3 : score >= 65 ? 2 : score >= 40 ? 1 : 0;
        if (grade == 0) return Result.PoorHeat;

        var after = (int[])stock.Clone();
        if (recipe.Direct)
        {
            void Take(int id)
            {
                if(after[id]>0)after[id]--;
                else TakeCuts(cuts,id,1);
            }
            Take(recipe.First);Take(recipe.Second);
        }
        else after[Salt]--;
        after[recipe.Dish(grade)]++;
        if (UsedSlots(after, cuts) > capacity) return Result.Full;
        Array.Copy(after, stock, stock.Length);
        Array.Copy(cuts, chopped, chopped.Length);
        return Result.Success;
    }

    public bool TryDeliver(Recipe order, int grade, out int payment)
    {
        payment = 0;
        if (!Accepted || order == null || order != Current || grade < 1 || grade > 3 || stock[order.Dish(grade)] < 1)
            return false;
        stock[order.Dish(grade)]--;
        payment = order.Reward(grade);
        Accepted = false;
        Completed++;
        return true;
    }
}

public sealed class StoveRound
{
    public const float Low = .40f, High = .68f, ServeSeconds = 2.5f;
    public readonly KitchenOrders.Recipe Recipe;
    public readonly float Duration;
    public float Heat { get; private set; } = .30f;
    public float Elapsed { get; private set; }
    public float GreenTime { get; private set; }
    public bool InZone => Heat >= Low && Heat <= High;
    public bool Ready => Elapsed >= Duration;
    public bool Expired => Elapsed >= Duration + ServeSeconds;
    public int HeatPoints => (int)Math.Round(70 * GreenTime / Duration);
    public int Flavour {get;private set;}
    public void Season(bool matched){if(!closed)Flavour=matched?6:0;}
    bool closed;

    public StoveRound(KitchenOrders.Recipe recipe)
    {
        Recipe = recipe;
        Duration = recipe == KitchenOrders.Soup ? 7f : 5f;
    }

    public void Advance(float seconds, bool heating)
    {
        if (closed || seconds <= 0) return;
        float dt = Math.Min(seconds, Math.Max(0, Duration - Elapsed));
        float rate = heating ? .42f : -.26f;
        float end = Heat + dt * rate;
        // Count only the part of this frame in the target band, even on a slow frame.
        float overlap = Math.Min(High, Math.Max(Heat, end)) - Math.Max(Low, Math.Min(Heat, end));
        GreenTime += Math.Max(0, overlap) / Math.Abs(rate);
        Heat = Math.Max(0, Math.Min(1, end));
        Elapsed += seconds;
    }

    internal bool TryClose()
    {
        if (closed || !Ready || Expired) return false;
        closed = true;
        return true;
    }
}
