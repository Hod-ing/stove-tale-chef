using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class KitchenItemReplacement
{
    const string Models = "Assets/Models/KitchenItems/";
    sealed class Item
    {
        public readonly string Anchor, Model, Part;
        public readonly float Range;
        public Item(string anchor, string model, string part = null, float range = 0)
        {
            Anchor=anchor;
            Model=model;
            Part=part;
            Range=range;
        }
    }

    static readonly Item[] Replacements =
    {
        new Item("Carrot","胡萝卜","Carrot top",.39f),
        new Item("Cabbage head","卷心菜","Cabbage leaf",.34f),
        new Item("Ripe tomato","番茄"),
        new Item("Apple","苹果","Apple stem",.16f),
        new Item("Orchard apple","苹果"),
        new Item("Mushroom cap","香菇","Mushroom stalk",.40f),
        new Item("Cast iron cookpot","汤锅","Iron lid",.30f),
        new Item("Chopping board","砧板"),
        new Item("Ceramic mixing bowl","碗","Bowl interior",.18f),
        new Item("Stack of bowls","碗"),
        new Item("Display plate","盘子")
    };

    public static void Apply() => Replace(false);

    public static void RefreshProduce() => Replace(true);

    static void Replace(bool refreshProduce)
    {
        int count=0;
        foreach(string path in new[]{"Assets/Scenes/HarvestFarm.unity","Assets/Scenes/FarmKitchen.unity","Assets/Scenes/ForestValley.unity"})
        {
            if(!System.IO.File.Exists(path)) continue;
            var scene=EditorSceneManager.OpenScene(path);
            var transforms=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true)).ToArray();
            int replaced=0;
            foreach(var item in Replacements)
            {
                if(refreshProduce && item.Anchor!="Carrot" && item.Anchor!="Cabbage head" &&
                    item.Anchor!="Ripe tomato" && item.Anchor!="Mushroom cap") continue;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Models+item.Model+".fbx");
                if(!prefab) throw new InvalidOperationException("Missing Blender model: "+item.Model);
                string replacementName=item.Anchor+" • "+item.Model;
                var previous=transforms.Where(t=>t && t.name==replacementName &&
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==Models+item.Model+".fbx").ToArray();
                var refreshed=new HashSet<Transform>();
                foreach(var anchor in transforms.Where(t=>t.name==item.Anchor))
                {
                    if(!anchor.TryGetComponent<Renderer>(out var original)) continue;
                    Transform existing=null;
                    if(!original.enabled)
                    {
                        if(!refreshProduce) continue;
                        existing=previous.Where(t=>t.parent==anchor.parent && !refreshed.Contains(t))
                            .OrderBy(t=>Vector2.Distance(new Vector2(t.position.x,t.position.z),
                                new Vector2(anchor.position.x,anchor.position.z))).FirstOrDefault();
                        if(!existing) continue;
                        refreshed.Add(existing);
                    }
                    var bounds=original.bounds;
                    var parts=new List<Renderer>();
                    if(item.Part!=null && anchor.parent)
                    foreach(Transform part in anchor.parent)
                    {
                        if(part.name!=item.Part || !part.TryGetComponent<Renderer>(out var geometry) || (!refreshProduce && !geometry.enabled)) continue;
                        if(Vector3.Distance(anchor.position,part.position)>item.Range) continue;
                        bounds.Encapsulate(geometry.bounds);
                        parts.Add(geometry);
                    }
                    if(item.Anchor=="Cast iron cookpot" && anchor.parent)
                        foreach(Transform part in anchor.parent)
                            if(part.name=="Lid finial" && part.TryGetComponent<Renderer>(out var finial) &&
                               Vector3.Distance(anchor.position,part.position)<.4f)
                            {
                                bounds.Encapsulate(finial.bounds);
                                parts.Add(finial);
                            }
                    var model=existing?existing.gameObject:(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                    model.name=replacementName;
                    var target=model.transform;
                    target.SetParent(anchor.parent,true);
                    target.localScale=prefab.transform.localScale;
                    var heading=item.Anchor=="Display plate"?anchor.rotation:Quaternion.Euler(0,anchor.eulerAngles.y,0);
                    target.rotation=heading*prefab.transform.localRotation;
                    var actual=BoundsOf(model);
                    if(actual.size.sqrMagnitude<.000001f) throw new InvalidOperationException("Empty model: "+item.Model);
                    // Match the existing footprint and height with a uniform, undistorted scale.
                    float width=Mathf.Max(bounds.size.x,bounds.size.z);
                    float actualWidth=Mathf.Max(actual.size.x,actual.size.z);
                    float scale=item.Anchor=="Carrot" || item.Anchor=="Mushroom cap"
                        ? bounds.size.y/actual.size.y : Mathf.Min(width/actualWidth,bounds.size.y/actual.size.y*1.2f);
                    if(item.Anchor=="Carrot") scale*=.85f;
                    target.localScale*=scale;
                    actual=BoundsOf(model);
                    float bottom=item.Anchor=="Carrot"?bounds.min.y+(bounds.size.y-actual.size.y)*.35f:bounds.min.y;
                    target.position+=new Vector3(bounds.center.x-actual.center.x,bottom-actual.min.y,bounds.center.z-actual.center.z);
                    if(model.GetComponentsInChildren<Renderer>().Any(r=>r.sharedMaterials.Length==0 || r.sharedMaterials.Any(m=>!m)))
                        throw new InvalidOperationException("Missing material: "+item.Model);
                    original.enabled=false;
                    foreach(var part in parts) part.enabled=false;
                    replaced++;
                }
            }
            if(replaced>0 && !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save "+path);
            count+=replaced;
            Debug.Log(path+": "+replaced+" Blender replacements.");
        }
        if(count==0) throw new InvalidOperationException("No matching scene items were found.");
    }

    static Bounds BoundsOf(GameObject model)
    {
        var renderers=model.GetComponentsInChildren<Renderer>();
        if(renderers.Length==0) throw new InvalidOperationException("Model has no renderer: "+model.name);
        var bounds=renderers[0].bounds;
        foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }
}

