using System.Collections.Generic;
using Semicolon.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Semicolon.Games.JumpMap
{
    internal sealed class JumpMapAssistanceRoute
    {
        internal readonly struct Station
        {
            public readonly Collider From, To;
            public readonly Vector3 Anchor, Direction;
            public readonly float Gap, Scale;
            public readonly bool RequiresHelp;
            public Station(Collider from, Collider to, Vector3 anchor, Vector3 direction, float gap, float rise)
            {
                From = from;
                To = to;
                Anchor = anchor;
                Direction = direction;
                Gap = gap;
                Scale = Mathf.Clamp(gap * .95f, 4.5f, 6f);
                RequiresHelp = rise >= 1.2f || gap >= 3.2f || (rise > .85f && gap > 2.8f);
            }
        }

        private readonly List<Station> stations = new();
        private static readonly float[] ViewAngles = { 0f, 15f, -15f, 30f, -30f, 180f, 165f, 195f, 150f, 210f };
        private static readonly float[] ViewHeights = { 0f, .65f, -.45f };
        private Bounds towerBounds;
        private bool hasTower;
        public int Count => stations.Count;
        public Station this[int index] => stations[index];
        public Collider TopLanding { get; private set; }

        public void FindTower(Scene scene)
        {
            hasTower = false;
            TopLanding = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Tower Foundation")
                {
                    var floor = root.transform.Find("Ground Floor")?.GetComponent<Collider>();
                    if (floor)
                    {
                        towerBounds = floor.bounds;
                        hasTower = true;
                    }
                    TopLanding = root.transform.Find("Top Landing")?.GetComponent<Collider>();
                    break;
                }
        }

        public void Build(Scene scene)
        {
            stations.Clear();
            FindTower(scene);
            Collider start = FindPlatform(scene, "Start");
            Collider finish = FindPlatform(scene, "Finish Island");
            Collider previous = start;
            if (start && finish)
            {
                stations.Add(Between(start, finish));
                previous = finish;
            }
            Transform course = null;
            Collider towerFloor = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Tower Foundation")
                {
                    course = root.transform.Find("Course");
                    towerFloor = root.transform.Find("Ground Floor")?.GetComponent<Collider>();
                    break;
                }
            if (!course) return;
            if (!previous && towerFloor) previous = towerFloor;
            var remaining = new List<Collider>();
            foreach (var platform in course.GetComponentsInChildren<Collider>())
            {
                if (!platform.enabled || platform.isTrigger) continue;
                if (!remaining.Exists(existing => SamePlatform(existing, platform))) remaining.Add(platform);
            }
            // Order landings by height and use distance to resolve landings at the same height.
            while (remaining.Count > 0)
            {
                float lowest = float.PositiveInfinity;
                foreach (var candidate in remaining) lowest = Mathf.Min(lowest, candidate.bounds.max.y);
                Collider next = null;
                float nearest = float.PositiveInfinity;
                foreach (var candidate in remaining)
                {
                    if (candidate.bounds.max.y > lowest + .12f) continue;
                    float distance = previous ? (candidate.bounds.center - previous.bounds.center).sqrMagnitude : 0f;
                    if (distance < nearest) { nearest = distance; next = candidate; }
                }
                if (previous)
                {
                    if (towerFloor && (previous == finish || previous == towerFloor)) stations.Add(FromTowerFloor(previous, towerFloor, next));
                    else stations.Add(Between(previous, next));
                }
                previous = next;
                remaining.Remove(next);
            }
            if (previous && TopLanding && !SamePlatform(previous, TopLanding)) stations.Add(Between(previous, TopLanding));
        }

        public static bool SamePlatform(Collider a, Collider b)
        {
            if (!a || !b) return false;
            return a == b || ((a.bounds.center - b.bounds.center).sqrMagnitude < .0001f &&
                              (a.bounds.size - b.bounds.size).sqrMagnitude < .0001f);
        }

        public int FindOutgoing(Collider ground)
        {
            if (!ground) return -1;
            for (int i = 0; i < stations.Count; i++)
                if (SamePlatform(stations[i].From, ground)) return i;
            return -1;
        }

        public Vector3 DirectionFrom(int index, Vector3 feet)
        {
            Vector3 direction = Vector3.ProjectOnPlane(stations[index].To.bounds.center-feet,Vector3.up);
            return direction.sqrMagnitude>.01f ? direction.normalized : stations[index].Direction;
        }

        public static bool IsBesidePath(Vector3 eye, Vector3 feet, Vector3 direction)
        {
            direction=Vector3.ProjectOnPlane(direction,Vector3.up).normalized;
            if(direction.sqrMagnitude<.001f)direction=Vector3.forward;
            Vector3 offset=Vector3.ProjectOnPlane(eye-feet,Vector3.up);
            float lateral=Mathf.Abs(Vector3.Dot(offset,Vector3.Cross(Vector3.up,direction)));
            float along=Mathf.Abs(Vector3.Dot(offset,direction));
            // Measure the final position, including corrections made for the tower walls.
            return lateral>=1.2f && along<=lateral*.65f;
        }

        private static Collider FindPlatform(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == name) return root.GetComponent<Collider>();
            return null;
        }

        private static float SurfaceHeight(Collider platform, Vector3 point)
        {
            Bounds bounds = platform.bounds;
            point = Vector3.Lerp(point, bounds.center, .025f);
            point.y = bounds.max.y + .5f;
            return platform.Raycast(new Ray(point, Vector3.down), out var hit, bounds.size.y + 1f) ? hit.point.y : bounds.max.y;
        }

        private static Station Between(Collider from, Collider to)
        {
            Bounds a = from.bounds, b = to.bounds;
            Vector3 p = a.ClosestPoint(b.center), q = b.ClosestPoint(a.center);
            p.y = SurfaceHeight(from, p);
            q.y = SurfaceHeight(to, q);
            Vector3 direction = Vector3.ProjectOnPlane(q - p, Vector3.up);
            if (direction.sqrMagnitude < .01f) direction = Vector3.ProjectOnPlane(b.center - a.center, Vector3.up);
            if (direction.sqrMagnitude < .001f) direction = Vector3.forward;
            float dx = Mathf.Max(0f, Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x));
            float dz = Mathf.Max(0f, Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z));
            return new Station(from, to, (p + q) * .5f, direction.normalized, Mathf.Sqrt(dx * dx + dz * dz), q.y - p.y);
        }

        private static Station FromTowerFloor(Collider from, Collider floor, Collider to)
        {
            Bounds ground = floor.bounds, target = to.bounds;
            Vector3 edge = target.ClosestPoint(ground.center);
            edge.y = SurfaceHeight(to, edge);
            Vector3 direction = Vector3.ProjectOnPlane(edge - ground.center, Vector3.up).normalized;
            if (direction.sqrMagnitude < .001f) direction = Vector3.forward;
            Vector3 approach = ground.ClosestPoint(edge - direction * 1.5f);
            approach.y = ground.max.y;
            return new Station(from, to, (approach + edge) * .5f, direction, 0f, edge.y - approach.y);
        }

        public bool InsideTower(Vector3 point) => hasTower && point.x >= towerBounds.min.x && point.x <= towerBounds.max.x &&
            point.z >= towerBounds.min.z && point.z <= towerBounds.max.z;

        public Vector3 ClampEye(Vector3 eye, Vector3 reference)
        {
            if (!InsideTower(reference)) return eye;
            // The floor includes the outer half-metre walls. Reserve clearance inside them.
            eye.x = Mathf.Clamp(eye.x, towerBounds.min.x + 1f, towerBounds.max.x - 1f);
            eye.z = Mathf.Clamp(eye.z, towerBounds.min.z + 1f, towerBounds.max.z - 1f);
            return eye;
        }

        private static bool Visible(Vector3 eye, Vector3 point)
        {
            Vector3 delta = point - eye;
            if (!Physics.Raycast(eye, delta.normalized, out var hit, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            var player = hit.collider.GetComponentInParent<CoopPlayer>();
            return (player != null && player.Role == CoopPlayer.PlayerRole.PC) || hit.distance >= delta.magnitude - .12f;
        }

        public bool IsSafeView(Vector3 eye, Vector3 feet)
        {
            if ((ClampEye(eye, feet) - eye).sqrMagnitude > .0001f) return false;
            if (Physics.CheckSphere(eye, .25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            return Visible(eye, feet + Vector3.up * 1.1f);
        }

        public bool TryView(Vector3 anchor, Vector3 direction, Vector3 feet, float scale, bool helping, out Vector3 eye, out Quaternion rotation)
        {
            direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            if (direction.sqrMagnitude < .001f) direction = Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            Vector3 inward = Vector3.ProjectOnPlane(towerBounds.center - feet, Vector3.up);
            // The final run heads through the centre. Stay broadside there.
            bool central = hasTower && (inward.magnitude < 4f ||
                (TopLanding && feet.y >= TopLanding.bounds.max.y - 9f));
            // Keep the same side across the centre line even if the PC lands slightly off centre.
            if (!central && Vector3.Dot(inward, side) < 0f) side = -side;
            Vector3 preferred = side;
            if (hasTower && !central)
                preferred = Vector3.RotateTowards(side, inward.normalized, 30f * Mathf.Deg2Rad, 0f);
            Vector3 player = feet + Vector3.up * 1.1f;
            Vector3 focus = helping ? anchor + Vector3.up * .3f : player;
            if (TryAround(preferred, direction, feet, focus, scale, out eye) ||
                (helping && TryAround(preferred, direction, feet, player, scale, out eye)))
            {
                rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(feet - eye, Vector3.up), Vector3.up);
                return true;
            }
            rotation = Quaternion.identity;
            return false;
        }

        private bool TryAround(Vector3 side, Vector3 direction, Vector3 feet, Vector3 focus, float scale, out Vector3 eye)
        {
            float height = Mathf.Max(1.5f, scale * .36f);
            for (float distance = 2.7f; distance >= 1.1f; distance -= .4f)
                foreach (float angle in ViewAngles)
                    foreach (float vertical in ViewHeights)
                    {
                        Vector3 candidate = ClampEye(feet + Vector3.up * (height + vertical) +
                            Quaternion.Euler(0f, angle, 0f) * side * distance, feet);
                        if (Vector3.ProjectOnPlane(candidate-feet,Vector3.up).magnitude < distance - .15f) continue;
                        if (!IsBesidePath(candidate,feet,direction) || !IsSafeView(candidate, feet) || !Visible(candidate, focus)) continue;
                        eye = candidate;
                        return true;
                    }
            eye = default;
            return false;
        }
    }
}
