using System.Collections.Generic;
using UnityEngine;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ChaseCourse))]
    [DefaultExecutionOrder(100)]
    public sealed class IntakeCourse : MonoBehaviour
    {
        public const float CheckpointX = 513f;
        public const float DashX = 646f;
        public const float GateX = 786f;

        private const float StartEdge = -16f;
        private const float EndEdge = 812f;
        private const float WoodsStart = 60f;
        private const float OutskirtsStart = 298f;
        private const float AsphaltStart = 344f;
        private const float CulvertX = 397f;
        private const float TimedShutterX = 761f;
        private const float ShutterWarningRange = 10f;
        private const float ShutterWarnTime = 0.78f;
        private const float ShutterDropTime = 0.25f;
        private const float ShutterUp = 1.6f;
        private const float ShutterDown = 1f;
        private const float BackgroundBottom = -2.75f;

        private static readonly float[] StumpPositions = { 18f, 54f, 134f, 193f, 228f, 275f };
        private static readonly float[] LogPositions = { 110f, 165f, 250f, 286f };
        private static readonly float[] RoadBlockPositions = { 326f, 355f, 378f, 428f, 481f, 557f, 601f, 694f, 736f, 750f };
        private static readonly float[] RoadShutterPositions = { 450f, 578f, 670f, 714f };

        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private IntakeCourseArt art;

        private readonly List<IntakeSpeedShoe> shoes = new();
        private readonly List<(Transform Root, float FollowX, float FollowY)> parallaxLayers = new();
        private Material spriteMaterial;
        private SpriteRenderer checkpoint;
        private BoxCollider2D timedShutter;
        private Transform timedHousing;
        private SpriteRenderer alarm;
        private float warningTime;

        /// <summary>Intake 전용 코스를 공용 스테이지의 바닥과 충돌체 규격으로 구성한다.</summary>
        /// <param name="crate">점프 장애물 원형.</param>
        /// <param name="stairs">계단 원형.</param>
        /// <param name="shutter">낮은 장애물 원형.</param>
        /// <param name="ground">러너와 추격자가 딛는 연속 바닥.</param>
        /// <param name="foundation">바닥과 배경 스프라이트의 렌더링 기준.</param>
        /// <param name="exit">완주 충돌체.</param>
        /// <param name="pursuer">낮은 장애물을 등록할 추격자.</param>
        internal void Build(Transform crate, Transform stairs, BoxCollider2D shutter, BoxCollider2D ground,
            SpriteRenderer foundation, Transform exit, PrototypePursuer pursuer)
        {
            spriteMaterial = foundation.sharedMaterial;
            float width = EndEdge - StartEdge;
            ground.transform.localPosition = new Vector3(StartEdge + width * 0.5f, -1f);
            ground.size = new Vector2(width, ground.size.y);
            foundation.gameObject.SetActive(false);
            AddFloor(art.DirtTile, art.DirtFill, StartEdge, AsphaltStart);
            AddFloor(art.AsphaltTile, art.AsphaltFill, AsphaltStart, EndEdge);
            AddBackdrop();

            runner.ConfigureIntakeEffects(art.SwampFrames, art.BoostFrames);
            pursuer.ConfigureIntakePursuit(DashX, art.AnticipateFrames);

            AddSwamp(31f, 34f);
            AddShoe(39f, 0.48f);
            AddSwamp(72f, 81f);
            AddSolid("Dry Stepping Stone", art.Stone, new Vector2(76.2f, 0f), new Vector2(1.25f, 0.46875f));
            foreach (float x in StumpPositions)
            {
                AddSolid("Jump Stump", art.Stump, new Vector2(x, 0f), new Vector2(0.72f, 0.84375f));
            }

            foreach (float x in LogPositions)
            {
                BoxCollider2D log = CopyShutter(shutter, x);
                log.name = "Low Log";
                log.GetComponent<SpriteRenderer>().sprite = art.Log;
                log.transform.GetChild(0).gameObject.SetActive(false);
                pursuer.AddCourseShutter(log);
            }

            AddCulvert(pursuer);
            foreach (float x in RoadBlockPositions)
            {
                Transform block = Instantiate(crate, transform);
                block.name = "Road Block";
                block.localPosition = new Vector3(x, 0f);
            }

            foreach (float x in RoadShutterPositions)
            {
                pursuer.AddCourseShutter(CopyShutter(shutter, x));
            }

            AddShoe(532f, 0.48f);
            AddShoe(538f, 0.48f);
            AddSwamp(539f, 542f);
            timedShutter = CopyShutter(shutter, TimedShutterX);
            timedShutter.name = "Warning Shutter";
            timedHousing = timedShutter.transform.GetChild(0);
            alarm = AddSprite("Shutter Alarm", art.AlarmIdle, new Vector2(TimedShutterX, 2.55f), 6);
            pursuer.AddCourseShutter(timedShutter);
            MoveTimedShutter(ShutterUp);

            checkpoint = AddSprite("City Checkpoint", art.CheckpointInactive, new Vector2(CheckpointX, 0f), -1);
            exit.localPosition = new Vector3(GateX + 1.4f, 0f);
            exit.name = "Iron Gate Completion";
            exit.GetComponent<SpriteRenderer>().enabled = false;
            exit.GetComponent<PrototypeExit>().UseIntakeFinish();
            crate.gameObject.SetActive(false);
            stairs.gameObject.SetActive(false);
            shutter.gameObject.SetActive(false);
        }

        /// <summary>재출발 지점부터 지나갈 신발을 다시 획득할 수 있게 한다.</summary>
        /// <param name="startX">재출발하는 월드 X 좌표.</param>
        internal void RestorePickupsFrom(float startX)
        {
            foreach (IntakeSpeedShoe shoe in shoes)
            {
                if (shoe.transform.position.x >= startX)
                {
                    shoe.Restore();
                }
            }

            warningTime = 0f;
            alarm.sprite = art.AlarmIdle;
            MoveTimedShutter(ShutterUp);
        }

        /// <summary>도시 입구 표지의 체크포인트 활성 상태를 표시한다.</summary>
        /// <param name="active">이번 주행에서 체크포인트를 통과했는지 여부.</param>
        internal void SetCheckpointActive(bool active)
        {
            checkpoint.sprite = active ? art.CheckpointActive : art.CheckpointInactive;
        }

        /// <summary>러너의 현재 위치에 해당하는 진행 구역 이름을 반환한다.</summary>
        /// <param name="x">러너의 월드 X 좌표.</param>
        /// <returns>진행 화면에 표시할 구역 이름.</returns>
        internal string GetAreaName(float x)
        {
            return x switch
            {
                >= CheckpointX => "CITY ALLEYS",
                >= OutskirtsStart => "OUTSKIRTS",
                >= WoodsStart => "DEEP WOODS",
                _ => "CAMPSITE"
            };
        }

        private void AddSwamp(float left, float right)
        {
            Color mud = new(0.87f, 0.91f, 0.69f);
            AddSprite("Swamp Left", art.StickyLeft, new Vector2(left + 0.5f, 0f), 2).color = mud;
            AddTiledSprite("Swamp Middle", art.StickyMiddle, new Vector2((left + right) * 0.5f, 0f),
                new Vector2(right - left - 2f, 1f), 2).color = mud;
            AddSprite("Swamp Right", art.StickyRight, new Vector2(right - 0.5f, 0f), 2).color = mud;
            runner.AddIntakeSwamp(new Bounds(transform.TransformPoint(new Vector3((left + right) * 0.5f, -0.5f)),
                new Vector3(right - left, 1f)));
        }

        private void AddShoe(float x, float y)
        {
            SpriteRenderer sprite = AddSprite("Speed Shoe", art.SpeedShoe, new Vector2(x, y), 5);
            BoxCollider2D trigger = sprite.gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(0.62f, 0.58f);
            IntakeSpeedShoe shoe = sprite.gameObject.AddComponent<IntakeSpeedShoe>();
            shoe.Configure(runner, art.SpeedShoePickup);
            shoes.Add(shoe);
        }

        private void AddCulvert(PrototypePursuer pursuer)
        {
            const float bottom = 1f;
            const float height = 0.5625f;
            Vector2 size = new(8f, height);
            SpriteRenderer slab = AddTiledSprite("Culvert Split Route", art.Culvert, new Vector2(CulvertX, bottom), size, 3);
            BoxCollider2D bridge = slab.gameObject.AddComponent<BoxCollider2D>();
            bridge.size = size;
            bridge.offset = new Vector2(0f, height * 0.5f);
            pursuer.AddCourseShutter(bridge);
            AddSprite("Culvert Route Sign", art.RouteSign, new Vector2(CulvertX - 9f, 0f), -1);
            AddShoe(CulvertX + 1.25f, bottom + height + 0.42f);
        }

        private void AddSolid(string name, Sprite sprite, Vector2 position, Vector2 size)
        {
            SpriteRenderer renderer = AddSprite(name, sprite, position, 3);
            BoxCollider2D collider = renderer.gameObject.AddComponent<BoxCollider2D>();
            collider.size = size;
            collider.offset = new Vector2(0f, size.y * 0.5f);
        }

        private BoxCollider2D CopyShutter(BoxCollider2D source, float x)
        {
            BoxCollider2D shutter = Instantiate(source, transform);
            shutter.transform.localPosition = new Vector3(x, ShutterDown);
            return shutter;
        }

        private void FixedUpdate()
        {
            if (timedShutter == null || !runner.IsRunning || runner.transform.position.x < TimedShutterX - ShutterWarningRange)
            {
                return;
            }

            warningTime = Mathf.Min(ShutterWarnTime + ShutterDropTime, warningTime + Time.fixedDeltaTime);
            bool blinking = warningTime < ShutterWarnTime;
            bool lit = !blinking || Mathf.FloorToInt(warningTime * 12f) % 2 == 0;
            alarm.sprite = lit ? art.AlarmActive : art.AlarmIdle;
            float drop = Mathf.Clamp01((warningTime - ShutterWarnTime) / ShutterDropTime);
            MoveTimedShutter(Mathf.Lerp(ShutterUp, ShutterDown, drop));
        }

        private void MoveTimedShutter(float y)
        {
            timedShutter.transform.localPosition = new Vector3(TimedShutterX, y);
            timedHousing.localPosition = new Vector3(0f, 2f - y);
        }

        private void AddFloor(Sprite surface, Sprite fill, float left, float right)
        {
            const float stripWidth = 48f;
            for (float x = left; x < right; x += stripWidth)
            {
                float width = Mathf.Min(stripWidth, right - x);
                float centre = x + width * 0.5f;
                AddTiledSprite("Course Surface", surface, new Vector2(centre, 0f), new Vector2(width, 1f), 0);
                AddTiledSprite("Course Foundation", fill, new Vector2(centre, -1f), new Vector2(width, 4f), 0);
            }
        }

        private void AddBackdrop()
        {
            // The rig's two industrial layers follow its camera as children in the other stages.
            foreach (SpriteRenderer renderer in viewCamera.GetComponentsInChildren<SpriteRenderer>())
            {
                renderer.enabled = false;
            }

            Transform sky = AddPlane("Night Sky", 0.9f, 0.55f);
            AddSceneryStrip(sky, art.NightSky, -20f, EndEdge, 0.9f, -30);
            Transform moon = AddPlane("Moon", 0.991f, 0.6f);
            AddSprite("Moon", art.Moon, new Vector2(-2.5f, 5.25f), -29, moon);

            Transform far = AddPlane("Distant Landscape", 0.72f, 0.35f);
            AddSceneryStrip(far, art.ForestFar, -35f, OutskirtsStart + 45f, 0.72f, -26);
            AddSceneryStrip(far, art.CityFar, OutskirtsStart + 17f, EndEdge, 0.72f, -25);
            Transform middle = AddPlane("Middle Landscape", 0.36f, 0.18f);
            AddSceneryStrip(middle, art.ForestMid, -30f, OutskirtsStart + 35f, 0.36f, -22);
            AddSceneryStrip(middle, art.CityMid, CheckpointX - 85f, EndEdge, 0.36f, -21);

            Transform near = AddPlane("Foreground Brush", -0.075f, 0f);
            for (float x = -13f; x < OutskirtsStart + 24f; x += 10f)
            {
                float placement = x * 1.075f;
                AddSprite("Foreground Brush", art.Brush, new Vector2(placement, -0.84f), 9, near);
            }

            AddSprite("First Streetlight", art.Streetlight, new Vector2(262f, 0f), -5);
            for (float x = OutskirtsStart + 2f; x < EndEdge; x += 22f)
            {
                AddSprite("Streetlight", art.Streetlight, new Vector2(x, 0f), -5);
                AddTiledSprite("Wire Fence", art.Fence, new Vector2(x + 4.5f, 0f), new Vector2(12f, 2.25f), -9);
            }

            for (float x = AsphaltStart + 1f; x < EndEdge; x += 4f)
            {
                AddSprite("Road Marking", art.RoadMarks, new Vector2(x, 0f), 1);
            }
        }

        private Transform AddPlane(string name, float followX, float followY)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(transform, false);
            parallaxLayers.Add((root, followX, followY));
            return root;
        }

        private void AddSceneryStrip(Transform layer, Sprite sprite, float left, float right, float followX, int sortingOrder)
        {
            float width = sprite.rect.width / sprite.pixelsPerUnit;
            // Anchors are in camera distance so the regions still meet at the right course positions.
            float first = left * (1f - followX) - width;
            float last = right * (1f - followX) + width;
            for (float x = first; x < last; x += width)
            {
                AddSprite(sprite.name, sprite, new Vector2(x + width * 0.5f, BackgroundBottom), sortingOrder, layer);
            }
        }

        private void LateUpdate()
        {
            Vector3 view = viewCamera.transform.position;
            foreach ((Transform root, float followX, float followY) in parallaxLayers)
            {
                root.localPosition = new Vector3(view.x * followX, (view.y - 2.15f) * followY);
            }
        }

        private SpriteRenderer AddTiledSprite(string name, Sprite sprite, Vector2 position, Vector2 size, int sortingOrder)
        {
            SpriteRenderer renderer = AddSprite(name, sprite, position, sortingOrder);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = size;
            return renderer;
        }

        private SpriteRenderer AddSprite(string name, Sprite sprite, Vector2 position, int sortingOrder, Transform parent = null)
        {
            GameObject child = new(name);
            child.transform.SetParent(parent == null ? transform : parent, false);
            child.transform.localPosition = position;
            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = spriteMaterial;
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }
    }
}
