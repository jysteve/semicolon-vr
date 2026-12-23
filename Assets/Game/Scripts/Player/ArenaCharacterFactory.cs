using UnityEngine;
using static Semicolon.Games.BattleArena.ArenaMesh;

namespace Semicolon.Games.BattleArena
{
    public sealed class ArenaCharacterFactory : MonoBehaviour
    {
        readonly Transform[] arms = new Transform[2], wrists = new Transform[2], gloves = new Transform[2],
            thighs = new Transform[2], calves = new Transform[2], boots = new Transform[2], hands = new Transform[2];
        Material enamel;
        Transform chest, helmet, head, root;
        CharacterController capsule;
        Vector3 previous;
        float stride, pace;
        bool heavy;

        public static void BuildPc(Transform player) => player.gameObject.AddComponent<ArenaCharacterFactory>().Assemble(false);
        public static void BuildVr(Transform player) => player.gameObject.AddComponent<ArenaCharacterFactory>().Assemble(true);

        public void Assemble(bool vr)
        {
            heavy = vr;
            capsule = GetComponent<CharacterController>();
            head = transform.Find("Head");
            hands[0] = transform.Find("LeftHand"); hands[1] = transform.Find("RightHand");
            root = new GameObject(vr ? "Bastion" : "Vector").transform;
            root.SetParent(transform, false);
            enamel = new Material(Resources.Load<Shader>("ApexArena/Enamel"));
            var trim = vr ? Gold : Cyan;
            var shell = vr ? Purple : Ice;
            var m = new ArenaMesh();
            m.Plate(new(0, .24f, 0), new(.51f, .54f, .32f), Night, .51f, .65f);
            m.Plate(new(0, .46f, .02f), new(.57f, .29f, .395f), shell, .43f, .74f, .26f);
            m.Plate(new(0, .63f, 0), new(.23f, .19f, .22f), Steel, .65f);
            for (int i = 0; i < 3; i++)
                m.Plate(new(0, .085f * i + .102f, .055f), new(.32f, .075f, .254f), Steel, .47f, .89f);
            m.Plate(new(0, .039f, 0), new(.435f, .095f, .325f), Night, .44f);
            m.Plate(new(0, .04f, .17f), new(.125f, .082f, .04f), Orange);
            m.Plate(new(0, .393f, -.198f), new(.38f, .46f, .22f), Steel, .29f, .87f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Beam(new(0, .36f, .211f), new(s * .187f, .48f, .211f), .035f, .028f, trim);
                m.Plate(new(.296f * s, .5f, 0), new(.215f, .205f, .314f), vr ? Orange : Ice, .48f, 1.18f, .42f, Quaternion.Euler(0, 0, -s * 17));
                m.Plate(new(.166f * s, .41f, -.232f), new(.12f, .39f, .18f), shell);
                m.Box(new(.166f * s, .41f, -.332f), new(.047f, .244f, .029f), trim);
                m.Plate(new(s * .21f, .007f, 0), new(.099f, .17f, .21f), Steel);
                m.Plate(new(s * .151f, .569f, .2f), new(.074f, .061f, .038f), Orange);
            }
            chest = m.Bake(root, "Breastplate", enamel);
            if (vr) chest.localScale = new(1.23f, 1, 1.17f);
            m = new ArenaMesh();
            m.Plate(Vector3.zero, new(.38f, .355f, .386f), Night, .52f, .8f, .34f);
            m.Plate(new(0, .105f, -.014f), new(.335f, .184f, .37f), shell, .49f, 1.16f, .48f);
            m.Plate(new(0, -.102f, .111f), new(.311f, .178f, .227f), Ice, .38f, .57f, .26f);
            m.Plate(new(0, .014f, .173f), new(.343f, .128f, .103f), Night, .56f, .84f);
            for (int s = -1; s <= 1; s += 2)
            {
                if (!vr) m.Beam(new(0, -.013f, .235f), new(.15f * s, .039f, .228f), .031f, .018f, Cyan);
                m.Plate(new(.19f * s, .014f, -.01f), new(.082f, .192f, .188f), vr ? Purple : Steel, .56f, 1, .32f);
                m.Box(new(.234f * s, .017f, 0), new(.014f, .091f, .044f), vr ? Lilac : Orange);
                if (!vr) m.Beam(new(.108f * s, .14f, .043f), new(.15f * s, .203f, -.263f), .047f, .065f, Ice);
            }
            if (vr)
            {
                Quaternion face = Quaternion.Euler(90, 0, 0);
                m.Plate(new(0, .02f, .219f), new(.23f, .068f, .23f), Steel, .63f, 1, .28f, face);
                m.Plate(new(0, .02f, .257f), new(.155f, .04f, .155f), Orange, .62f, 1, .22f, face);
                m.Plate(new(0, .02f, .282f), new(.09f, .021f, .09f), Pearl, .62f, 1, .13f, face);
            }
            helmet = m.Bake(root, "Helmet", enamel);
            if (vr) helmet.localScale = Vector3.one * 1.13f;
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                arms[i] = Segment("Upper arm", .155f, Night, Steel, 0);
                wrists[i] = Segment("Gauntlet", vr ? .218f : .168f, shell, trim, 0);
                thighs[i] = Segment("Thigh", .205f, Night, shell, s);
                calves[i] = Segment("Greave", .17f, shell, Steel, s);
                m = new ArenaMesh();
                m.Plate(Vector3.zero, new(.155f, .172f, .18f), Night, .46f, .89f);
                m.Box(new(.074f * s, 0, 0), new(.04f, .11f, .118f), shell);
                for (int j = 0; j < 3; j++) m.Box(new(0, .043f * j - .042f, .087f), new(.119f, .033f, .029f), Steel);
                gloves[i] = m.Bake(root, "Glove", enamel);
                m = new ArenaMesh();
                m.Plate(new(0, 0, .054f), new(.202f, .175f, .326f), Night, .37f, 1.1f);
                m.Plate(new(0, .014f, .123f), new(.2f, .116f, .221f), shell, .42f, 1.05f, .38f);
                m.Box(new(0, -.04f, .23f), new(.126f, .031f, .02f), trim);
                boots[i] = m.Bake(root, "Boot", enamel);
            }
            previous = transform.position;
            Pose(0);
        }

