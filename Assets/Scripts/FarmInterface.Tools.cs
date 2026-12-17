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

    // Convert duplicate tools on older profiles once. The updated stocks and
    // balance are written in the same save, making subsequent loads idempotent.
    void EnsureTools()
    {
        for(int id=5;id<=6;id++)
        {
            if(counts[id]>1)coins+=(counts[id]-1)*prices[id];
            counts[id]=id==6 || orders.Completed>0 || counts[id]>0?1:0;
        }
    }
}
