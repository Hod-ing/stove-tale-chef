using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    static string PlateName(int dish)=>"Plate"+dish.ToString("00");
    void SetPlates(Transform anchor,int dish,int portions)
    {
        string key=PlateName(dish);
        if(anchor.childCount==portions && anchor.GetChild(0).name==key)return;
        foreach(Transform child in anchor){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        for(int i=0;i<portions;i++)
        {
            var plate=PastureVisit.Prop(key,anchor);
            plate.localPosition=Vector3.right*(i-.5f*(portions-1))*.34f;
            plate.localScale=Vector3.one*1.13f;
        }
    }

    readonly string[] spices={"葱香","甜香","椒香"};
    static readonly int[] preferred={0,0,2,0,1,2,0,2,0,2,1,1,1,1,0,2,2,1,0,0,1,2,2,0,1,0};
    RectTransform flavourBox;
    Text tasteNote;
    DishPreview sampleDish;
    int seasoning,preferredTaste;
    bool Flavoured=>seasoning==preferredTaste;
    bool OverFlavour=>flavourBox && RectTransformUtility.RectangleContainsScreenPoint(flavourBox,Input.mousePosition);
    void ServePreview(RectTransform parent,int index,bool special)
    {
        preferredTaste=preferred[index];seasoning=-1;
        var box=flavourBox=Surface(parent,"上菜预览",Middle,special?344:443,special?0:-44,258,410,Pine,25,7,1,Gold);
        Heading(box,"试味  "+DishTitle(index),20,Cream,0,169,247,39);
        var image=Rect(box,"成品预览",Middle,0,64,213,183).gameObject.AddComponent<RawImage>();
        image.raycastTarget=false;
        sampleDish=image.gameObject.AddComponent<DishPreview>();
        sampleDish.Setup(image,PlateName(index),index==10 || index==20 || index==24 || index==18);
        tasteNote=Label(box,"",17,Gold,0,-38,240,41);
        for(int j=0;j<3;j++)
        {
            int i=j;
            var spice=Action(box,(j+1)+"  "+spices[j],0,-80-j*45,198,39,()=>seasoning=i);
            Model(spice.transform,i==0?"SpringOnion":i==1?"CaneSugar":"RedPepper",-69,0,41);
        }
        Taste(0,0);
    }
    void Taste(float progress,float heat)
    {
        if(!sampleDish)return;
        int k=FarmControls.Digit();
        if(k>=0 && k<3)seasoning=k;
        tasteNote.text=Flavoured?"调味合适   +6 分":(seasoning<0?"推荐":"再试试")+" "+spices[preferredTaste]+"  可选";
        sampleDish.Simmer(Mathf.Clamp01(progress),heat,seasoning);
    }
}
