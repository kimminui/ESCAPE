using UnityEngine;

namespace Escape.MovementPrototype
{
    public sealed class IntakeCourseArt : ScriptableObject
    {
        [SerializeField] private Sprite stickyLeft;
        [SerializeField] private Sprite stickyMiddle;
        [SerializeField] private Sprite stickyRight;
        [SerializeField] private Sprite speedShoe;
        [SerializeField] private Sprite checkpointInactive;
        [SerializeField] private Sprite checkpointActive;
        [SerializeField] private Sprite[] swampFrames;
        [SerializeField] private Sprite[] boostFrames;
        [SerializeField] private Sprite[] anticipateFrames;
        [SerializeField] private AudioClip speedShoePickup;
        [SerializeField] private Sprite nightSky;
        [SerializeField] private Sprite moon;
        [SerializeField] private Sprite forestFar;
        [SerializeField] private Sprite forestMid;
        [SerializeField] private Sprite cityFar;
        [SerializeField] private Sprite cityMid;
        [SerializeField] private Sprite dirtTile;
        [SerializeField] private Sprite dirtFill;
        [SerializeField] private Sprite asphaltTile;
        [SerializeField] private Sprite asphaltFill;
        [SerializeField] private Sprite stump;
        [SerializeField] private Sprite stone;
        [SerializeField] private Sprite log;
        [SerializeField] private Sprite culvert;
        [SerializeField] private Sprite streetlight;
        [SerializeField] private Sprite fence;
        [SerializeField] private Sprite roadMarks;
        [SerializeField] private Sprite brush;
        [SerializeField] private Sprite alarmIdle;
        [SerializeField] private Sprite alarmActive;
        [SerializeField] private Sprite routeSign;

        internal Sprite StickyLeft => stickyLeft;
        internal Sprite StickyMiddle => stickyMiddle;
        internal Sprite StickyRight => stickyRight;
        internal Sprite SpeedShoe => speedShoe;
        internal Sprite CheckpointInactive => checkpointInactive;
        internal Sprite CheckpointActive => checkpointActive;
        internal Sprite[] SwampFrames => swampFrames;
        internal Sprite[] BoostFrames => boostFrames;
        internal Sprite[] AnticipateFrames => anticipateFrames;
        internal AudioClip SpeedShoePickup => speedShoePickup;
        internal Sprite NightSky => nightSky;
        internal Sprite Moon => moon;
        internal Sprite ForestFar => forestFar;
        internal Sprite ForestMid => forestMid;
        internal Sprite CityFar => cityFar;
        internal Sprite CityMid => cityMid;
        internal Sprite DirtTile => dirtTile;
        internal Sprite DirtFill => dirtFill;
        internal Sprite AsphaltTile => asphaltTile;
        internal Sprite AsphaltFill => asphaltFill;
        internal Sprite Stump => stump;
        internal Sprite Stone => stone;
        internal Sprite Log => log;
        internal Sprite Culvert => culvert;
        internal Sprite Streetlight => streetlight;
        internal Sprite Fence => fence;
        internal Sprite RoadMarks => roadMarks;
        internal Sprite Brush => brush;
        internal Sprite AlarmIdle => alarmIdle;
        internal Sprite AlarmActive => alarmActive;
        internal Sprite RouteSign => routeSign;
    }
}
