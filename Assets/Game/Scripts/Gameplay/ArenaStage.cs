using UnityEngine;
using static Semicolon.Games.BattleArena.ArenaMesh;

namespace Semicolon.Games.BattleArena
{
    public sealed class ArenaStage : MonoBehaviour
    {
        Material finish;
        Transform rotor;
        Transform art;
        public Transform ArtRoot => art;

        void Awake() => Build();

        public void Build()
        {
            if (art) return;
            var shader = Resources.Load<Shader>("ApexArena/Enamel");
            if (!shader)
            {
                Debug.LogError("Missing Resources/ApexArena/Enamel shader.", this);
                return;
            }
            finish = new Material(shader);
            art = FindChild(transform, "APEX / Sunset Circuit");
            if (art)
            {
                RestoreRuntimeReferences();
                return;
            }
            art = new GameObject("APEX / Sunset Circuit").transform;
            art.SetParent(transform, false);
            var deck = new ArenaMesh();
            var guards = new ArenaMesh();
            int serial = 0;
            foreach (Transform piece in transform)
            {
                var renderer = piece.GetComponent<MeshRenderer>();
                if (!renderer || !renderer.enabled || piece.name == "Outer Reflection Deck") continue;
                string id = piece.name;
                if (id.Contains("Ceramic Cover") || id.Contains(" Fin "))
                    Guard(guards, piece, ++serial);
                else if (id == "Arena Floor")
                    deck.Box(piece.localPosition, piece.localScale, Paint(0xd4e1ef, .84f));
                else if (id.Contains("Gallery Block") || id.StartsWith("Corner Column"))
                {
                    Vector3 p = piece.localPosition, size = piece.localScale;
                    guards.Plate(p, size, id.Contains("Upper") ? Steel : Grey, .16f, 1, .15f);
                    guards.Plate(p + Vector3.up * size.y * .36f, new(size.x + .016f, .12f, size.z + .016f), Night);
                    guards.Plate(p + Vector3.up * size.y * .36f, new(size.x + .03f, .045f, size.z + .03f), p.x < 0 ? Cyan : Gold);
                }
                else if (id.StartsWith("Center Beacon") || id == "Center Plinth")
                    guards.Plate(piece.localPosition, piece.localScale, id == "Center Beacon" ? Night : Ice, .22f, 1, .06f);
                else if (piece.GetComponent<Collider>()) continue;
                renderer.enabled = false;
            }
            Court(deck);
            deck.Bake(art, "Ceramic panels & lane paint", finish, false);
            guards.Bake(art, "Armored barricades", finish);
            var stands = new ArenaMesh();
            for (int i = 0; i < 4; i++)
            {
                stands.frame = Quaternion.Euler(0, 90 * i, 0);
                Tribune(stands, i % 2 == 0 ? 13 : 18, i % 2 == 0 ? 18 : 13, i == 1 ? Gold : i == 3 ? Cyan : Lilac);
            }
            stands.Bake(art, "Banked grandstands", finish, false);
            Skyline();
            BuildEffects();
            var hub = new ArenaMesh();
            for (int i = 0; i < 4; i++)
            {
                hub.frame = Quaternion.Euler(0, 90 * i, 0);
                hub.Box(new(0, 2.16f, .316f), new(.12f, 3.42f, .02f), i % 2 == 0 ? Lilac : Pearl);
                for (int j = 0; j < 4; j++)
                    hub.Box(new(0, 3.15f + .135f * j, .336f), new(.4f, .064f, .02f), Ice);
            }
            hub.Bake(art, "Relay", finish, false);
            var halo = new ArenaMesh();
            for (int i = 0; i < 3; i++)
            {
                halo.Arc(Vector3.zero, 1.47f, .095f, Pearl, i * 120, 88);
                halo.Arc(Vector3.up * .13f, 1.25f, .055f, Lilac, 30 + i * 120, 78);
                halo.Plate(Quaternion.Euler(0, 120 * i, 0) * Vector3.right * 1.42f, new(.13f, .19f, .13f), Gold);
            }
            rotor = halo.Bake(art, "Orbit", finish, false);
            rotor.localPosition = Vector3.up * 4.65f;
        }

