using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

namespace Semicolon.Games.BattleArena.EditorTools
{
    /// <summary>Builds the white and teal geometric BattleArena environment.</summary>
    public static class BattleArenaBlockoutBuilder
    {
        private const string RootName = "ArenaBlockout";

        [MenuItem("Semicolon/Build Battle Arena Blockout")]
        private static void Build()
        {
            if (SceneManager.GetActiveScene().name != "BattleArena")
            {
                EditorUtility.DisplayDialog("Battle Arena", "Open Assets/Game/Scenes/BattleArena.unity first.", "OK");
                return;
            }

            GameObject old = GameObject.Find(RootName);
            if (old != null) Undo.DestroyObjectImmediate(old);
            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Battle Arena");
            root.AddComponent<NetworkObject>();
            root.AddComponent<BattleArenaNetworkSession>();
            root.AddComponent<BattleArenaAudio>();

            Material floor = MakeMaterial("Arena Floor", new Color(.92f, .95f, .94f), .18f, .62f);
            Material tile = MakeMaterial("Arena Tile Seams", new Color(.37f, .47f, .48f), .05f, .35f);
            Material white = MakeMaterial("Arena Cover", new Color(.87f, .91f, .9f), .12f, .62f);
            Material whiteBright = MakeMaterial("Arena Bright Ceramic", new Color(.97f, .98f, .96f), .08f, .7f);
            Material teal = MakeMaterial("Arena Trim", new Color(.05f, .58f, .49f), .08f, .54f);
            Material tealLight = MakeMaterial("Arena Neon Glass", new Color(.12f, .82f, .7f), .05f, .48f, true);

            // Playable floor stays exactly 36 x 26 metres. The lower deck is visual only.
            Box(root.transform, "Arena Floor", new Vector3(0f, -.2f, 0f), new Vector3(36f, .4f, 26f), floor);
            Box(root.transform, "Outer Reflection Deck", new Vector3(0f, -.15f, 0f), new Vector3(500f, .2f, 500f), floor, false);
            AddFloorGrid(root.transform, tile, teal);
            AddInvisibleBounds(root.transform);
            AddPerimeterArchitecture(root.transform, white, whiteBright, teal, tealLight);
            AddNeonArenaSigns(root.transform, tealLight);
            AddFloatingSculptures(root.transform, whiteBright, white, teal, tealLight);

            // Waist-high cover is mirrored around the center and leaves a broad firing lane.
            Vector3[] coverPositions = {
                new Vector3(-7f, 1.18f, -5f), new Vector3(-7f, 1.18f, 5f),
                new Vector3(7f, 1.18f, -5f), new Vector3(7f, 1.18f, 5f),
                new Vector3(-3f, 1.18f, -10f), new Vector3(-3f, 1.18f, 10f),
                new Vector3(3f, 1.18f, -10f), new Vector3(3f, 1.18f, 10f)
            };
            for (int i = 0; i < coverPositions.Length; i++)
            {
                Vector3 p = coverPositions[i];
                Vector3 rotation = (i == 1 || i == 6) ? new Vector3(0f, 90f, 0f) : Vector3.zero;
                Quaternion yaw = Quaternion.Euler(rotation);
                Box(root.transform, "Ceramic Cover " + (i + 1), p, new Vector3(2.8f, 2.36f, 1.35f), white, true, rotation);
                Box(root.transform, "Cover Teal Inlay " + (i + 1), p + yaw * new Vector3(0f, .78f, -.69f), new Vector3(1.9f, .14f, .035f), teal, false, rotation);
            }

            // Three extra tall central covers create short routes around the beacon.
            Vector3[] centralCoverPositions = {
                new Vector3(-4.2f, 1.18f, 4.2f),
                new Vector3(0f, 1.18f, -4.4f),
                new Vector3(4.2f, 1.18f, 4.2f)
            };
            for (int i = 0; i < centralCoverPositions.Length; i++)
            {
                Vector3 p = centralCoverPositions[i];
                Box(root.transform, "Central Ceramic Cover " + (i + 1), p, new Vector3(2.5f, 2.36f, 1.25f), whiteBright);
                Box(root.transform, "Central Cover Teal Inlay " + (i + 1), p + new Vector3(0f, .78f, -.64f), new Vector3(1.7f, .14f, .035f), teal, false);
            }

            // Four offset fins add tall geometry without blocking the center firing lane.
            Box(root.transform, "North Fin West", new Vector3(-11f, 1.7f, 9.8f), new Vector3(2.6f, 3.4f, .75f), white);
            Box(root.transform, "North Fin East", new Vector3(11f, 1.7f, 9.8f), new Vector3(2.6f, 3.4f, .75f), white);
            Box(root.transform, "South Fin West", new Vector3(-11f, 1.7f, -9.8f), new Vector3(2.6f, 3.4f, .75f), white);
            Box(root.transform, "South Fin East", new Vector3(11f, 1.7f, -9.8f), new Vector3(2.6f, 3.4f, .75f), white);

            // Central beacon and top piece both have solid colliders.
            Box(root.transform, "Center Plinth", new Vector3(0f, .18f, 0f), new Vector3(2.5f, .36f, 2.5f), whiteBright);
            Box(root.transform, "Center Beacon", new Vector3(0f, 2.1f, 0f), new Vector3(.62f, 3.85f, .62f), teal);
            Box(root.transform, "Center Beacon Cap", new Vector3(0f, 4.12f, 0f), new Vector3(1.65f, .34f, 1.65f), whiteBright);
            Box(root.transform, "Beacon Teal Band", new Vector3(0f, 3.25f, 0f), new Vector3(.68f, .18f, .68f), tealLight, false);
            Box(root.transform, "Beacon Cap Inlay", new Vector3(0f, 4.31f, 0f), new Vector3(.85f, .06f, .85f), teal, false);

            // Floor markings and start pads use the same white/teal palette as the reference.
            Box(root.transform, "PC Start Line", new Vector3(-14f, .012f, 0f), new Vector3(.08f, .025f, 21f), teal, false);
            Box(root.transform, "VR Start Line", new Vector3(14f, .012f, 0f), new Vector3(.08f, .025f, 21f), teal, false);
            Box(root.transform, "Center Guide Line", new Vector3(0f, .013f, 0f), new Vector3(.07f, .026f, 21f), tealLight, false);
            Box(root.transform, "PC Start Pad", new Vector3(-14f, .025f, 0f), new Vector3(2.2f, .05f, 3.2f), teal, false);
            Box(root.transform, "VR Start Pad", new Vector3(14f, .025f, 0f), new Vector3(2.2f, .05f, 3.2f), teal, false);
            for (int i = -2; i <= 2; i++)
            {
                Box(root.transform, "Center Dash Mark " + (i + 3), new Vector3(i * 2.2f, .018f, 0f), new Vector3(.72f, .035f, .1f), teal, false);
            }

            SetActive("Floor", false);
            SetPosition("PCSpawnPoint", new Vector3(-14f, 1f, 0f));
            SetPosition("PCPlayer", new Vector3(-14f, 1f, 0f));
            SetPosition("VRSpawnPoint", new Vector3(14f, 1f, 0f));
            SetPosition("VRPlayer", new Vector3(14f, 0f, 0f));
            SetPCControllerSettings();
            GameObject vrPlayer = GameObject.Find("VRPlayer");
            if (vrPlayer != null && vrPlayer.GetComponent<VRHealth>() == null) vrPlayer.AddComponent<VRHealth>();
            root.AddComponent<BattleArenaHud>();

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.78f, .86f, .87f);
            RenderSettings.ambientEquatorColor = new Color(.55f, .65f, .66f);
            RenderSettings.ambientGroundColor = new Color(.3f, .38f, .39f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.92f, .95f, .94f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .009f;
            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.color = new Color(.83f, .94f, .93f);
                sun.intensity = 1.25f;
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Selection.activeGameObject = root;
            EditorUtility.DisplayDialog("Battle Arena", "Saved the 36 x 26 metre play area with a 500 x 500 metre white deck and two rotated cover blocks.", "OK");
        }

