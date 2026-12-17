using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class StockDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    internal int address;
    internal FarmInterface inventory;
    RectTransform ghost;

    public void OnBeginDrag(PointerEventData e)
    {
        e.eligibleForClick=false;
        var source=GetComponentInChildren<Image>();
        if(!source || !inventory)return;
        var canvas=GetComponentInParent<Canvas>().rootCanvas;
        ghost=new GameObject("拖动物品",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
        ghost.SetParent(canvas.transform,false);
        ghost.sizeDelta=new Vector2(59,59);
        var icon=ghost.GetComponent<Image>();
        icon.sprite=inventory.DragSprite(address);
        icon.enabled=icon.sprite!=null;icon.preserveAspect=true;icon.raycastTarget=false;
        OnDrag(e);
    }
    public void OnDrag(PointerEventData e)
    {
        if(!ghost)return;
        if(RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)ghost.parent,e.position,e.pressEventCamera,out var pos))
            ghost.position=pos;
    }
    public void OnDrop(PointerEventData e)
    {
        if(!e.pointerDrag || !e.pointerDrag.TryGetComponent<StockDrag>(out var from) || from==this || from.inventory!=inventory)return;
        inventory.DragSwap(from.address,address);
    }
    public void OnEndDrag(PointerEventData e)=>Clear();
    void OnDisable()=>Clear();
    void Clear(){if(ghost)Destroy(ghost.gameObject);ghost=null;}
}