        void RestoreRuntimeReferences()
        {
            rotor = art.Find("Orbit");
            var bolt = art.Find("Bolt");
            if (bolt) projectile = bolt.GetComponent<MeshFilter>().sharedMesh;
            int impact = 0;
            foreach (Transform child in art)
            {
                if (child.name == "Impact" && impact < sparks.Length)
                    sparks[impact++] = child;
            }
        }

        static Transform FindChild(Transform parent, string childName)
        {
            foreach (Transform child in parent)
                if (child.name == childName) return child;
            return null;
        }

        static void Guard(ArenaMesh m, Transform block, int serial)
        {
            m.offset = block.localPosition;
            m.frame = block.localRotation;
            Vector3 size = block.localScale;
            float w = size.x, h = size.y, z = size.z * .5f;
            Color team = m.offset.x < 0 ? Cyan : m.offset.x > 0 ? Gold : Lilac;
            m.Plate(Vector3.zero, size, Night, .19f, 1, .07f);
            m.Plate(new(0, h * .44f, 0), new(w + .016f, h * .115f, size.z + .016f), Ice, .22f);
            m.Plate(new(0, -h * .42f, 0), new(w + .018f, h * .15f, size.z + .02f), Steel);
            for (int i = 0; i < 2; i++)
            {
                m.frame = block.localRotation * Quaternion.Euler(0, 180 * i, 0);
                m.Plate(new(-w * .11f, -.015f, z + .022f), new(w * .68f, h * .655f, .065f), Ice, .5f, .92f, .36f);
                m.Plate(new(w * .35f, -.015f, z + .022f), new(w * .19f, h * .655f, .068f), Steel);
                m.Box(new(0, h * .36f, z + .016f), new(w * .82f, .052f, .03f), team);
                for (int j = 0; j < 3; j++)
                    m.Box(new(w * .35f, h * .2f - .15f * j, z + .065f), new(w * .115f, .052f, .02f), j == 0 ? team : Night, Quaternion.Euler(0, 0, -13));
                for (int j = 0; j < 2; j++)
                    m.Box(new(-w * .31f + j * .23f, -h * .22f, z + .064f), new(.105f, .32f, .02f), serial % 2 == 0 ? Steel : Grey, Quaternion.Euler(0, 0, -27));
                m.Plate(new(w * .5f + .013f, 0, 0), new(.05f, h * .68f, z * 1.42f), Grey);
                m.Box(new(w * .5f + .044f, 0, 0), new(.013f, h * .56f, .068f), team);
            }
            m.offset = Vector3.zero; m.frame = Quaternion.identity;
        }

