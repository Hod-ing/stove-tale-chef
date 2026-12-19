using UnityEngine;

public sealed class KitchenStationSession
{
    readonly KitchenCameraController cameraMove=new KitchenCameraController();
    FarmhouseWalkthrough player;
    FarmInterface ui;
    Vector3 origin, cameraOrigin;
    Quaternion rotation, cameraRotation;

    public bool Begin(FarmhouseWalkthrough actor,FarmInterface interfaceView,Transform view,float seconds,LayerMask obstacleMask)
    {
        if(interfaceView.ChoppingActive) return false;
        origin=actor.transform.position;
        rotation=actor.transform.rotation;
        cameraOrigin=actor.eyes.transform.position;
        cameraRotation=actor.eyes.transform.rotation;
        if(!cameraMove.Begin(actor.eyes,view,seconds,obstacleMask)) return false;
        player=actor;
        ui=interfaceView;
        ui.ChoppingActive=true;
        player.MenusOpen=true;
        player.SetCursor();
        return true;
    }

    bool Tick(Vector3 goal,Quaternion facing,float delta)
    {
        var root=player.transform;
        var next=Vector3.MoveTowards(root.position,goal,3.5f*delta);
        player.walker.Move(next-root.position);
        root.rotation=Quaternion.RotateTowards(root.rotation,facing,440*delta);
        return cameraMove.Tick(delta);
    }

    public bool Enter(Transform stance,float delta) => Tick(stance.position,stance.rotation,delta);
    public void Return(float seconds) => cameraMove.Move(cameraOrigin,cameraRotation,seconds);
    public bool Exit(float delta) => Tick(origin,rotation,delta);

    public void Restore()
    {
        cameraMove.Dispose();
        if(ui) ui.ChoppingActive=false;
        if(player)
        {
            player.MenusOpen=false;
            player.SetCursor();
        }
        player=null;
        ui=null;
    }
}