        private static void AddFloorGrid(Transform root, Material seam, Material teal)
        {
            // One-metre tile rhythm with fine seams, plus a few teal circuit accents.
            for (int x = -17; x <= 17; x++)
                Box(root, "Tile Seam X " + x, new Vector3(x, .008f, 0f), new Vector3(.018f, .016f, 25.85f), seam, false);
            for (int z = -12; z <= 12; z++)
                Box(root, "Tile Seam Z " + z, new Vector3(0f, .009f, z), new Vector3(35.85f, .018f, .018f), seam, false);
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 5f;
                Box(root, "Teal Floor Circuit " + (i + 3), new Vector3(x, .02f, i % 2 == 0 ? 8.1f : -8.1f), new Vector3(.12f, .035f, 1.8f), teal, false);
            }
        }

        private static void AddInvisibleBounds(Transform root)
        {
            Boundary(root, "North Play Boundary", new Vector3(0f, 2f, 13.1f), new Vector3(36f, 4f, .3f));
            Boundary(root, "South Play Boundary", new Vector3(0f, 2f, -13.1f), new Vector3(36f, 4f, .3f));
            Boundary(root, "West Play Boundary", new Vector3(-18.1f, 2f, 0f), new Vector3(.3f, 4f, 26f));
            Boundary(root, "East Play Boundary", new Vector3(18.1f, 2f, 0f), new Vector3(.3f, 4f, 26f));
        }

