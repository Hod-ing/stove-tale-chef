using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HarvestPropColliders
{
    static readonly HashSet<string> SolidBlocks = new HashSet<string>(StringComparer.Ordinal)
    {
        "Trunk", "Tree trunk", "Fence post", "Fence rail", "Raised soil", "Produce crate",
        "Potting bench", "Bench leg", "Well masonry", "Well upright", "Pier pile",
        "Deck plank", "Shore approach step", "Stone foundation", "Doorstep",
        "Order handover counter", "Sage cabinet carcass", "Countertop oak plank",
        "Countertop around sink", "Stone hearth plinth", "Stone cooktop slab",
        "Cave floor", "Solid cave side", "Deep shaded rock", "Front wall pier",
        "Rear wall pier", "Wall above opening", "Wall below opening"
    };
    static readonly HashSet<string> Rocks = new HashSet<string>(StringComparer.Ordinal)
    {
        "Moss rock", "Woodland stone", "Shore stone", "Rocky hillside",
        "Entrance rock shoulder", "Rock overhang", "Bank boulder", "Cliff column"
    };

    public static void Apply()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/HarvestFarm.unity");
        var objects=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<MeshFilter>()).ToArray();
        int added=0;
        foreach(var item in objects)
        {
            bool rock=Rocks.Contains(item.name);
            if(!rock && !SolidBlocks.Contains(item.name)) continue;
            if(!item.sharedMesh || !item.TryGetComponent<MeshRenderer>(out var visible) || !visible.enabled) continue;
            if(item.GetComponent<Collider>() || item.GetComponentInParent<Rigidbody>()) continue;
            var bounds=item.sharedMesh.bounds;
            var collider=item.gameObject.AddComponent<BoxCollider>();
            collider.center=bounds.center;
            collider.size=rock?Vector3.Scale(bounds.size,new Vector3(.68f,.79f,.68f)):bounds.size;
            collider.isTrigger=false;
            added++;
        }
        var terrain=UnityEngine.Object.FindObjectOfType<Terrain>();
        var player=UnityEngine.Object.FindObjectOfType<FarmhouseWalkthrough>();
        var station=UnityEngine.Object.FindObjectOfType<WashingStation>();
        if(!terrain.GetComponent<TerrainCollider>() || !player.walker ||
           !station.GetComponent<BoxCollider>().isTrigger || !player.door.GetComponent<Rigidbody>())
            throw new InvalidOperationException("Ground, interaction trigger or moving door setup was unexpected.");
        Physics.SyncTransforms();
        foreach(string name in new[]{"Trunk","Fence post","Raised soil","Produce crate","Well masonry","Moss rock"})
        {
            var found=objects.FirstOrDefault(x=>x.name==name && x.GetComponent<BoxCollider>());
            if(!found) throw new InvalidOperationException("Missing solid collider: "+name);
            var collider=found.GetComponent<BoxCollider>();
            var bounds=collider.bounds;
            if(!collider.Raycast(new Ray(bounds.center+Vector3.up*(bounds.extents.y+1), Vector3.down),out _,bounds.size.y+2))
                throw new InvalidOperationException("Collider did not respond: "+name);
        }
        if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log($"Static prop collision verified; added {added} non-trigger colliders.");
    }
}
