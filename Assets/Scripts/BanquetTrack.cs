using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[TrackColor(.25f,.61f,.46f)]
[TrackClipType(typeof(BanquetClip))]
[TrackBindingType(typeof(FarmInterface))]
public sealed class BanquetTrack : TrackAsset {}
