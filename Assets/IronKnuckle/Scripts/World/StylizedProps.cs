#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Stylized multi-part hyper-casual environment props inspired by Walkers Attack:
    /// cutaway walls with baseboards & caps, checkered rooms, hallway carpet runners,
    /// glowing white oval floor pads, potted plants, office desks, metal lockers,
    /// parked low-poly cars, boxing rings, hanging punching bags, and yellow EXIT signs.
    /// </summary>
    public static class StylizedProps
    {
        public static GameObject BuildStyledWall(string name, Transform parent, Vector3 pos, Vector3 size, Color wallColor, Color trimColor)
        {
            GameObject wall = MakeBox(name, parent, pos, size, wallColor, true);

            // Crisp top ledge cap
            Color capColor = Color.Lerp(wallColor, Color.white, 0.35f);
            GameObject cap = MakeBox("TopCap", wall.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.04f, 0.08f, 1.06f), capColor, false);

            // Baseboard skirting along bottom edge (classic Walkers Attack dollhouse detail!)
            Color baseColor = Color.Lerp(wallColor, new Color(0.28f, 0.14f, 0.14f), 0.55f);
            MakeBox("Baseboard", wall.transform, new Vector3(0f, -0.44f, 0f), new Vector3(1.03f, 0.14f, 1.10f), baseColor, false);
            return wall;
        }

        public static GameObject BuildCarpetRunner(string name, Transform parent, Vector3 pos, float width, float length, Color carpetColor)
        {
            GameObject runner = new GameObject(name);
            runner.transform.SetParent(parent, false);
            runner.transform.position = pos;

            Color borderCol = Color.Lerp(carpetColor, Color.white, 0.25f);
            MakeBox("CarpetBorder", runner.transform, new Vector3(0f, 0.015f, 0f), new Vector3(width + 0.36f, 0.02f, length + 0.3f), borderCol, false);
            MakeBox("CarpetCenter", runner.transform, new Vector3(0f, 0.025f, 0f), new Vector3(width, 0.02f, length), carpetColor, false);
            return runner;
        }

        /// <summary>The iconic glowing white oval pad from Walkers Attack!</summary>
        public static GameObject BuildWhiteOvalZone(string name, Transform parent, Vector3 pos, float sizeX, float sizeZ, Color tint)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.position = pos + Vector3.up * 0.035f;
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(sizeX, sizeZ, 1f);
            KillCollider(quad);

            Renderer r = quad.GetComponent<Renderer>();
            r.sharedMaterial = StylizedArtFactory.MakeWhiteOvalPadMaterial(tint);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return quad;
        }

        public static void BuildPottedPlant(Transform parent, Vector3 pos)
        {
            GameObject plant = new GameObject("PottedPlant");
            plant.transform.SetParent(parent, false);
            plant.transform.position = pos;

            MakeBox("Pot", plant.transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.68f, 0.64f, 0.68f), new Color(0.92f, 0.90f, 0.86f), false);
            MakeBox("Soil", plant.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.56f, 0.08f, 0.56f), new Color(0.28f, 0.18f, 0.12f), false);

            Color leafA = new Color(0.18f, 0.72f, 0.28f);
            Color leafB = new Color(0.26f, 0.82f, 0.34f);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f;
                GameObject leaf = MakeBox("Leaf_" + i, plant.transform, new Vector3(0f, 0.92f, 0f), new Vector3(0.22f, 0.06f, 0.92f), i % 2 == 0 ? leafA : leafB, false);
                leaf.transform.localRotation = Quaternion.Euler(32f, angle, 0f);
                leaf.transform.localPosition = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * 0.28f, 0.92f, Mathf.Cos(angle * Mathf.Deg2Rad) * 0.28f);
            }
        }

        public static void BuildOfficeDesk(Transform parent, Vector3 pos, float rotY)
        {
            GameObject desk = new GameObject("OfficeDesk");
            desk.transform.SetParent(parent, false);
            desk.transform.position = pos;
            desk.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            MakeBox("DeskBase", desk.transform, new Vector3(0f, 0.48f, 0f), new Vector3(2.2f, 0.96f, 1.0f), new Color(0.76f, 0.73f, 0.66f), true);
            MakeBox("DeskTop", desk.transform, new Vector3(0f, 0.98f, 0f), new Vector3(2.35f, 0.10f, 1.12f), new Color(0.95f, 0.95f, 0.97f), false);
            // Monitor
            GameObject mon = MakeBox("Monitor", desk.transform, new Vector3(-0.3f, 1.34f, 0.05f), new Vector3(0.72f, 0.48f, 0.12f), new Color(0.20f, 0.22f, 0.26f), false);
            mon.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
            MakeBox("MonitorScreen", mon.transform, new Vector3(0f, 0f, -0.52f), new Vector3(0.86f, 0.80f, 0.12f), new Color(0.25f, 0.85f, 1f), false);
        }

        public static void BuildLockers(Transform parent, Vector3 pos, float rotY)
        {
            GameObject root = new GameObject("MetalLockers");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            MakeBox("LockerLeft", root.transform, new Vector3(-0.48f, 1.05f, 0f), new Vector3(0.9f, 2.1f, 0.72f), new Color(0.84f, 0.72f, 0.36f), true);
            MakeBox("LockerRight", root.transform, new Vector3(0.48f, 1.05f, 0f), new Vector3(0.9f, 2.1f, 0.72f), new Color(0.38f, 0.82f, 0.58f), true);
            MakeBox("VentL", root.transform, new Vector3(-0.48f, 1.65f, -0.37f), new Vector3(0.55f, 0.12f, 0.04f), new Color(0.2f, 0.2f, 0.24f), false);
            MakeBox("VentR", root.transform, new Vector3(0.48f, 1.65f, -0.37f), new Vector3(0.55f, 0.12f, 0.04f), new Color(0.2f, 0.2f, 0.24f), false);
        }

        public static void BuildLowPolyCar(Transform parent, Vector3 pos, float rotY, Color paintColor)
        {
            GameObject car = new GameObject("ParkedCar");
            car.transform.SetParent(parent, false);
            car.transform.position = pos;
            car.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Chassis
            MakeBox("Chassis", car.transform, new Vector3(0f, 0.62f, 0f), new Vector3(2.15f, 0.78f, 4.3f), paintColor, true);
            // Cabin
            MakeBox("Cabin", car.transform, new Vector3(0f, 1.24f, -0.18f), new Vector3(1.82f, 0.68f, 2.15f), Color.Lerp(paintColor, Color.white, 0.15f), false);
            // Windshield & Rear glass
            MakeBox("GlassFront", car.transform, new Vector3(0f, 1.24f, 0.90f), new Vector3(1.66f, 0.48f, 0.08f), new Color(0.18f, 0.28f, 0.42f), false);
            MakeBox("GlassBack", car.transform, new Vector3(0f, 1.24f, -1.26f), new Vector3(1.66f, 0.48f, 0.08f), new Color(0.18f, 0.28f, 0.42f), false);
            // Headlights
            MakeBox("LightL", car.transform, new Vector3(-0.72f, 0.68f, 2.16f), new Vector3(0.42f, 0.22f, 0.08f), new Color(1f, 0.94f, 0.55f), false);
            MakeBox("LightR", car.transform, new Vector3(0.72f, 0.68f, 2.16f), new Vector3(0.42f, 0.22f, 0.08f), new Color(1f, 0.94f, 0.55f), false);

            // 4 Wheels
            Vector3[] wheels = new Vector3[]
            {
                new Vector3(-1.05f, 0.34f, 1.28f), new Vector3(1.05f, 0.34f, 1.28f),
                new Vector3(-1.05f, 0.34f, -1.28f), new Vector3(1.05f, 0.34f, -1.28f)
            };
            for (int i = 0; i < wheels.Length; i++)
            {
                GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                w.name = "Wheel_" + i;
                w.transform.SetParent(car.transform, false);
                w.transform.localPosition = wheels[i];
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                w.transform.localScale = new Vector3(0.68f, 0.20f, 0.68f);
                KillCollider(w);
                w.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.12f, 0.12f, 0.15f), 0.15f);
            }
        }

        public static void BuildPunchingBag(Transform parent, Vector3 pos)
        {
            GameObject bag = new GameObject("PunchingBag");
            bag.transform.SetParent(parent, false);
            bag.transform.position = pos;

            GameObject stand = MakeBox("Stand", bag.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.1f, 0.24f, 1.1f), new Color(0.2f, 0.22f, 0.26f), true);
            GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "RedLeatherBag";
            cyl.transform.SetParent(bag.transform, false);
            cyl.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            cyl.transform.localScale = new Vector3(0.72f, 0.95f, 0.72f);
            KillCollider(cyl);
            cyl.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.86f, 0.18f, 0.18f), 0.45f);
        }

        public static void BuildBoxingRingCornerPosts(Transform parent, Vector3 centerPos, float halfSize)
        {
            Color[] postCols = new Color[]
            {
                new Color(0.92f, 0.22f, 0.22f), new Color(0.20f, 0.56f, 0.96f),
                new Color(0.95f, 0.95f, 0.98f), new Color(0.95f, 0.95f, 0.98f)
            };
            Vector3[] corners = new Vector3[]
            {
                centerPos + new Vector3(-halfSize, 0f, -halfSize),
                centerPos + new Vector3(halfSize, 0f, -halfSize),
                centerPos + new Vector3(-halfSize, 0f, halfSize),
                centerPos + new Vector3(halfSize, 0f, halfSize)
            };
            for (int i = 0; i < 4; i++)
            {
                MakeBox("RingPost_" + i, parent, corners[i] + Vector3.up * 0.95f, new Vector3(0.38f, 1.9f, 0.38f), postCols[i], true);
            }
        }

        public static void BuildExitFloorSign(Transform parent, Vector3 pos)
        {
            GameObject sign = new GameObject("YellowExitSign");
            sign.transform.SetParent(parent, false);
            sign.transform.position = pos;

            GameObject board = MakeBox("AFrame", sign.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.95f, 1.1f, 0.22f), new Color(0.98f, 0.80f, 0.14f), false);
            board.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider) KillCollider(go);
            go.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(color, 0.28f);
            return go;
        }

        private static void KillCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Object.Destroy(c);
                else Object.DestroyImmediate(c);
            }
        }
    }
}