        static void Court(ArenaMesh m)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Color lit = s < 0 ? Cyan : Gold, line = s < 0 ? Blue : Orange;
                m.Box(new(17.72f * s, .016f, 0), new(.55f, .025f, 26), Night);
                m.Box(new(17.58f * s, .033f, 0), new(.085f, .009f, 25.86f), lit);
                m.Box(new(9 * s, .016f, 12.73f), new(18, .025f, .52f), Night);
                m.Box(new(9 * s, .016f, -12.73f), new(18, .025f, .52f), Night);
                for (int i = -1; i <= 1; i += 2)
                {
                    m.Box(new(9 * s, .035f, 12.61f * i), new(17.6f, .01f, .072f), lit);
                    m.Box(new(14 * s, .014f, i * 7.24f), new(.085f, .005f, 9.8f), line);
                    for (int j = 0; j < 14; j++)
                        m.Box(new((j + 1.75f) * s, .019f, i * 11.89f), new(.06f, .012f, j % 4 == 0 ? .57f : .22f), Steel);
                }
                Vector3 spawn = new(14 * s, .022f, 0);
                m.Arc(spawn, 2.18f, .31f, Night);
                m.Arc(spawn + Vector3.up * .004f, 2.1f, .09f, lit);
                m.Arc(spawn, 1.65f, .038f, line);
                for (int j = 0; j < 3; j++)
                    for (int i = -1; i <= 1; i += 2)
                        m.Beam(new((10.9f - j * .76f) * s, .026f, .56f * i), new((10.5f - j * .76f) * s, .026f, 0), .118f, .118f, line);
                float start = s < 0 ? 90 : -90;
                m.Arc(new(0, .023f, 0), 3.3f, .19f, line, start, 180);
                m.Arc(new(0, .022f, 0), 3.48f, .046f, Night, start, 180);
                for (int j = 0; j < 18; j++)
                    m.Arc(new(0, .023f, 0), 3.76f, j % 3 == 0 ? .24f : .12f, Steel, start + j * 10, 1.5f);
            }
        }

        static void Tribune(ArenaMesh m, float z, int half, Color accent)
        {
            // All structures behind the original boundaries are cosmetic.
            var rng = new System.Random(731 + half);
            m.Box(new(0, .49f, z + .57f), new(2 * half, 1.16f, .85f), Night);
            m.Box(new(0, 1.14f, z + .54f), new(2 * half, .14f, .87f), Ice);
            m.Box(new(0, .87f, z + .13f), new(2 * half, .07f, .04f), accent);
            for (int j = 0; j < 5; j++)
            {
                float y = 1.45f + j * .56f, d = z + 2 + j * .84f;
                m.Box(new(0, y - .39f, d), new(half * 2 + 3, .82f, 1), Steel);
                for (int i = -half * 3; i < half * 3; i++)
                    if (rng.Next(4) > 0)
                        m.Box(new(i * .333f, y + .16f + (float)rng.NextDouble() * .23f, d), new(.09f, .16f, .08f),
                            rng.Next(5) == 0 ? accent : rng.Next(2) == 0 ? Grey : Pearl, Quaternion.Euler(0, 0, rng.Next(-38, 38)));
            }
            for (int i = -half + 1; i < half; i += 4)
            {
                if (Mathf.Abs(i) < 4) continue;
                m.Beam(new(i, 1, z + 1), new(i, 7, z + 6), .47f, .64f, Night);
                m.Beam(new(i, 6.84f, z + 6), new(i, 8, z + 2), .38f, .46f, Grey);
                for (int k = 0; k < 3; k++)
                    m.Box(new(i + k * .36f - .36f, 7.72f, z + 2), new(.27f, .26f, .25f), Pearl);
                for (int k = 0; k < 4; k++)
                    m.Box(new(i + k * .4f, .44f, z + .12f), new(.18f, .44f, .028f), k == 3 ? accent : Steel, Quaternion.Euler(0, 0, -26));
            }
            m.Box(new(0, 5.12f, z + 5.71f), new(2 * half + 5, 1.46f, 1), Night);
            m.Box(new(0, 4.51f, z + 5.18f), new(2 * half + 5, .08f, .055f), accent);
            m.Box(new(0, 8.1f, z + 2.4f), new(2 * half + 3, .32f, 1.55f), Steel);
            m.Box(new(0, 8.1f, z + 1.61f), new(2 * half + 3, .078f, .05f), Pearl);
            for (int i = -half; i <= half; i++)
            {
                if (Mathf.Abs(i) < 4) continue;
                for (int s = -1; s <= 1; s += 2)
                    m.Beam(new(i, 5.18f + .39f * s, z + 5.14f), new(i - Mathf.Sign(i) * .38f, 5.18f, z + 5.14f), .14f, .14f, i % 4 == 0 ? Pearl : accent);
            }
            // Illuminated marquee lettering, facing the inside of the arena.
            string[] letters ={"0111010001111111000110001","1111010001111101000010000",
                              "1111110000111101000011111","1000101010001000101010001"};
            for (int k = 0; k < 4; k++)
                for (int j = 0; j < 25; j++)
                    if (letters[k][j] == '1')
                        m.Box(new((k * 7 + j % 5 - 12.5f) * .25f, 5.2f + (2 - j / 5) * .19f, z + 5.16f), new(.233f, .171f, .03f), k == 3 ? accent : Pearl);
        }

        void Skyline()
        {
            var city = new ArenaMesh();
            city.Box(Vector3.zero, Vector3.one * 400, Paint(0x101729, 0));
            var rng = new System.Random(207);
            for (int i = 0; i < 74; i++)
            {
                city.frame = Quaternion.Euler(0, i * 360f / 74, 0);
                float d = rng.Next(42, 93), h = rng.Next(10, 36), w = rng.Next(3, 8);
                Color signal = i % 3 == 0 ? Lilac : i % 3 == 1 ? Cyan : Gold;
                city.Box(new(0, h * .5f, d), new(w, h, 5), i % 2 == 0 ? Night : Steel);
                city.Box(new(.37f, h + .77f, d), new(w * .73f, 1.54f, 4), Steel);
                city.Box(new(0, h - .32f, d - 2.54f), new(w, .18f, .1f), signal);
                if (i % 4 == 0)
                {
                    city.Box(new(0, h + 4, d), new(.18f, 7, .18f), Night);
                    city.Box(new(0, h + 7.5f, d), Vector3.one * .36f, Gold);
                }
                for (int j = 1; j < 9; j++)
                    city.Box(new(-w * .29f, h - 1.27f * j, d - 2.54f), new(w * .26f, .28f, .08f), rng.Next(4) == 0 ? signal : Grey);
            }
            city.Bake(art, "Evening skyline", finish, false);
        }

        readonly Transform[] sparks = new Transform[6];
        readonly float[] born = new float[6];
        int cursor;
        Mesh projectile;
        void BuildEffects()
        {
            var m = new ArenaMesh();
            var forward = Quaternion.Euler(90, 0, 0);
            m.Plate(Vector3.zero, new(.98f, .86f, .98f), Orange, .62f, .89f, .58f, forward);
            m.Plate(new(0, 0, .343f), new(.77f, .32f, .77f), Pearl, .61f, 1, .45f, forward);
            m.Plate(new(0, 0, -1.28f), new(.66f, 2.13f, .66f), Gold, .58f, .045f, 0, forward);
            m.Arc(new(0, 0, .34f), .56f, .06f, Gold, 0, 360, forward);
            var template = m.Bake(art, "Bolt", finish, false);
            template.gameObject.SetActive(false);
            projectile = template.GetComponent<MeshFilter>().sharedMesh;
            var burst = new ArenaMesh();
            burst.Arc(Vector3.zero, .49f, .033f, Gold, 0, 360, forward);
            for (int i = 0; i < 12; i++)
            {
                Vector3 d = Quaternion.Euler(0, 0, i * 30) * new Vector3(1, 0, i % 3 * .38f - .38f);
                burst.Beam(d * .37f, d * (.61f + i % 4 * .13f), .034f, .024f, i % 2 == 0 ? Gold : Pearl);
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = burst.Bake(art, "Impact", finish, false);
                sparks[i].gameObject.SetActive(false);
            }
        }

        public void Bolt(GameObject view, Vector3 direction)
        {
            view.transform.forward = direction;
            view.GetComponent<MeshFilter>().sharedMesh = projectile;
            var renderer = view.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Burst(Vector3 point)
        {
            int slot = cursor++ % sparks.Length;
            Transform fx = sparks[slot];
            fx.gameObject.SetActive(true);
            fx.localScale = Vector3.one * .1f;
            fx.position = point;
            if (Camera.main) fx.rotation = Camera.main.transform.rotation;
            born[slot] = Time.time;
        }

        void Update()
        {
            if (rotor) rotor.localRotation = Quaternion.Euler(0, Time.time * 22, 9);
            for (int i = 0; i < sparks.Length; i++)
            {
                if (!sparks[i].gameObject.activeSelf) continue;
                float t = (Time.time - born[i]) / .19f;
                if (t >= 1) sparks[i].gameObject.SetActive(false);
                else sparks[i].localScale = Vector3.one * Mathf.Sin(Mathf.Sqrt(t) * Mathf.PI);
            }
        }

    }
}
