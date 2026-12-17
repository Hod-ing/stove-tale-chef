using System;
using UnityEngine;

// The original 38 inventory keys are permanent. Each new dish owns three grades.
[Serializable]
public sealed class VillageLife
{
    public int[] stockroom=new int[KitchenOrders.ItemCount], decor=new int[24], picked=new int[6],
        friends=new int[3], gifted=new int[3];
    public int[] errandDay=new int[3], deliveredDay=new int[3], parcel=new int[3];
    public int errands;
    public int lightOrder, clues, improvements, boxX=1, boxZ=1;
    public bool solved,bridge,legacy;
    public int chapters,medals,eventWins,challenge=-1,progress,goal,goodReviews,festivalDay,stockDay;
    public bool accepted,critic;
    public float remaining;
    public string restaurant="米团小馆";
    public int day=1,sheared,foundTruffle,bait,catches,released,letters;
    public float hour=8,hatch,duckReady=-1,honey;
    public int[] practice=new int[6];
    public int awards,owned,placed,levelGifts;
    public int mineDay,litTiles,fuel,ore,quartz,shafts,hoard;
    public bool mineLamp,braid;
    public int[] fishCounts=new int[8];
    public bool sprinkler, individualCare;
    public int[] brushedPet=new int[7], petTrust=new int[7], fedPet=new int[7];
    public string[] petTags=new string[7];
    public int[] lengths=new int[8],bond=new int[4],brushed=new int[4];
    public string[] petNames={"奶糖","雪球","豆花","团子"};
    public bool pigWalk;
    public enum Technique { Stir, Pan, Stew, Steam, Grill, Bake, Pour, Plate }
    public sealed class Special
    {
        public readonly string name;
        public readonly int a,b;
        public readonly Technique technique;
        public readonly string setup;
        public Special(string name,int a,int b,Technique technique,string setup=null)
        {
            this.name=name;this.a=a;this.b=b;this.technique=technique;this.setup=setup;
        }
        public bool Matches(int x,int y) => (a==x && b==y) || (a==y && b==x);
    }

    public static readonly Special[] Menu={
        new Special("番茄炒蛋",8,21,Technique.Stir),
        new Special("香煎湖鱼",3,2,Technique.Pan),
        new Special("奶油蘑菇汤",33,22,Technique.Stew),
        new Special("土豆炖肉",9,34,Technique.Stew),
        new Special("苹果奶昔",1,22,Technique.Pour),
        new Special("苹果派",1,38,Technique.Bake),
        new Special("蜂蜜松饼",38,39,Technique.Bake,"筛面粉"),
        new Special("南瓜饼",11,38,Technique.Pan,"捣南瓜泥"),
        new Special("番茄鱼汤",8,3,Technique.Stew),
        new Special("香草烤鱼",3,44,Technique.Grill),
        new Special("烤蘑菇串",33,44,Technique.Grill),
        new Special("牛奶面包",38,22,Technique.Bake,"筛面粉"),
        new Special("田园沙拉",8,10,Technique.Plate),
        new Special("绵绵土豆泥",9,22,Technique.Plate),
        new Special("蜂蜜牛奶",39,22,Technique.Pour,"量取蜂蜜"),
        new Special("松露煎蛋",41,21,Technique.Pan,"刨松露片"),
        new Special("香草炒虾",52,44,Technique.Stir),
        new Special("清蒸河蟹",53,2,Technique.Steam),
        new Special("野莓冰沙",43,22,Technique.Pour),
        new Special("茶香鸭蛋",42,44,Technique.Steam)
    };
    public const int First=56;
    public static int Result(int index,int grade) => First+index*3+grade-1;
    public static int Pair(int a,int b) => Array.FindIndex(Menu,d=>d.Matches(a,b));
    public int[] mastery=new int[20];
    public bool Knows(int index) => mastery[index]>0;
    public int discoveries, sales, tips, reviews, stars, chefXP, shifts, expenses, takings, served, lost;
    public int signature=-1;
    public int[] menuPrices=new int[26], portionsSold=new int[26];
    public int recommended=-1,queue;
    public bool expanded,assistant;
    public float queueTime;
    public bool open,ending;
    public Ticket[] tables={new Ticket(), new Ticket(),new Ticket()};
    public enum Stage { Free, Walking, Arrived, Waiting, Eating, Leaving, Dirty }
    [Serializable]
    public sealed class Ticket
    {
        public Stage state;
        public int guest, dish, rating, bill, tip, quoted, portions=1;
        public float elapsed, patience;
    }

    public enum Preparation { Ready, Rinse, Slice, Trim }

    // Both the cookbook and settlement use this same list. Uncut, washed
    // ingredients are still part of stock. Chopped pieces live in cuts only.
    public static Preparation Prep(int id)
    {
        switch(id)
        {
            case 0: case 1: case 3: case 8: case 9: case 10: case 33:
                return Preparation.Slice;
            case 34:return Preparation.Trim;
            case 43: case 44: case 52: case 53:return Preparation.Rinse;
            default:return Preparation.Ready;
        }
    }

    public static bool NeedsCut(int id) => Prep(id)==Preparation.Slice || Prep(id)==Preparation.Trim;

    public static int ReadyCount(int[] stock,int[] washed,int[,] cuts,int id)
    {
        if(id<0 || id>=stock.Length)return 0;
        if(NeedsCut(id))return cuts[id,1]+cuts[id,2]+cuts[id,3];
        return Prep(id)==Preparation.Rinse?Math.Min(stock[id],washed[id]):stock[id];
    }

    // Validate both ingredients before committing. A stack freed by cutting
    // or cooking can hold the dish. Never spend grade-zero pieces.
    public bool Exchange(int[] stock,int[] washed,int[,] cuts,int capacity,int a,int b,int result)
    {
        if(a==b || ReadyCount(stock,washed,cuts,a)<1 || ReadyCount(stock,washed,cuts,b)<1)return false;
        var next=(int[])stock.Clone();
        var pieces=(int[,])cuts.Clone();
        void Take(int id)
        {
            if(NeedsCut(id))KitchenOrders.TakeCuts(pieces,id,1);
            else next[id]--;
        }
        Take(a);Take(b);next[result]++;
        if(KitchenOrders.UsedSlots(next,pieces)>capacity)return false;
        Array.Copy(next,stock,stock.Length);
        Array.Copy(pieces,cuts,cuts.Length);
        if(Prep(a)==Preparation.Rinse)washed[a]--;
        if(Prep(b)==Preparation.Rinse)washed[b]--;
        return true;
    }

    public static int Grade(int score) => score>=85?3:score>=65?2:score>=40?1:0;
}
