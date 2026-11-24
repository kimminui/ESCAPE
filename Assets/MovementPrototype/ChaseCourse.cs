using UnityEngine;

namespace Escape.MovementPrototype
{
    public enum ChaseStage
    {
        Intake,
        LiftShaft,
        Filters
    }

    [DisallowMultipleComponent]
    public sealed class ChaseCourse : MonoBehaviour
    {
        // At 5.6 units/second each section takes 15 seconds. Each row is one minute of the run.
        private const float SectionLength = 84f;
        private static readonly int[] SectionOrder =
        {
            0, 1, 0, 2,
            1, 3, 2, 1,
            2, 4, 0, 3,
            4, 2, 5, 1,
            3, 5, 4, 6,
            5, 3, 6, 4,
            6, 5, 4, 6
        };

        // Offsets locate the centre of a crate, shutter or first tread inside the section.
        private static readonly Placement[][] IntakeSections =
        {
            new[] { Crate(12), Shutter(39), Crate(67) },
            new[] { Shutter(10), Crate(28), Stairs(54, 2) },
            new[] { Crate(8), Crate(22), Shutter(43), Crate(64) },
            new[] { Stairs(9, 2), Shutter(34), Crate(52), Shutter(67) },
            new[] { Crate(9), Shutter(21), Stairs(42, 3), Crate(70) },
            new[] { Shutter(10), Crate(20), Crate(34), Shutter(47), Stairs(62, 2) },
            new[] { Crate(8), Shutter(20), Stairs(34, 2), Shutter(54), Crate(66) }
        };

        private static readonly Placement[][] LiftShaftSections =
        {
            new[] { Stairs(12, 2), Stairs(38, 1), Stairs(59, 3) },
            new[] { Stairs(10, 1), Stairs(22, 1), Crate(36), Stairs(54, 3) },
            new[] { Stairs(8, 3), Stairs(31, 2), Shutter(52), Stairs(68, 1) },
            new[] { Stairs(10, 2), Stairs(27, 1), Stairs(42, 3), Stairs(62, 2) },
            new[] { Shutter(9), Stairs(22, 3), Stairs(43, 1), Crate(53), Stairs(66, 2) },
            new[] { Stairs(8, 1), Stairs(20, 2), Stairs(36, 3), Stairs(58, 2), Crate(73) },
            new[] { Stairs(8, 3), Stairs(29, 1), Stairs(42, 2), Shutter(56), Stairs(68, 3) }
        };

        private static readonly Placement[][] FilterSections =
        {
            new[] { Shutter(12), Crate(31), Shutter(52), Crate(67) },
            new[] { Crate(9), Shutter(24), Shutter(35), Crate(55), Shutter(72) },
            new[] { Shutter(10), Stairs(24, 2), Shutter(46), Crate(58), Shutter(71) },
            new[] { Crate(8), Shutter(19), Crate(32), Shutter(46), Shutter(56), Crate(69) },
            new[] { Shutter(8), Crate(19), Shutter(30), Stairs(44, 2), Shutter(65) },
            new[] { Shutter(8), Shutter(17), Crate(30), Shutter(42), Crate(54), Shutter(68) },
            new[] { Crate(8), Shutter(19), Shutter(28), Crate(40), Shutter(51), Stairs(65, 2) }
        };

        [SerializeField] private ChaseStage stage;
        [SerializeField] private Transform crate;
        [SerializeField] private Transform stairs;
        [SerializeField] private BoxCollider2D shutter;
        [SerializeField] private BoxCollider2D ground;
        [SerializeField] private SpriteRenderer foundation;
        [SerializeField] private Transform exit;
        [SerializeField] private PrototypePursuer pursuer;

        private enum Obstacle
        {
            Crate,
            Shutter,
            Stairs
        }

        private readonly struct Placement
        {
            internal readonly Obstacle Kind;
            internal readonly int Offset;
            internal readonly int Treads;

            internal Placement(Obstacle kind, int offset, int treads = 0)
            {
                Kind = kind;
                Offset = offset;
                Treads = treads;
            }
        }

        private static Placement Crate(int x) => new(Obstacle.Crate, x);
        private static Placement Shutter(int x) => new(Obstacle.Shutter, x);
        private static Placement Stairs(int x, int treads) => new(Obstacle.Stairs, x, treads);

        private void Awake()
        {
            if (TryGetComponent(out IntakeCourse intake))
            {
                intake.Build(crate, stairs, shutter, ground, foundation, exit, pursuer);
                return;
            }

            float finishX = SectionOrder.Length * SectionLength;
            SetLocalX(exit, finishX);
            ExtendFloor(finishX);

            Placement[][] sections = stage switch
            {
                ChaseStage.LiftShaft => LiftShaftSections,
                ChaseStage.Filters => FilterSections,
                _ => IntakeSections
            };

            for (int i = 0; i < SectionOrder.Length; i++)
            {
                foreach (Placement placement in sections[SectionOrder[i]])
                {
                    Place(placement, i * SectionLength + placement.Offset);
                }
            }

            // These authored objects also form the short prototype when this layout is disabled.
            crate.gameObject.SetActive(false);
            stairs.gameObject.SetActive(false);
            shutter.gameObject.SetActive(false);
        }

        private void Place(Placement placement, float x)
        {
            switch (placement.Kind)
            {
                case Obstacle.Crate:
                    SetLocalX(Instantiate(crate, transform), x);
                    break;
                case Obstacle.Shutter:
                    BoxCollider2D gate = Instantiate(shutter, transform);
                    SetLocalX(gate.transform, x);
                    pursuer.AddCourseShutter(gate);
                    break;
                case Obstacle.Stairs:
                    Transform flight = Instantiate(stairs, transform);
                    SetLocalX(flight, x - stairs.GetChild(0).localPosition.x);
                    for (int i = placement.Treads; i < flight.childCount; i++)
                    {
                        flight.GetChild(i).gameObject.SetActive(false);
                    }
                    break;
            }
        }

        private void ExtendFloor(float finishX)
        {
            // Short visual strips preserve the tiled mesh. A single collider avoids seams under the runner.
            float stripWidth = foundation.size.x;
            float firstCentre = foundation.transform.localPosition.x;
            float leftEdge = firstCentre - stripWidth * 0.5f;
            int stripCount = Mathf.CeilToInt((finishX + 16f - leftEdge) / stripWidth);
            for (int i = 1; i < stripCount; i++)
            {
                SpriteRenderer strip = Instantiate(foundation, transform);
                SetLocalX(strip.transform, firstCentre + stripWidth * i);
            }

            float width = stripCount * stripWidth;
            SetLocalX(ground.transform, leftEdge + width * 0.5f);
            ground.size = new Vector2(width, ground.size.y);
        }

        private static void SetLocalX(Transform target, float x)
        {
            Vector3 position = target.localPosition;
            position.x = x;
            target.localPosition = position;
        }
    }
}
