using System;
using System.Collections.Generic;
using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>
    /// Intake의 숲 야영지에서 도시 골목까지 이어지는 단일 추격 코스를 배치한다. 숲·깊은 숲·도시 외곽·도시 골목 순서로
    /// 장애물, 늪, 속도 신발, 갈림길, 체크포인트, 돌진 지점과 마지막 철문을 둔다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ForestChaseCourse : MonoBehaviour
    {
        // At 5.6 units/second the run from the first step to the gate takes about two minutes.
        private const float GateX = 664f;
        private const float StripWidth = 16f;
        private const int GroundOrder = 0;
        private const int ObstacleOrder = 2;
        private const int SwampOrder = 1;
        private const int PropOrder = -4;

        [Serializable]
        public sealed class GroundStyle
        {
            public float startX;
            public Sprite top;
            public Sprite fill;
        }

        [Serializable]
        public sealed class Kit
        {
            public Sprite stump;
            public Sprite barrier;
            public Sprite log;
            public Sprite logCover;
            public Sprite shutter;
            public Sprite shutterCover;
            public Sprite platform;
            public Sprite slab;
            public Sprite drain;
            public Sprite swampLeft;
            public Sprite swampMiddle;
            public Sprite swampRight;
            public Sprite lampOff;
            public Sprite lampOn;
            public Sprite shoe;
            public Sprite checkpointOff;
            public Sprite checkpointOn;
            public Sprite streetLight;
            public Sprite fence;
        }

        private enum Kind
        {
            Stump,
            Barrier,
            Log,
            Shutter,
            Platform,
            Swamp,
            Shoe,
            Drain,
            Checkpoint,
            Charge,
            StreetLight,
            Fence
        }

        private readonly struct Item
        {
            internal readonly Kind Kind;
            internal readonly float X;
            internal readonly float A;
            internal readonly float B;

            internal Item(Kind kind, float x, float a = 0f, float b = 0f)
            {
                Kind = kind;
                X = x;
                A = a;
                B = b;
            }
        }

        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private PrototypePursuer pursuer;
        [SerializeField] private ChaseRunSession session;
        [SerializeField] private BoxCollider2D ground;
        [SerializeField] private SpriteRenderer foundation;
        [SerializeField] private SpriteRenderer groundSurface;
        [SerializeField] private Transform gate;
        [SerializeField] private AudioSource soundSource;
        [SerializeField] private AudioClip shoeClip;
        [SerializeField] private AudioClip checkpointClip;
        [SerializeField] private GroundStyle[] groundStyles = Array.Empty<GroundStyle>();
        [SerializeField] private Kit kit = new();
        [Tooltip("코스를 배치하면서 숨길 기존 시제품 오브젝트.")]
        [SerializeField] private GameObject[] replacedObjects = Array.Empty<GameObject>();

        private PhysicsMaterial2D surface;

        /// <summary>마지막 철문의 월드 X.</summary>
        public static float FinishX => GateX;

        private static IEnumerable<Item> Layout()
        {
            // Camp: three seconds of flat ground, then stumps teach the jump before the first short swamp.
            yield return new Item(Kind.Stump, 22f);
            yield return new Item(Kind.Stump, 34f);
            yield return new Item(Kind.Swamp, 44f, 47f);
            // The shoe sits on flat ground far enough past the swamp to reach even after stepping in.
            yield return new Item(Kind.Shoe, 57f, 0.55f);
            yield return new Item(Kind.Stump, 68f);
            yield return new Item(Kind.Log, 82f);
            yield return new Item(Kind.Stump, 94f);

            // Deep forest: a long swamp with dry platforms. Missing one leaves the runner in the mud but a jump gets out.
            yield return new Item(Kind.Swamp, 104f, 117f);
            yield return new Item(Kind.Platform, 106.5f, 3f, 1f);
            yield return new Item(Kind.Platform, 112.5f, 3f, 1f);
            yield return new Item(Kind.Log, 130f);
            yield return new Item(Kind.Stump, 142f);
            yield return new Item(Kind.Stump, 148f);
            yield return new Item(Kind.Platform, 160f, 4f, 1f);
            yield return new Item(Kind.Platform, 164f, 4f, 2f);
            yield return new Item(Kind.Log, 180f);
            yield return new Item(Kind.Swamp, 192f, 195.5f);
            yield return new Item(Kind.Stump, 203f);
            yield return new Item(Kind.Shoe, 212f, 0.55f);
            yield return new Item(Kind.Log, 224f);
            yield return new Item(Kind.Stump, 236f);
            yield return new Item(Kind.Log, 248f);
            yield return new Item(Kind.Swamp, 259f, 262.5f);
            yield return new Item(Kind.Stump, 272f);
            yield return new Item(Kind.Stump, 282f);

            // Outskirts: street lights appear between the last trees and the path turns into a drainage road.
            for (float x = 292f; x < 460f; x += 22f)
            {
                yield return new Item(Kind.StreetLight, x);
            }

            for (float x = 318f; x < 450f; x += 6f)
            {
                yield return new Item(Kind.Fence, x);
            }

            yield return new Item(Kind.Barrier, 302f);
            yield return new Item(Kind.Barrier, 316f);
            yield return new Item(Kind.Log, 330f);
            yield return new Item(Kind.Barrier, 344f);
            // Fork: slide through the drain below, or step up and jump onto the slab for the second shoe. Both merge after it.
            yield return new Item(Kind.Platform, 361.5f, 3f, 1f);
            yield return new Item(Kind.Drain, 365.5f, 385.5f);
            yield return new Item(Kind.Shoe, 376f, 2.6f);
            yield return new Item(Kind.Barrier, 400f);
            yield return new Item(Kind.Shutter, 414f);
            yield return new Item(Kind.Barrier, 428f);
            yield return new Item(Kind.Barrier, 440f);
            yield return new Item(Kind.Checkpoint, 454f);

            // City alley: an open road for the announced charge, then shutters with warning lamps and back-to-back combos.
            yield return new Item(Kind.Charge, 470f);
            yield return new Item(Kind.Shutter, 512f);
            yield return new Item(Kind.Barrier, 524f);
            yield return new Item(Kind.Shutter, 536f);
            yield return new Item(Kind.Barrier, 550f);
            yield return new Item(Kind.Shutter, 558f);
            yield return new Item(Kind.Barrier, 574f);
            yield return new Item(Kind.Shutter, 581f);
            yield return new Item(Kind.Platform, 594f, 3f, 1f);
            yield return new Item(Kind.Shutter, 604f);
            yield return new Item(Kind.Barrier, 618f);
            yield return new Item(Kind.Shutter, 630f);
            yield return new Item(Kind.Barrier, 643f);
            yield return new Item(Kind.Shutter, 651f);
        }

        private void Awake()
        {
            surface = ground.sharedMaterial;
            foreach (GameObject replaced in replacedObjects)
            {
                if (replaced != null)
                {
                    replaced.SetActive(false);
                }
            }

            BuildGround(GateX + 40f);
            var items = new List<Item>(Layout());
            // The pursuer slides under shutters in the order it meets them, so build from left to right.
            items.Sort((a, b) => a.X.CompareTo(b.X));
            foreach (Item item in items)
            {
                Place(item);
            }

            SetLocalX(gate, GateX);
        }

        private void BuildGround(float endX)
        {
            float leftEdge = foundation.transform.position.x - foundation.size.x * 0.5f;
            int strips = Mathf.CeilToInt((endX - leftEdge) / StripWidth);
            for (int i = 0; i < strips; i++)
            {
                float centre = leftEdge + StripWidth * (i + 0.5f);
                SpriteRenderer fill = i == 0 ? foundation : Instantiate(foundation, foundation.transform.parent);
                SpriteRenderer top = i == 0 ? groundSurface : fill.transform.GetChild(0).GetComponent<SpriteRenderer>();
                fill.size = new Vector2(StripWidth, fill.size.y);
                top.size = new Vector2(StripWidth, top.size.y);
                SetLocalX(fill.transform, centre);
                GroundStyle style = GetGroundStyle(centre);
                if (style != null)
                {
                    fill.sprite = style.fill;
                    top.sprite = style.top;
                }
            }

            // A single collider avoids seams under the runner.
            float width = strips * StripWidth;
            SetLocalX(ground.transform, leftEdge + width * 0.5f);
            ground.size = new Vector2(width, ground.size.y);
        }

        private GroundStyle GetGroundStyle(float x)
        {
            GroundStyle chosen = null;
            foreach (GroundStyle style in groundStyles)
            {
                if (x >= style.startX)
                {
                    chosen = style;
                }
            }

            return chosen;
        }

        private void Place(Item item)
        {
            switch (item.Kind)
            {
                case Kind.Stump:
                    Solid("Stump", kit.stump, item.X, 0f, new Vector2(1f, 1f));
                    break;
                case Kind.Barrier:
                    Solid("Barrier", kit.barrier, item.X, 0f, new Vector2(1f, 1f));
                    break;
                case Kind.Log:
                    pursuer.AddCourseShutter(SlideGate("Low Log", kit.log, kit.logCover, item.X, false));
                    break;
                case Kind.Shutter:
                    pursuer.AddCourseShutter(SlideGate("Shutter", kit.shutter, kit.shutterCover, item.X, true));
                    break;
                case Kind.Platform:
                    Solid("Dry Platform", kit.platform, item.X, 0f, new Vector2(item.A, item.B), tiled: true);
                    break;
                case Kind.Swamp:
                    Swamp(item.X, item.A);
                    break;
                case Kind.Shoe:
                    Shoe(item.X, item.A);
                    break;
                case Kind.Drain:
                    pursuer.AddCourseShutter(Drain(item.X, item.A));
                    break;
                case Kind.Checkpoint:
                    Checkpoint(item.X);
                    break;
                case Kind.Charge:
                    var charge = Trigger("Charge Point", item.X, new Vector2(0.5f, 12f)).gameObject.AddComponent<ChargeTrigger>();
                    charge.Configure(pursuer, 0.9f, 0.8f, 1.6f);
                    break;
                case Kind.StreetLight:
                    Decoration("Street Light", kit.streetLight, item.X, PropOrder);
                    break;
                case Kind.Fence:
                    Decoration("Fence", kit.fence, item.X, PropOrder - 1);
                    break;
            }
        }

        private BoxCollider2D Solid(string label, Sprite sprite, float x, float y, Vector2 size, bool tiled = false)
        {
            SpriteRenderer body = Decoration(label, sprite, x, ObstacleOrder, y);
            if (tiled)
            {
                body.drawMode = SpriteDrawMode.Tiled;
                body.size = size;
            }

            var box = body.gameObject.AddComponent<BoxCollider2D>();
            box.size = size;
            box.offset = new Vector2(0f, size.y * 0.5f);
            box.sharedMaterial = surface;
            return box;
        }

        private BoxCollider2D SlideGate(string label, Sprite bar, Sprite cover, float x, bool lamp)
        {
            // The bar leaves one unit of headroom, and the cover above it reaches past a double jump so sliding is the only way through.
            BoxCollider2D gateBar = Solid(label, bar, x, 1f, new Vector2(3f, 1f));
            BoxCollider2D housing = Solid(label + " Cover", cover, x, 2f, new Vector2(3f, 5f), tiled: true);
            housing.transform.SetParent(gateBar.transform, true);
            if (lamp)
            {
                SpriteRenderer light = Decoration("Warning Lamp", kit.lampOff, x - 1.7f, ObstacleOrder + 1, 2.2f);
                light.transform.SetParent(gateBar.transform, true);
                light.gameObject.AddComponent<ShutterWarningLight>().Configure(runner, kit.lampOff, kit.lampOn);
            }

            return gateBar;
        }

        private void Swamp(float startX, float endX)
        {
            var root = new GameObject("Swamp").transform;
            root.SetParent(transform, false);
            SetLocalX(root, (startX + endX) * 0.5f);
            int tiles = Mathf.Max(2, Mathf.RoundToInt(endX - startX));
            for (int i = 0; i < tiles; i++)
            {
                Sprite sprite = i == 0 ? kit.swampLeft : i == tiles - 1 ? kit.swampRight : kit.swampMiddle;
                SpriteRenderer tile = Decoration("Swamp Tile", sprite, startX + i + 0.5f, SwampOrder);
                tile.transform.SetParent(root, true);
            }

            // The trigger covers the sole only at ground height, so dry platforms above it stay fast.
            var area = root.gameObject.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(endX - startX, 0.4f);
            area.offset = new Vector2(0f, 0.1f);
            root.gameObject.AddComponent<SwampSurface>();
        }

        private void Shoe(float x, float height)
        {
            SpriteRenderer pickup = Decoration("Speed Shoe", kit.shoe, x, ObstacleOrder + 1, height);
            var area = pickup.gameObject.AddComponent<CircleCollider2D>();
            area.isTrigger = true;
            area.radius = 0.55f;
            pickup.gameObject.AddComponent<SpeedShoePickup>().Configure(soundSource, shoeClip);
        }

        private BoxCollider2D Drain(float startX, float endX)
        {
            float width = endX - startX;
            float centre = (startX + endX) * 0.5f;
            SpriteRenderer culvert = Decoration("Drain", kit.drain, centre, SwampOrder);
            culvert.drawMode = SpriteDrawMode.Tiled;
            culvert.size = new Vector2(width, 1f);
            // The slab is both the ceiling of the slide path below and the floor of the jump path above.
            return Solid("Drain Slab", kit.slab, centre, 1f, new Vector2(width, 1f), tiled: true);
        }

        private void Checkpoint(float x)
        {
            SpriteRenderer marker = Decoration("Checkpoint", kit.checkpointOff, x, PropOrder + 2);
            var area = marker.gameObject.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(1f, 12f);
            area.offset = new Vector2(0f, 6f);
            marker.gameObject.AddComponent<ChaseCheckpoint>().Configure(session, marker, kit.checkpointOn, soundSource, checkpointClip);
        }

        private BoxCollider2D Trigger(string label, float x, Vector2 size)
        {
            var area = new GameObject(label).AddComponent<BoxCollider2D>();
            area.transform.SetParent(transform, false);
            area.transform.localPosition = new Vector3(x, 0f, 0f);
            area.isTrigger = true;
            area.size = size;
            area.offset = new Vector2(0f, size.y * 0.5f);
            return area;
        }

        private SpriteRenderer Decoration(string label, Sprite sprite, float x, int order, float y = 0f)
        {
            var renderer = new GameObject(label).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.transform.localPosition = new Vector3(x, y, 0f);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static void SetLocalX(Transform target, float x)
        {
            Vector3 position = target.localPosition;
            position.x = x;
            target.localPosition = position;
        }
    }
}
