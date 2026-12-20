using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class FarmInterface
{
    ValleyWorld valley;
    bool ForestUnlocked => Level>=4 && orders.Unlocked(KitchenOrders.Stew);
    string ForestRequirement => Level<4 ? "林谷未开放 · 4级后找萝卜婶接取山菌炖肉" : "先找厨房门口的萝卜婶接取山菌炖肉";
    bool crossing;
    float farmClip;
    internal bool InValley => valley;
    Vector3 FarmArrival => archive.position + new Vector3(1.15f,.35f,1.65f);

    Vector3 WorldLimit(Vector3 p,Vector3 start)
    {
        if(!valley){
            var yard=Allowed(p,Level);
            if(p.z< -10 && (Level>=2 || Mathf.Abs(p.x-.9f)<2.3f))
                yard.z=Mathf.Max(-25.6f,p.z);
            else if(Level==1 && start.z< -10.2f && p.z< -10.2f){
                yard.x=Mathf.Clamp(p.x,-1.399f,3.199f);
                yard.z=Mathf.Max(-25.6f,p.z);
            }
            return yard;
        }
        p.x=Mathf.Clamp(p.x,-12,12);
        p.z=Mathf.Clamp(p.z,-64,-17);
        float river=ValleyWorld.River(p.x);
        if(!life.bridge || Level<4)p.z=Mathf.Max(p.z,river+1.32f);
        else if(Mathf.Abs(p.x+3.73f)>.63f && Mathf.Abs(p.z-river)<1.32f){
            float previous=start.z-ValleyWorld.River(start.x);
            if(Mathf.Abs(previous)<1.3f && Mathf.Abs(start.x+3.73f)<=.63f)p.x=start.x;
            else p.z=river+Mathf.Sign(previous)*1.32f;
        }
        return p;
    }

    void BindValley()
    {
        crate=valley.crate;footbridge=valley.bridge;bridgeEnd=valley.sign;
        oldMine=valley.mine;scroll=valley.book;boxFlowers=valley.flowers;
        footprints=BoxFootprints.Create(valley.transform);
        valley.plants.CopyTo(herbs,0);
        valley.lamps.CopyTo(lanterns,0);
        for(int i=0;i<3;i++)lanternGlow[i]=lanterns[i].GetComponentInChildren<Light>(true);
        crate.position=BoxPoint(life.boxX,life.boxZ)+Vector3.up*.114f;
        footbridge.gameObject.SetActive(life.bridge);
        MarkBoxStep();
        for(int i=0;i<valley.loot.Length;i++){
            var t=valley.loot[i];
            finds.Add(new Find{number=i,root=t,lid=t.Find("ChestTop")});
        }
        boar=valley.Wake(player.transform);
        ApplyTrailState();
    }

    void Travel(bool enter,bool mine=false,bool rest=false,bool menuReturn=false,Vector3? restore=null)
    {
        if(crossing || enter==InValley)return;
        if(enter && !ForestUnlocked){Notice(ForestRequirement);return;}
        if(!restore.HasValue)Persist();
        crossing=true;
        interact=null;prompt=lastPrompt=null;bestOffer=float.PositiveInfinity;
        focusAnimal=null;focusStock=-1;promptedJump=false;
        waypoint=null;
        EndAim();
        player.MenusOpen=true;
        Notice(enter?"正在前往青溪林谷…":"正在返回农场…");
        StartCoroutine(SwitchWorld(enter,mine,rest,menuReturn,restore));
    }

    // Keep the farm session alive so inventory, clocks and the player have one owner.
    IEnumerator SwitchWorld(bool enter,bool mine,bool rest,bool menuReturn,Vector3? restore)
    {
        if(enter){
            yield return SceneManager.LoadSceneAsync("ForestValley",LoadSceneMode.Additive);
            var scene=SceneManager.GetSceneByName("ForestValley");
            foreach(var root in scene.GetRootGameObjects()){
                if(root.TryGetComponent<ValleyWorld>(out var world))valley=world;
                if(root.TryGetComponent<Light>(out var preview))preview.enabled=false;
            }
            SceneManager.SetActiveScene(scene);
            RenderSettings.sun=sunshine;
            farmClip=player.eyes.farClipPlane;
            player.eyes.farClipPlane=80;
            BindValley();
            var p=restore ?? new Vector3(-.25f,ValleyWorld.Base+.1f,-20.7f);
            if(mine)p=scroll.position+Vector3.forward*1.45f;
            p=WorldLimit(p,p);
            p.y=Mathf.Max(ValleyWorld.Base+.06f,valley.ground.SampleHeight(p)+valley.ground.transform.position.y+.06f);
            player.Relocate(p,Quaternion.Euler(0,180,0));
        }else{
            var scene=valley.gameObject.scene;
            SceneManager.SetActiveScene(gameObject.scene);
            finds.Clear();boar=null;valley=null;
            player.eyes.farClipPlane=farmClip;
            player.Relocate(FarmArrival,Quaternion.identity);
            yield return SceneManager.UnloadSceneAsync(scene);
        }
        SetWeather(true);
        crossing=false;
        player.MenusOpen=false;
        if(menuReturn){ShowMenu();yield break;}
        Persist();
        if(rest)BeginRest(true);
        else if(mine)EnterMine();
        else Notice(enter?"青溪林谷 · 身后的古书可返回农场":"已回到农场");
    }
}

