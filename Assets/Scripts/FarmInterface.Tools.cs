using UnityEngine;

public sealed partial class FarmInterface
{
    internal void AttachProps()
    {
        if(tray && tray.gameObject.activeSelf)
        {
            if(!CanApproachBoard){tray.gameObject.SetActive(false);avatar.Carrying=false;}
            else tray.SetPositionAndRotation((hand.position+otherHand.position)*.5f+Vector3.up*.061f,player.transform.rotation);
        }
        if(aiming && caster)
            caster.SetPositionAndRotation(hand.position+player.transform.forward*.067f,player.eyes.transform.rotation);
    }

    // Slot 6 used to contain a free pan. Keep all later save keys stable.
    void EnsureTools()
    {
        coins+=Mathf.Max(0,counts[5]-1)*prices[5]+Mathf.Max(0,counts[6]-1)*prices[6];
        counts[5]=orders.Completed>0 || counts[5]>0?1:0;
        counts[6]=0;
        if(life!=null)life.stockroom[6]=0;
    }
}