        Transform Segment(string id, float width, Color shell, Color detail, int side)
        {
            var m = new ArenaMesh();
            m.Plate(Vector3.zero, new(width * .86f, 1.1f, width * .88f), Night, .52f);
            m.Plate(new(0, .03f, 0), new(width, .79f, width * 1.04f), shell, .46f, .78f, .26f);
            m.Plate(new(0, .27f, 0), new(width * 1.035f, .107f, width * 1.07f), detail, .5f);
            if (side != 0) m.Plate(new(0, .36f, width * .38f), new(.155f, .4f, .104f), detail, .42f, .78f, .38f);
            return m.Bake(root, id, enamel);
        }

        static void Link(Transform part, Vector3 a, Vector3 b)
        {
            part.localPosition = (a + b) * .5f;
            part.localRotation = Quaternion.FromToRotation(Vector3.up, a - b);
            part.localScale = new(1, Mathf.Max(.02f, (a - b).magnitude), 1);
        }

        void LateUpdate()
        {
            Vector3 move = transform.position - previous;
            previous = transform.position;
            float speed = new Vector2(move.x, move.z).magnitude / Mathf.Max(Time.deltaTime, .001f);
            pace = Mathf.MoveTowards(pace, Mathf.Clamp01(speed / 4), Time.deltaTime * 10);
            stride += Mathf.Min(speed, 9) * Time.deltaTime * 2.3f;
            Pose(Time.time);
        }

        void Pose(float time)
        {
            root.localPosition = capsule ? Vector3.up * (capsule.center.y - capsule.height * .5f) : Vector3.zero;
            Vector3 eye = heavy ? head.localPosition : new(0, capsule.height - .215f, .04f);
            float bob = .008f * Mathf.Sin(time * 3) + .023f * pace * Mathf.Cos(2 * stride);
            Vector3 hip = new(eye.x * .6f, Mathf.Max(.37f, eye.y - .84f) + bob, eye.z * .55f);
            chest.localPosition = hip;
            chest.localRotation = Quaternion.Euler(5 + pace * 9, pace * 10 * Mathf.Sin(stride), 0);
            helmet.localPosition = eye + Vector3.up * (heavy ? 0 : bob);
            helmet.localRotation = heavy ? head.localRotation : Quaternion.Euler(3, 0, 0);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1, swing = Mathf.Sin(stride) * pace * s;
                Vector3 shoulder = hip + chest.localRotation * new Vector3(s * (heavy ? .36f : .29f), .49f, .03f);
                Vector3 wrist = heavy ? hands[i].localPosition : hip + new Vector3(.374f * s, -.032f + pace * .145f, .173f - .31f * swing);
                Vector3 elbow = (shoulder + wrist) * .5f + new Vector3(.083f * s, -.048f, -.117f);
                Link(arms[i], shoulder, elbow); Link(wrists[i], elbow, wrist);
                gloves[i].SetLocalPositionAndRotation(wrist, heavy ? hands[i].localRotation : Quaternion.Euler(-12, 0, 0));
                Vector3 ankle = new(.185f * s, .091f + .16f * Mathf.Max(0, swing), .072f * s + .29f * pace * s * Mathf.Cos(stride));
                Vector3 top = hip + new Vector3(.135f * s, 0, 0);
                Vector3 knee = (top + ankle) * .5f + new Vector3(.036f * s, 0, .1f + .23f * Mathf.Clamp01((.86f - hip.y) * 2));
                Link(thighs[i], top, knee); Link(calves[i], knee, ankle);
                boots[i].localPosition = ankle;
            }
        }

        public void SetFirstPerson(bool local, bool useTrackedHands = false)
        {
            if (!root) return;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                bool hide = local && (useTrackedHands || !heavy || (r.transform != gloves[0] && r.transform != gloves[1] &&
                          r.transform != wrists[0] && r.transform != wrists[1]));
                r.shadowCastingMode = hide ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        void OnDestroy()
        {
            if (root) foreach (var filter in root.GetComponentsInChildren<MeshFilter>()) Destroy(filter.sharedMesh);
            if (enamel) Destroy(enamel);
        }
    }
}