        private static void AddPerimeterArchitecture(Transform root, Material white, Material bright, Material teal, Material tealLight)
        {
            // Low stepped cuboid runs feel like a gallery edge rather than a plain box wall.
            for (int i = 0; i < 11; i++)
            {
                float x = -15f + i * 3f;
                float hNorth = (i % 3 == 0) ? 2.5f : (i % 3 == 1 ? 1.45f : 1.9f);
                float hSouth = (i % 3 == 2) ? 2.45f : (i % 3 == 0 ? 1.5f : 1.85f);
                Box(root, "North Gallery Block " + i, new Vector3(x, hNorth * .5f, 12.25f), new Vector3(2.65f, hNorth, 1.15f), i % 2 == 0 ? bright : white);
                Box(root, "South Gallery Block " + i, new Vector3(x, hSouth * .5f, -12.25f), new Vector3(2.65f, hSouth, 1.15f), i % 2 == 0 ? white : bright);
                Box(root, "North Gallery Tile " + i, new Vector3(x, hNorth + .04f, 12.25f), new Vector3(2.75f, .08f, 1.22f), i % 3 == 0 ? teal : bright, false);
                Box(root, "South Gallery Tile " + i, new Vector3(x, hSouth + .04f, -12.25f), new Vector3(2.75f, .08f, 1.22f), i % 3 == 1 ? teal : bright, false);
            }
            for (int i = 0; i < 7; i++)
            {
                float z = -9f + i * 3f;
                float hWest = (i % 2 == 0) ? 2.2f : 1.45f;
                float hEast = (i % 2 == 1) ? 2.25f : 1.5f;
                Box(root, "West Gallery Block " + i, new Vector3(-17.25f, hWest * .5f, z), new Vector3(1.1f, hWest, 2.65f), white);
                Box(root, "East Gallery Block " + i, new Vector3(17.25f, hEast * .5f, z), new Vector3(1.1f, hEast, 2.65f), bright);
                Box(root, "West Gallery Signal " + i, new Vector3(-16.68f, hWest * .6f, z), new Vector3(.06f, .11f, .9f), tealLight, false);
                Box(root, "East Gallery Signal " + i, new Vector3(16.68f, hEast * .6f, z), new Vector3(.06f, .11f, .9f), tealLight, false);
            }

            // Four layered corner pylons frame the space with stacked white blocks and teal caps.
            Vector3[] corners = {
                new Vector3(-15.6f, 0f, -10.7f), new Vector3(-15.6f, 0f, 10.7f),
                new Vector3(15.6f, 0f, -10.7f), new Vector3(15.6f, 0f, 10.7f)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 p = corners[i];
                Box(root, "Corner Column Lower " + i, p + Vector3.up * .8f, new Vector3(1.7f, 1.6f, 1.7f), white);
                Box(root, "Corner Column Upper " + i, p + Vector3.up * 2.35f, new Vector3(1.1f, 1.5f, 1.1f), bright);
                Box(root, "Corner Column Cap " + i, p + Vector3.up * 3.15f, new Vector3(1.45f, .16f, 1.45f), teal, false);
                Box(root, "Corner Column Signal " + i, p + Vector3.up * 1.9f + Vector3.forward * .86f, new Vector3(.95f, .11f, .04f), tealLight, false);
            }

            // Stepped outer plinths and suspended cubes fill the sightline past the low gallery walls.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 22f;
                for (int i = 0; i < 4; i++)
                {
                    float z = -13f + i * 8.5f;
                    float h = 1.1f + (i % 2) * .65f;
                    Box(root, "Outer Step " + side + " " + i, new Vector3(x, h * .5f, z), new Vector3(3.2f, h, 3f), i % 2 == 0 ? white : bright, false);
                    Box(root, "Outer Step Teal Edge " + side + " " + i, new Vector3(x, h + .08f, z), new Vector3(3f, .12f, 2.8f), teal, false);
                }
            }
        }

        private static void AddFloatingSculptures(Transform root, Material bright, Material white, Material teal, Material tealLight)
        {
            Vector3[] cubePositions = {
                new Vector3(-13.4f, 6.2f, -10.7f), new Vector3(-11.4f, 8.1f, -9.4f), new Vector3(-14.2f, 9.4f, -7.8f),
                new Vector3(-13.6f, 6.8f, 10.8f), new Vector3(-11.3f, 8.7f, 9.3f), new Vector3(-14.1f, 10f, 7.9f),
                new Vector3(13.4f, 6.2f, 10.7f), new Vector3(11.4f, 8.1f, 9.4f), new Vector3(14.2f, 9.4f, 7.8f),
                new Vector3(13.6f, 6.8f, -10.8f), new Vector3(11.3f, 8.7f, -9.3f), new Vector3(14.1f, 10f, -7.9f)
            };
            for (int i = 0; i < cubePositions.Length; i++)
            {
                float size = (i % 3 == 0) ? 1.55f : (i % 3 == 1 ? 1.05f : .72f);
                Vector3 tilt = (i % 3 == 0) ? new Vector3(12f, 0f, 18f) : (i % 3 == 1 ? new Vector3(0f, 22f, -13f) : Vector3.zero);
                Box(root, "Floating Ceramic Cube " + i, cubePositions[i], Vector3.one * size, i % 4 == 0 ? teal : (i % 2 == 0 ? bright : white), false, tilt);
                if (i % 3 == 0)
                    Box(root, "Floating Cube Teal Band " + i, cubePositions[i] + Vector3.up * (size * .36f), new Vector3(size * .82f, .08f, size * 1.02f), tealLight, false);
            }

            Vector3[] spherePositions = {
                new Vector3(-10f, 5.6f, -11.2f), new Vector3(-13f, 7.1f, 5.8f), new Vector3(-7.5f, 6.2f, 11.3f),
                new Vector3(10f, 5.6f, 11.2f), new Vector3(13f, 7.1f, -5.8f), new Vector3(7.5f, 6.2f, -11.3f)
            };
            for (int i = 0; i < spherePositions.Length; i++)
            {
                Sphere(root, "Floating Teal Sphere " + i, spherePositions[i], i % 2 == 0 ? .92f : .58f, teal);
                if (i % 2 == 0)
                    Sphere(root, "Small Teal Orb " + i, spherePositions[i] + new Vector3(.9f, -.6f, .35f), .22f, tealLight);
            }

            // Sparse oversized cubes outside the boundary echo the reference image's floating forms.
            Vector3[] outerCubes = {
                new Vector3(-23f, 11f, -16f), new Vector3(-19f, 13.5f, 17f),
                new Vector3(23f, 12f, 16f), new Vector3(19f, 14f, -17f),
                new Vector3(-5f, 12.5f, -19f), new Vector3(6f, 11.5f, 19f)
            };
            for (int i = 0; i < outerCubes.Length; i++)
            {
                Vector3 tilt = new Vector3(14f + i * 3f, i * 11f, -18f + i * 4f);
                Box(root, "Distant Floating Cube " + i, outerCubes[i], Vector3.one * (i % 2 == 0 ? 2.2f : 1.5f), i % 2 == 0 ? bright : teal, false, tilt);
            }
        }

        private static void AddNeonArenaSigns(Transform root, Material neon)
        {
            float[] xPositions = { -10f, 0f, 10f };
            for (int i = 0; i < xPositions.Length; i++)
            {
                float x = xPositions[i];
                Box(root, "Neon Sign Backplate " + i, new Vector3(x, 4.05f, 11.25f), new Vector3(2.7f, 2.2f, .16f), neon, false);
                Box(root, "Neon Sign Top " + i, new Vector3(x, 5.18f, 11.12f), new Vector3(2.85f, .06f, .06f), neon, false);
                Box(root, "Neon Sign Bottom " + i, new Vector3(x, 2.92f, 11.12f), new Vector3(2.85f, .06f, .06f), neon, false);
                Box(root, "Neon Sign Left " + i, new Vector3(x - 1.4f, 4.05f, 11.12f), new Vector3(.06f, 2.25f, .06f), neon, false);
                Box(root, "Neon Sign Right " + i, new Vector3(x + 1.4f, 4.05f, 11.12f), new Vector3(.06f, 2.25f, .06f), neon, false);
                Box(root, "Neon Sign Glyph A " + i, new Vector3(x - .48f, 4.05f, 11.08f), new Vector3(.12f, 1.3f, .08f), neon, false, new Vector3(0f, 0f, 18f));
                Box(root, "Neon Sign Glyph B " + i, new Vector3(x + .48f, 4.05f, 11.08f), new Vector3(.12f, 1.3f, .08f), neon, false, new Vector3(0f, 0f, -18f));
                Box(root, "Neon Sign Crossbar " + i, new Vector3(x, 4.05f, 11.07f), new Vector3(1.05f, .1f, .08f), neon, false);
            }
        }

        private static void Sphere(Transform parent, string name, Vector3 position, float size, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Undo.RegisterCreatedObjectUndo(item, "Build Battle Arena");
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = Vector3.one * size;
            item.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(item.GetComponent<Collider>());
        }

        private static Material MakeMaterial(string name, Color color, float metallic, float smoothness, bool emissive = false)
        {
            const string folder = "Assets/Game/Materials";
            string path = folder + "/" + name.Replace(" ", "") + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.35f);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool collider = true, Vector3 rotation = default)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(item, "Build Battle Arena");
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.transform.localEulerAngles = rotation;
            item.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(item.GetComponent<Collider>());
        }

        private static void Boundary(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var boundary = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(boundary, "Build Battle Arena");
            boundary.transform.SetParent(parent, false);
            boundary.transform.localPosition = position;
            boundary.AddComponent<BoxCollider>().size = size;
        }

        private static void SetPosition(string objectName, Vector3 position)
        {
            GameObject item = GameObject.Find(objectName);
            if (item != null) item.transform.position = position;
        }

        private static void SetActive(string objectName, bool active)
        {
            GameObject item = GameObject.Find(objectName);
            if (item != null) item.SetActive(active);
        }

        private static void SetPCControllerSettings()
        {
            GameObject player = GameObject.Find("PCPlayer");
            PCPlayerController controller = player != null ? player.GetComponent<PCPlayerController>() : null;
            if (controller == null) return;

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("mouseSensitivity").floatValue = .12f;
            serialized.FindProperty("crouchMoveSpeed").floatValue = 3f;
            serialized.FindProperty("crouchHeight").floatValue = 1.2f;
            serialized.FindProperty("crouchCameraHeight").floatValue = 1.05f;
            serialized.FindProperty("dashCooldown").floatValue = 3f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
