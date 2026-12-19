using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public sealed class BanquetClip : PlayableAsset, ITimelineClipAsset
{
    public enum Cue { Shot, Fisher, Merchant, Aunt }
    public Cue cue;
    public Vector3 from, to, lookFrom, lookTo;
    public bool aimAtSeat;
    [Range(10,100)] public float fieldOfView=47;
    [Min(0)] public float moveSeconds=3;
    public ClipCaps clipCaps => ClipCaps.None;
    public override Playable CreatePlayable(PlayableGraph graph,GameObject owner)
    {
        var p=ScriptPlayable<Frame>.Create(graph);
        p.GetBehaviour().clip=this;
        return p;
    }

    public sealed class Frame : PlayableBehaviour
    {
        public BanquetClip clip;
        public override void ProcessFrame(Playable playable,FrameData info,object data)
        {
            if(!Application.isPlaying || info.effectiveWeight<=0 || !(data is FarmInterface farm))return;
            farm.SampleBanquet(clip,(float)playable.GetTime());
        }
    }
}
