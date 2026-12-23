using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Random = System.Random;

// ForestGame çevre tasarımını tek kök altında kurar. Tekrar çalıştırmak güvenlidir:
// önceki kökü siler, aynı tohumla yeniden kurar. Terrain, özler ve oyun nesneleri değişmez.
public static class ForestRegionBuilder
{
    const string RootName = "ForestRegions";
    const string Folder = "Assets/Materials/Regions";
    const string Pack = "Assets/BluBlu Games/Low Poly Forest Mini Pack/";
    const int SolidLayer = 2; // Ignore Raycast: oyuncuyu durdurur, kurdun zemin ışınını etkilemez.

    static readonly Color Parchment = Hex("DDD0AE"), Sage = Hex("78866B"), Forest = Hex("34483B"),
        AntiqueGold = Hex("AC925C"), Ink = Hex("554437");

    sealed class Region
    {
        public string Orb, Name;
        public Color Tone;
        public Action<Site> Build;
    }

    // Özün çevresindeki yerel eksen: Forward patika boyunca ağaçtan uzağa, Right patikaya dik.
    sealed class Site
    {
        public Transform Root;
        public Vector3 Center, Forward, Right;
        public Color Tone;
        public Material Glow;
        public Vector3 At(float forward, float right) => Ground(Center + Forward * forward + Right * right);
        public float Yaw(float offset = 0) => Quaternion.LookRotation(-Forward).eulerAngles.y + offset;
    }

    static readonly Region[] Regions =
    {
        new Region { Orb = "LightOrb_Runes", Name = "Kadim Harabeler", Tone = Hex("8E6FA8"), Build = Ruins },
        new Region { Orb = "LightOrb", Name = "Işık Koruluğu", Tone = Hex("D2AC5E"), Build = LightGrove },
        new Region { Orb = "LightOrb_Blocks", Name = "Taş Geçit", Tone = Hex("C9783F"), Build = StonePass },
        new Region { Orb = "LightOrb_Memory", Name = "Unutulmuş Koruluk", Tone = Hex("5F8CA6"), Build = LostGrove },
        new Region { Orb = "LightOrb_Alchemy", Name = "Simya Mabedi", Tone = Hex("7FA36B"), Build = Shrine }
    };

    static Terrain terrain;
    static Vector3[] trees;
    static float[,,] splat;
    static int pathLayer;
    static Random random;
    static Dictionary<string, Material> materials;
    static List<Mesh> meshes;
    static Material stone, darkStone, wood, bark, gold, goldGlow;

    [MenuItem("The Last Light/Çevre Tasarımı/Bölgeleri Kur veya Yenile")]
    public static void Build()
    {
        if (!Ready()) return;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Materials", "Regions");
        Clear();
        Physics.SyncTransforms();
        random = new Random(1907);
        materials = new Dictionary<string, Material>();
        meshes = new List<Mesh>();
        var data = terrain.terrainData;
        trees = data.treeInstances.Select(t =>
            Vector3.Scale(t.position, data.size) + terrain.transform.position).ToArray();
        splat = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
        pathLayer = Array.FindIndex(data.terrainLayers, l => l && l.name == "SandPolygon_01");

        stone = Lit("Stone", Hex("8C8776"), default);
        darkStone = Lit("StoneDark", Hex("5D5A4E"), default);
        wood = Lit("Wood", Hex("6B5644"), default);
        bark = Lit("Bark", Hex("5A4433"), default);
        gold = Lit("Gold", AntiqueGold, AntiqueGold * .12f, .45f, .35f);
        goldGlow = Lit("GoldGlow", AntiqueGold, new Color(1f, .74f, .36f) * 2f);

        var root = new GameObject(RootName).transform;
        var heart = Object<ForestHeart>().transform.position;
        foreach (var region in Regions)
        {
            var orb = GameObject.Find(region.Orb).transform.position;
            var site = CreateSite(root, region, orb, heart);
            region.Build(site);
            Dress(site);
            Trail(root, region, heart, site);
        }
        FingerPost(root, heart);
        AncientTree(root);
        Atmosphere(root);
        TintRunes(Tinted("Runes_Kadim Harabeler", "M_Runes", .26f));
        SaveMeshes();
        Colliders(root);

        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            if (r.bounds.size.magnitude < 1.6f) r.shadowCastingMode = ShadowCastingMode.Off;
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log($"ForestRegions kuruldu | {root.GetComponentsInChildren<Renderer>().Length} çizici, " +
            $"{root.GetComponentsInChildren<Light>().Length} gölgesiz ışık, " +
            $"{root.GetComponentsInChildren<Collider>().Length} çarpıştırıcı. Sahneyi kaydedin (Ctrl+S).");
    }

    [MenuItem("The Last Light/Çevre Tasarımı/Bölgeleri Kaldır")]
    public static void Remove()
    {
        if (!Ready()) return;
        Clear();
        TintRunes(AssetDatabase.LoadAssetAtPath<Material>(Pack + "Materials/M_Runes.mat"));
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("ForestRegions kaldırıldı. Sis, ay ışığı ve gökyüzü ayarları sahnede kalır.");
    }

    // Yerleşim bittikten sonra çalışır, böylece hiçbir dekorun yeri değişmez.
    // Hepsi Ignore Raycast katmanında: oyuncuyu durdurur, kurdun zemin ışınına girmez.
    static void Colliders(Transform root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>())
        {
            string n = t.name;
            if (n == "Pano") Solid(t).AddComponent<BoxCollider>();
            else if (n.StartsWith("Tabela • ")) Post(t, .1f, 2.4f);
            else if (n == "Yol taşı") Post(t, .36f, 1f);
            else if (n == "Sütun parçası") Convex(t);
            else if (n == "Altın kemer")
                foreach (int side in new[] { -1, 1 })
                {
                    var foot = Post(t, .26f, 3f);
                    foot.center += Vector3.right * side * 2.7f;
                }
        }
        // Tepedeki eski taş dekorlardan çarpıştırıcısı olmayanlar.
        string[] large = { "SM_Rune", "SM_StoneWall", "SM_Rock", "SM_Campfire", "SM_Fence" };
        foreach (var o in SceneManager.GetActiveScene().GetRootGameObjects())
            if (large.Any(p => o.name.StartsWith(p)) && !o.GetComponentInChildren<Collider>())
                foreach (var f in o.GetComponentsInChildren<MeshFilter>()) Convex(f.transform);
    }

    static GameObject Solid(Transform t)
    {
        t.gameObject.layer = SolidLayer;
        return t.gameObject;
    }

    static CapsuleCollider Post(Transform t, float radius, float height)
    {
        var c = Solid(t).AddComponent<CapsuleCollider>();
        c.radius = radius;
        c.height = height;
        c.center = Vector3.up * height / 2;
        return c;
    }

    static void Convex(Transform t)
    {
        var c = Solid(t).AddComponent<MeshCollider>();
        c.sharedMesh = t.GetComponent<MeshFilter>().sharedMesh;
        c.convex = true;
    }

    static bool Ready()
    {
        terrain = Terrain.activeTerrain;
        if (!Application.isPlaying && SceneManager.sceneCount == 1 && terrain &&
            SceneManager.GetActiveScene().name == "ForestGame") return true;
        Debug.LogError("Edit Mode'da yalnızca ForestGame sahnesini açın.");
        return false;
    }

    static void Clear()
    {
        var old = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
        if (old) UnityEngine.Object.DestroyImmediate(old);
    }

    // ---------------------------------------------------------------- Bölgeler

    static void Ruins(Site s)
    {
        var runes = Tinted("Runes_Kadim Harabeler", "M_Runes", .26f);
        PointLight(s.Root, s.At(-7f, 0) + Vector3.up * 4f, s.Tone, 11f, 15f); // Tepeye çıkışı aydınlatır.
        for (int i = 0; i < 6; i++)
        {
            float angle = Mathf.Lerp(-75, 75, i / 5f) * Mathf.Deg2Rad;
            Prop(s, i % 2 == 0 ? "SM_RuneStone_02" : "SM_RuneStone_03", Mathf.Cos(angle) * 6.5f, Mathf.Sin(angle) * 6f,
                1.05f + .15f * (i % 3), s.Yaw(angle * Mathf.Rad2Deg), .9f, true, runes);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Column(s, -2.5f, side * 4.2f, side < 0 ? 2.9f : 1.5f, true);
            Prop(s, "SM_StoneWall_01", 1f, side * 6f, 1.2f, s.Yaw(90), .8f, true);
            Prop(s, "SM_Rune_01", -5f, side * 3.6f, 1.2f, s.Yaw(side * 20), .5f, false, runes);
        }
    }

    static void LightGrove(Site s)
    {
        var crystal = Lit("Crystal", Hex("C79F55"), new Color(1f, .70f, .30f) * .75f, .1f, .8f);
        foreach (var spot in new[] { (-3f, -3.4f, 1.5f), (3.2f, 3.6f, 1.9f), (4.6f, -3.8f, 2.3f), (-4.4f, 4f, 1.1f), (0.5f, 4.6f, 1.3f), (.5f, -4.8f, 1.6f) })
            Crystals(s, spot.Item1, spot.Item2, spot.Item3, crystal);
        Arch(s, 6f, 5.4f, 4.3f);
        for (int i = 0; i < 9; i++)
            Prop(s, i % 2 == 0 ? "SM_Flower_01" : "SM_Flower_02", Range(-6, 6), Side() * Range(2, 5), Range(1.3f, 2.1f), Range(0, 360), .3f, false);
    }

    static void StonePass(Site s)
    {
        // Geçit özden önce patikayı çerçeveler; üst kiriş çarpıştırıcısızdır.
        const float half = 3.1f, height = 4.2f;
        Vector3 left = s.At(-4f, -half), right = s.At(-4f, half);
        float top = Mathf.Max(left.y, right.y) + height; // Eğimde iki sütun aynı kotta biter.
        Column(s, -4f, -half, top - left.y, false, true);
        Column(s, -4f, half, top - right.y, false, true);
        var beam = Mesh(s.Root, "Kiriş", Box(half * 2 + 2f, .55f, .95f), stone,
            Flat((left + right) / 2, top + .27f), Quaternion.LookRotation(s.Forward));
        Mesh(beam, "Altın şerit", Box(half * 2 + 1.2f, .08f, 1f), gold, beam.position, beam.rotation);
        Mesh(s.Root, "Üst taş", Box(2.4f, .5f, .8f), darkStone, Flat((left + right) / 2, top + .8f),
            beam.rotation * Quaternion.Euler(0, 0, 2));

        float[] heights = { 3.4f, 1.3f, 2.5f, .8f };
        for (int i = 0; i < 4; i++) Column(s, 1.5f + i / 2 * 3.8f, (i % 2 * 2 - 1) * 4f, heights[i], true);
        Brazier(s, -5.4f, -4.3f, Hex("E07B35"));
        Brazier(s, 5f, 3f, Hex("E07B35"));
        for (int i = 0; i < 7; i++)
            Prop(s, i % 2 == 0 ? "SM_Rock_05" : "SM_Rock_07", Range(-6, 8), Side() * Range(3.6f, 5.5f), Range(.7f, 1.3f), Range(0, 360), .9f, true);
    }

    static void LostGrove(Site s)
    {
        var blue = Tinted("Mushroom_Unutulmuş Koruluk", "M_Mushroom", .57f);
        for (int i = 0; i < 9; i++)
        {
            float scale = i < 3 ? Range(9, 13) : Range(3.5f, 6.5f);
            Prop(s, i % 2 == 0 ? "SM_Mushroom_01" : "SM_Mushroom_02", -5f + i * 1.4f, (i % 2 * 2 - 1) * Range(3, 4.8f),
                scale, Range(0, 360), scale * .1f, i < 3, blue);
        }
        for (int i = 0; i < 22; i++)
            Prop(s, i % 2 == 0 ? "SM_Mushroom_01" : "SM_Mushroom_02", Range(-7, 7), Side() * Range(1.9f, 5), Range(1f, 2.4f), Range(0, 360), .25f, false, blue);
        Prop(s, "SM_FallenTree", 4.5f, -4.2f, 1.25f, s.Yaw(65), 1.3f, true);
        Prop(s, "SM_Stump_01", -3f, 4.4f, 1.3f, 40, .9f, true);
        Prop(s, "SM_Stump_01", 6f, 3.8f, 1f, 200, .8f, true);
    }

    static void Shrine(Site s)
    {
        // Sunak patikanın kenarında durur, öz ve geçiş yolu açık kalır.
        float side = Openness(s, 1) > Openness(s, -1) ? 1 : -1;
        var center = s.At(4.6f, side * 2.7f);
        var face = Quaternion.LookRotation(Flat(s.Center - center, 0));
        var altar = new GameObject("Kadim sunak").transform;
        altar.SetParent(s.Root, false);
        altar.SetPositionAndRotation(center, face);

        Local(altar, "Basamak", Lathe(8, (0, -.3f), (2.1f, -.3f), (2.1f, .16f), (1.75f, .2f), (1.75f, .42f), (0, .42f)), darkStone, Vector3.zero);
        Local(altar, "Sunak taşı", Lathe(8, (.75f, .42f), (.62f, .55f), (.42f, .75f), (.42f, 1.05f), (.78f, 1.25f), (.78f, 1.4f), (0, 1.4f)), stone, Vector3.zero);
        Local(altar, "Altın halka", Lathe(16, (.79f, 1.29f), (.83f, 1.29f), (.83f, 1.35f), (.79f, 1.35f)), gold, Vector3.zero);
        Local(altar, "Kazan", Lathe(12, (0, 1.4f), (.18f, 1.42f), (.36f, 1.6f), (.4f, 1.8f), (.34f, 1.8f), (.28f, 1.62f), (0, 1.55f)), gold, Vector3.zero);
        Flame(altar, new Vector3(0, 1.7f, 0), s.Tone, .85f);
        var vial = Lit("Vial", Hex("7FA36B"), Hex("7FA36B") * 1.6f, 0, .8f);
        for (int i = 0; i < 4; i++)
        {
            float a = (i * 34 + 130) * Mathf.Deg2Rad;
            Local(altar, "Simya şişesi", Lathe(8, (0, 0), (.09f, 0), (.12f, .1f), (.04f, .22f), (.04f, .32f), (.06f, .34f), (0, .34f)), vial,
                new Vector3(Mathf.Sin(a) * .62f, 1.4f, Mathf.Cos(a) * .62f));
        }
        for (int i = 0; i < 4; i++)
        {
            float a = (i * 90 + 45) * Mathf.Deg2Rad;
            var foot = new Vector3(Mathf.Sin(a) * 1.5f, .42f, Mathf.Cos(a) * 1.5f);
            Local(altar, "Sütun", Lathe(8, (.2f, 0), (.2f, .12f), (.12f, .2f), (.1f, 2.5f), (.2f, 2.65f), (.2f, 2.78f), (0, 2.78f)), stone, foot);
            var vine = new List<Vector3>();
            for (int k = 0; k <= 18; k++)
            {
                float t = k / 18f;
                vine.Add(foot + new Vector3(Mathf.Cos(t * 13 + i) * .15f, t * 2.7f, Mathf.Sin(t * 13 + i) * .15f));
            }
            // Dört sarmaşık sunağın üzerinde birleşir.
            for (int k = 1; k <= 8; k++)
            {
                float t = k / 8f;
                vine.Add(Vector3.Lerp(vine[18], new Vector3(0, 4.2f, 0), t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .45f);
            }
            Local(altar, "Sarmaşık", Tube(vine, .035f, .02f, 5), gold, Vector3.zero);
        }
        Local(altar, "Tepe tomurcuğu", Bud(.24f), vial, new Vector3(0, 4.1f, 0));
        var box = altar.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 1.2f, 0);
        box.size = new Vector3(3.4f, 3f, 3.4f);
        altar.gameObject.layer = SolidLayer;

        for (int i = 0; i < 5; i++)
            Prop(s, i % 2 == 0 ? "SM_Thorn_03" : "SM_Root_01", Range(-6, 7), Side() * Range(4.2f, 5.5f), Range(1, 1.6f), Range(0, 360), 1f, false);
        Column(s, -3.5f, -side * 3.8f, 2.2f, true);
        Column(s, 2.5f, -side * 4.2f, 1.2f, true);
    }

    static void Dress(Site s)
    {
        var sigil = AssetMaterial("Sigil_" + s.Root.name, Shader.Find("The Last Light/Forest Sigil"));
        sigil.SetColor("_Color", s.Tone * .32f);
        sigil.SetFloat("_Petals", 6 + s.Root.GetSiblingIndex() * 2);
        var center = Ground(s.Center);
        Mesh(s.Root, "Zemin madalyonu", Draped(center, 2.6f), sigil, center, Quaternion.identity);

        PointLight(s.Root, center + Vector3.up * 3.4f - s.Forward * 1.5f, s.Tone, 13f, 15f);
        PointLight(s.Root, Ground(center + s.Forward * 6f) + Vector3.up * 2.4f, s.Tone, 8f, 12f);
        Particles(s.Root, "Işık zerreleri", center + Vector3.up * 1.6f, new Vector3(13, 3, 13), s.Tone, .05f, .12f, 9, 45, .85f, .25f);
        Particles(s.Root, "Renkli sis", center + Vector3.up * .7f, new Vector3(15, .6f, 15), s.Tone, 4.5f, 7.5f, 1.6f, 16, .11f, .12f, "Forest Mist");
    }

    // ------------------------------------------------------- Yönlendirme işaretleri

    static void Trail(Transform root, Region region, Vector3 heart, Site site)
    {
        var parent = new GameObject("Patika • " + region.Name).transform;
        parent.SetParent(root, false);
        var glyphs = region.Orb == "LightOrb_Runes" ? .26f : region.Orb == "LightOrb" ? .61f :
            region.Orb == "LightOrb_Blocks" ? .56f : region.Orb == "LightOrb_Memory" ? .05f : .79f;
        var material = Tinted("Runes_" + region.Name, "M_Runes", glyphs);
        var lamp = Lit("Lamp_" + region.Name, region.Tone, region.Tone * 2.4f);
        Vector3 to = Flat(site.Center - heart, 0);
        float length = to.magnitude;
        to.Normalize();
        var across = Vector3.Cross(Vector3.up, to);
        int side = 1;
        for (float d = 15f; d < length - 8f; d += 8.5f, side = -side)
        {
            // Düz çizgiye en yakın patika kenarını bul.
            if (!Edge(heart + to * d, across * side, out var spot)) continue;
            bool sign = d < 16f;
            if (sign) Sign(parent, region, spot, to, lamp);
            else
            {
                var marker = new GameObject("Yol taşı").transform;
                marker.SetParent(parent, false);
                marker.position = spot;
                var rune = Prefab(marker, "SM_Rune_01", spot, Quaternion.LookRotation(-to).eulerAngles.y, 1.15f, material);
                Strip(rune);
                Mesh(marker, "Fener", Bud(.13f), lamp, spot + Vector3.up * 1.12f, Quaternion.identity);
            }
        }
    }

    static bool Edge(Vector3 near, Vector3 across, out Vector3 spot)
    {
        spot = default;
        for (float o = 0; o < 14; o += .4f)
        for (int flip = 1; flip >= -1; flip -= 2)
        {
            var p = Ground(near + across * o * flip);
            float w = PathWeight(p);
            if (w < .12f || w > .45f || Slope(p) > 34 || TreeDistance(p) < 1.7f) continue;
            if (Blocked(p, .5f)) continue;
            spot = p;
            return true;
        }
        return false;
    }

    static void Sign(Transform parent, Region region, Vector3 p, Vector3 travel, Material lamp)
    {
        var sign = new GameObject("Tabela • " + region.Name).transform;
        sign.SetParent(parent, false);
        sign.SetPositionAndRotation(p, Quaternion.LookRotation(travel)); // -Z yüzü merkezden gelen oyuncuya bakar.
        Local(sign, "Direk", Lathe(6, (.09f, -.4f), (.09f, .15f), (.06f, .25f), (.05f, 2.35f), (0, 2.45f)), wood, Vector3.zero);
        Plank(sign, region.Name, new Vector3(0, 1.65f, -.09f), Quaternion.identity, 2.05f, false);
        // Art Nouveau kıvrımı ve bölge renginde fener.
        Local(sign, "Kıvrım", Tube(Curl(), .028f, .014f, 5), gold, new Vector3(0, 2.1f, 0));
        Local(sign, "Fener", Bud(.17f), lamp, new Vector3(.62f, 1.98f, 0));
        Local(sign, "Fener ipi", Box(.012f, .16f, .012f), gold, new Vector3(.62f, 2.26f, 0));
    }

    static void FingerPost(Transform root, Vector3 heart)
    {
        var post = new GameObject("Yön direği").transform;
        post.SetParent(root, false);
        post.position = Ground(new Vector3(-3.6f, 0, 4f));
        Local(post, "Direk", Lathe(8, (.16f, -.4f), (.16f, .2f), (.09f, .35f), (.075f, 3.5f), (.13f, 3.55f), (0, 3.8f)), wood, Vector3.zero);
        Local(post, "Tepe feneri", Bud(.2f), goldGlow, new Vector3(0, 3.7f, 0));
        for (int i = 0; i < Regions.Length; i++)
        {
            var to = Flat(GameObject.Find(Regions[i].Orb).transform.position - post.position, 0).normalized;
            var rotation = Quaternion.LookRotation(Vector3.Cross(to, Vector3.up)); // Tahtanın +X ucu hedefe bakar.
            var height = new Vector3(0, 3.2f - i * .42f, 0);
            Plank(post, Regions[i].Name, height + to * .95f, rotation, 1.9f, true);
            Local(post, "Bölge taşı", Bud(.07f), Lit("Lamp_" + Regions[i].Name, Regions[i].Tone, Regions[i].Tone * 2.4f),
                height + to * .1f + rotation * Vector3.back * .11f);
        }
        PointLight(post, post.position + new Vector3(.4f, 3.4f, -1.2f), Hex("D2AC5E"), 3.2f, 6f);
        var body = post.gameObject.AddComponent<CapsuleCollider>();
        body.center = Vector3.up * 1.5f;
        body.height = 3;
        body.radius = .15f;
        post.gameObject.layer = SolidLayer;
    }

    static void Plank(Transform parent, string label, Vector3 position, Quaternion rotation, float width, bool pointed)
    {
        var plank = new GameObject("Tahta • " + label).transform;
        plank.SetParent(parent, false);
        plank.localPosition = position;
        plank.localRotation = rotation;
        Local(plank, "Pano", Board(width, .36f, .06f, pointed), wood, Vector3.zero);
        Local(plank, "Altın çerçeve", Board(width + .05f, .41f, .035f, pointed), gold, Vector3.zero);
        for (int side = 0; side < (pointed ? 2 : 1); side++)
        {
            var text = new GameObject("Yazı").AddComponent<TextMeshPro>();
            text.transform.SetParent(plank, false);
            text.transform.localPosition = new Vector3(0, 0, side == 0 ? -.036f : .036f);
            text.transform.localRotation = Quaternion.Euler(0, side * 180, 0);
            text.rectTransform.sizeDelta = new Vector2(width - .3f, .34f);
            text.text = label;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = .5f;
            text.fontSizeMax = 2.1f;
            text.color = Parchment;
            text.fontStyle = FontStyles.Bold;
        }
        var lod = plank.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(.02f, plank.GetComponentsInChildren<Renderer>()) });
        lod.RecalculateBounds();
    }

    // ---------------------------------------------------------------- Kadim Ağaç

    static void AncientTree(Transform root)
    {
        var heart = Object<ForestHeart>();
        var willow = GameObject.Find("SM_Tree_Color_2");
        var tree = new GameObject("Kadim Ağaç süslemesi").transform;
        tree.SetParent(root, false);
        var center = Ground(willow ? willow.transform.position : heart.transform.position);
        tree.position = center;

        // Söğüt modeli ve konumu değişmez; yalnızca hafif ışıltı eklenir.
        var veins = Veins(willow, tree, center);
        var veinMaterial = Lit("TreeVeins", AntiqueGold, new Color(1f, .74f, .36f) * .8f);
        var veinRenderer = Local(tree, "Altın damarlar", veins, veinMaterial, Vector3.zero).GetComponent<Renderer>();

        var light = PointLight(tree, center + new Vector3(0, 5.2f, -2.2f), Hex("E8C078"), 4f, 13f);
        var motes = Particles(tree, "Altın zerreler", center + Vector3.up * 3f, new Vector3(9, 5, 9), Hex("E8C078"), .05f, .13f, 5, 140, .9f, .3f);
        tree.gameObject.AddComponent<AncientTreeGlow>().Configure(heart, veinRenderer, light, motes);
    }

    // Damarlar söğüdün gerçek kabuk yüzeyine ışınla oturtulur.
    static Mesh Veins(GameObject willow, Transform tree, Vector3 center)
    {
        var temporary = new List<MeshCollider>();
        if (willow)
            foreach (var filter in willow.GetComponentsInChildren<MeshFilter>())
            {
                var used = filter.GetComponent<MeshRenderer>().sharedMaterials;
                for (int m = 0; m < used.Length && m < filter.sharedMesh.subMeshCount; m++)
                {
                    if (!used[m] || used[m].name != "TreeBark") continue;
                    var part = new Mesh { indexFormat = IndexFormat.UInt32, vertices = filter.sharedMesh.vertices, triangles = filter.sharedMesh.GetTriangles(m) };
                    var probe = new GameObject("probe") { hideFlags = HideFlags.HideAndDontSave };
                    probe.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                    probe.transform.localScale = filter.transform.lossyScale;
                    var collider = probe.AddComponent<MeshCollider>();
                    collider.sharedMesh = part;
                    temporary.Add(collider);
                }
            }
        Physics.SyncTransforms();
        var pieces = new List<CombineInstance>();
        for (int i = 0; i < 7; i++)
        {
            var run = new List<Vector3>();
            for (int k = 0; k <= 26; k++)
            {
                float h = .35f + k * .2f, angle = i * 51.4f + Mathf.Sin(k * .33f + i) * 26f + k * 3f;
                var outward = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                var ray = new Ray(center + Vector3.up * h + outward * 5f, -outward);
                float best = float.MaxValue;
                foreach (var c in temporary)
                    if (c.Raycast(ray, out var hit, 5f) && hit.distance < best) best = hit.distance;
                if (best < 3.4f || best > 5f) { Flush(run, pieces); continue; } // Dala çarpan noktaları atla.
                run.Add(ray.GetPoint(best - .02f) - center);
            }
            Flush(run, pieces);
        }
        foreach (var c in temporary)
        {
            UnityEngine.Object.DestroyImmediate(c.sharedMesh);
            UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
        var mesh = new Mesh();
        if (pieces.Count > 0) mesh.CombineMeshes(pieces.ToArray(), true, false);
        return mesh;
    }

    static void Flush(List<Vector3> run, List<CombineInstance> pieces)
    {
        if (run.Count > 3) pieces.Add(new CombineInstance { mesh = Tube(run, .04f, .018f, 5) });
        run.Clear();
    }

    // ---------------------------------------------------------------- Atmosfer

    static void Atmosphere(Transform root)
    {
        var sky = AssetMaterial("ForestSky", Shader.Find("The Last Light/Forest Sky"));
        var moon = Quaternion.Euler(-26, 24, 0) * Vector3.forward;
        sky.SetVector("_MoonDir", moon);
        sky.SetColor("_Day", Hex("98977A"));
        RenderSettings.skybox = sky;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Hex("1E2A26");
        RenderSettings.fogDensity = .025f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Hex("2F3B36");

        var sun = Object<ForestAtmosphere>().directionalLight;
        sun.color = Hex("C9D6CB");
        sun.intensity = .42f;
        sun.shadowStrength = .8f;
        sun.transform.rotation = Quaternion.Euler(44, 24 + 180, 0);
        EditorUtility.SetDirty(sun);

        const string path = Folder + "/ForestVintageProfile.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        var color = Add<ColorAdjustments>(profile);
        color.postExposure.Override(.65f);
        color.contrast.Override(6);
        color.saturation.Override(-18);
        color.colorFilter.Override(Hex("FFF6E2"));
        var tone = Add<SplitToning>(profile);
        tone.shadows.Override(Hex("5E7568"));
        tone.highlights.Override(Hex("9C8A62"));
        tone.balance.Override(-10);
        var bloom = Add<Bloom>(profile);
        bloom.threshold.Override(.95f);
        bloom.intensity.Override(.8f);
        bloom.scatter.Override(.68f);
        bloom.tint.Override(Hex("F6E6C4"));
        var vignette = Add<Vignette>(profile);
        vignette.intensity.Override(.3f);
        vignette.smoothness.Override(.5f);
        vignette.color.Override(Hex("1A140E"));
        var grain = Add<FilmGrain>(profile);
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(.16f);
        EditorUtility.SetDirty(profile);

        var volume = new GameObject("Masal kitabı renkleri").AddComponent<Volume>();
        volume.transform.SetParent(root, false);
        volume.isGlobal = true;
        volume.priority = 1;
        volume.sharedProfile = profile;
    }

    static T Add<T>(VolumeProfile profile) where T : VolumeComponent
    {
        var component = profile.Add<T>();
        component.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(component, profile);
        return component;
    }

    // ---------------------------------------------------------------- Parçalar

    static Vector3 Column(Site s, float f, float r, float height, bool broken, bool exact = false)
    {
        var p = exact ? s.At(f, r) : Spot(s, f, r, .7f, true, out var free) ? free : Vector3.positiveInfinity;
        if (float.IsInfinity(p.x)) return p;
        var column = new GameObject(broken ? "Kırık sütun" : "Taş sütun").transform;
        column.SetParent(s.Root, false);
        column.SetPositionAndRotation(p, Quaternion.Euler(broken ? Range(-4, 4) : 0, s.Yaw(), broken ? Range(-4, 4) : 0));
        var body = broken
            ? Lathe(8, (.62f, -.5f), (.62f, .22f), (.44f, .36f), (.38f, height), (.2f, height + .16f), (0, height - .05f))
            : Lathe(8, (.68f, -.5f), (.68f, .25f), (.48f, .42f), (.4f, height - .55f), (.62f, height - .3f), (.66f, height), (0, height));
        Local(column, "Gövde", body, stone, Vector3.zero);
        if (!broken || height > 2f)
            Local(column, "Altın bilezik", Lathe(8, (.44f, .75f), (.475f, .77f), (.475f, .86f), (.43f, .88f)), gold, Vector3.zero);
        var c = column.gameObject.AddComponent<CapsuleCollider>();
        c.radius = .5f;
        c.height = height + .5f;
        c.center = Vector3.up * height / 2;
        column.gameObject.layer = SolidLayer;
        if (broken && height < 2.6f)
            Mesh(s.Root, "Sütun parçası", Lathe(8, (0, 0), (.36f, .05f), (.38f, .8f), (.1f, .9f), (0, .8f)), stone,
                p + s.Right * .9f + Vector3.up * .3f, Quaternion.Euler(86, Range(0, 360), 0));
        return p;
    }

    static void Brazier(Site s, float f, float r, Color flame)
    {
        var p = s.At(f, r);
        var bowl = new GameObject("Mangal").transform;
        bowl.SetParent(s.Root, false);
        bowl.position = p;
        Local(bowl, "Taş kaide", Lathe(8, (.4f, -.3f), (.4f, .15f), (.2f, .3f), (.17f, .8f), (.46f, 1.05f), (.5f, 1.2f), (.4f, 1.2f), (0, 1.05f)), darkStone, Vector3.zero);
        Flame(bowl, new Vector3(0, 1.2f, 0), flame, 1f);
        var c = bowl.gameObject.AddComponent<CapsuleCollider>();
        c.radius = .4f; c.height = 1.6f; c.center = Vector3.up * .6f;
        bowl.gameObject.layer = SolidLayer;
    }

    static void Crystals(Site s, float f, float r, float size, Material material)
    {
        if (!Spot(s, f, r, .8f, true, out var p)) return;
        var cluster = new GameObject("Kristal kümesi").transform;
        cluster.SetParent(s.Root, false);
        cluster.position = p;
        for (int i = 0; i < 6; i++)
        {
            float h = size * (i == 0 ? 1 : Range(.35f, .7f)), w = h * Range(.12f, .17f), a = i * 72f + Range(-15, 15);
            var shard = Local(cluster, "Kristal", Lathe(6, (w * .75f, -.25f), (w, h * .62f), (0, h)), material,
                i == 0 ? Vector3.zero : Quaternion.Euler(0, a, 0) * Vector3.forward * size * .2f);
            shard.localRotation = i == 0 ? Quaternion.Euler(4, a, 3) : Quaternion.Euler(0, a, 0) * Quaternion.Euler(Range(16, 34), 0, 0);
        }
        var c = cluster.gameObject.AddComponent<CapsuleCollider>();
        c.radius = size * .26f; c.height = size; c.center = Vector3.up * size * .45f;
        cluster.gameObject.layer = SolidLayer;
    }

    // Patikanın üzerinde asma dalı biçimli altın kemer.
    static void Arch(Site s, float f, float width, float height)
    {
        var center = s.At(f, 0);
        var arch = new GameObject("Altın kemer").transform;
        arch.SetParent(s.Root, false);
        arch.SetPositionAndRotation(center, Quaternion.LookRotation(s.Forward));
        for (int strand = 0; strand < 3; strand++)
        {
            var points = new List<Vector3>();
            for (int k = 0; k <= 40; k++)
            {
                float t = k / 40f, a = Mathf.PI * t, twist = t * 16f + strand * 2.09f;
                points.Add(new Vector3(-Mathf.Cos(a) * width / 2 + Mathf.Cos(twist) * .13f,
                    Mathf.Pow(Mathf.Sin(a), .72f) * height - .2f + Mathf.Sin(twist) * .1f, Mathf.Sin(twist) * .13f));
            }
            Local(arch, "Dal", Tube(points, .075f, .075f, 6), strand == 0 ? gold : bark, Vector3.zero);
        }
        for (int i = 1; i < 10; i++)
        {
            float a = Mathf.PI * i / 10f;
            var at = new Vector3(-Mathf.Cos(a) * width / 2, Mathf.Pow(Mathf.Sin(a), .72f) * height - .2f, 0);
            Local(arch, "Yaprak", Leaf(.5f), gold, at).localRotation = Quaternion.Euler(0, i % 2 * 180, i * 18 - 90);
            if (i % 2 == 0) continue;
            Local(arch, "Fener", Bud(.12f), goldGlow, at + Vector3.down * .42f);
            Local(arch, "Fener ipi", Box(.012f, .3f, .012f), gold, at + Vector3.down * .2f);
        }
    }

    static void Prop(Site s, string prefab, float f, float r, float scale, float yaw, float clear, bool solid, Material material = null)
    {
        if (!Spot(s, f, r, clear, solid, out var p)) return;
        var o = Prefab(s.Root, prefab, p, yaw, scale, material);
        if (solid)
            foreach (var c in o.GetComponentsInChildren<Transform>()) c.gameObject.layer = SolidLayer;
        else Strip(o);
        if (solid && !o.GetComponentInChildren<Collider>())
        {
            // Dev mantar: yalnızca sap engeldir, şapkanın altından geçilir.
            var c = o.AddComponent<CapsuleCollider>();
            c.radius = .035f; c.height = .28f; c.center = Vector3.up * .1f;
        }
    }

    static GameObject Prefab(Transform parent, string name, Vector3 p, float yaw, float scale, Material material = null)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "Prefabs/" + name + ".prefab");
        if (!source) throw new FileNotFoundException("Asset paketi eksik: " + name);
        var o = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
        o.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
        o.transform.localScale = Vector3.one * scale;
        // Pivotu ortada olan modelleri zemine hafifçe gömülü oturt.
        var renderers = o.GetComponentsInChildren<Renderer>();
        float bottom = renderers.Min(r => r.bounds.min.y), height = renderers.Max(r => r.bounds.max.y) - bottom;
        o.transform.position += Vector3.up * (p.y - bottom - Mathf.Min(.18f, height * .12f));
        if (material)
            foreach (var r in renderers) r.sharedMaterials = r.sharedMaterials.Select(_ => material).ToArray();
        return o;
    }

    static void Strip(GameObject o)
    {
        foreach (var c in o.GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    static void Flame(Transform parent, Vector3 local, Color color, float scale)
    {
        var fx = Particles(parent, "Alev", parent.TransformPoint(local), new Vector3(.3f, .05f, .3f) * scale, color,
            .35f * scale, .65f * scale, 16, 24, .55f, 0);
        var main = fx.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.7f, 1.2f);
        var velocity = fx.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.y = .9f * scale;
        velocity.x = velocity.z = 0f;
        var size = fx.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .2f));
        PointLight(parent, parent.TransformPoint(local + Vector3.up * .5f), color, 5f * scale, 8f);
    }

    static ParticleSystem Particles(Transform parent, string name, Vector3 position, Vector3 box, Color color,
        float minSize, float maxSize, float rate, int max, float alpha, float drift, string shader = "Alchemy Glow")
    {
        var o = new GameObject(name);
        o.transform.SetParent(parent, false);
        o.transform.SetPositionAndRotation(position, Quaternion.identity);
        var system = o.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.loop = main.playOnAwake = main.prewarm = true;
        main.duration = 8;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5, 9);
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        color.a = alpha;
        main.startColor = color;
        main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
        var emission = system.emission;
        emission.rateOverTime = rate;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;
        if (drift > 0)
        {
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = drift;
            noise.frequency = .25f;
            noise.quality = ParticleSystemNoiseQuality.Low;
        }
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(1, .65f), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var renderer = o.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = AssetMaterial(shader.Replace(" ", ""), Shader.Find("The Last Light/" + shader));
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.maxParticleSize = 2;
        return system;
    }

    static Light PointLight(Transform parent, Vector3 position, Color color, float intensity, float range)
    {
        var light = new GameObject("Işık").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return light;
    }

    // ---------------------------------------------------------------- Yerleşim

    static Site CreateSite(Transform root, Region region, Vector3 center, Vector3 heart)
    {
        // Patika yönü: çevredeki kum ağırlıklarının asal ekseni.
        float xx = 0, xz = 0, zz = 0;
        for (float x = -9; x <= 9; x += .5f)
        for (float z = -9; z <= 9; z += .5f)
        {
            if (x * x + z * z > 81) continue;
            float w = PathWeight(center + new Vector3(x, 0, z));
            xx += w * x * x; xz += w * x * z; zz += w * z * z;
        }
        float angle = .5f * Mathf.Atan2(2 * xz, xx - zz);
        var forward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        if (Vector3.Dot(forward, center - heart) < 0) forward = -forward;
        var holder = new GameObject(region.Name).transform;
        holder.SetParent(root, false);
        return new Site { Root = holder, Center = center, Forward = forward, Right = Vector3.Cross(Vector3.up, forward), Tone = region.Tone };
    }

    static bool Spot(Site s, float f, float r, float clear, bool solid, out Vector3 best)
    {
        best = default;
        // İstenen noktadan dışa doğru açılan sarmalda ilk uygun yer.
        for (int i = 0; i < 70; i++)
        {
            float a = i * 2.4f, d = .33f * Mathf.Sqrt(i);
            var p = s.At(f + Mathf.Cos(a) * d, r + Mathf.Sin(a) * d);
            float orb = Flat(p - s.Center, 0).magnitude;
            if (orb < (solid ? 2.4f + clear : 1.5f) || Slope(p) > 42) continue;
            if (solid && Mathf.Abs(Vector3.Dot(p - s.Center, s.Right)) < 1.7f + clear) continue;
            if (TreeDistance(p) < clear + .5f || Blocked(p, clear)) continue;
            best = p;
            return true;
        }
        return false;
    }

    static bool Blocked(Vector3 p, float radius)
    {
        Physics.SyncTransforms();
        return Physics.OverlapSphere(p + Vector3.up * .5f, radius, ~0, QueryTriggerInteraction.Ignore)
            .Any(c => !(c is TerrainCollider));
    }

    static float Openness(Site s, float side)
    {
        var p = s.At(4.6f, side * 3.5f);
        return trees.Where(t => Flat(t - p, 0).sqrMagnitude < 25).Count() * -1f;
    }

    static float TreeDistance(Vector3 p)
    {
        float best = float.MaxValue;
        foreach (var t in trees)
        {
            float x = t.x - p.x, z = t.z - p.z;
            best = Mathf.Min(best, x * x + z * z);
        }
        return Mathf.Sqrt(best);
    }

    static float PathWeight(Vector3 p)
    {
        var size = terrain.terrainData.size;
        var local = p - terrain.transform.position;
        int w = splat.GetLength(1), h = splat.GetLength(0);
        return splat[Mathf.Clamp((int)(local.z / size.z * h), 0, h - 1), Mathf.Clamp((int)(local.x / size.x * w), 0, w - 1), pathLayer];
    }

    static float Slope(Vector3 p)
    {
        var local = p - terrain.transform.position;
        return terrain.terrainData.GetSteepness(local.x / terrain.terrainData.size.x, local.z / terrain.terrainData.size.z);
    }

    static Vector3 Ground(Vector3 p) => Flat(p, terrain.transform.position.y + terrain.SampleHeight(p));
    static Vector3 Flat(Vector3 p, float y) => new Vector3(p.x, y, p.z);
    static float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    static float Side() => random.Next(2) * 2 - 1;
    static T Object<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var c); return c; }

    // ---------------------------------------------------------------- Malzemeler

    static Material AssetMaterial(string name, Shader shader, Material source = null)
    {
        if (materials.TryGetValue(name, out var cached)) return cached;
        string path = $"{Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = source ? new Material(source) : new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else material.shader = shader;
        EditorUtility.SetDirty(material);
        return materials[name] = material;
    }

    static Material Lit(string name, Color color, Color emission, float metallic = 0, float smoothness = .12f)
    {
        var m = AssetMaterial(name, Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        if (emission.maxColorComponent > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", emission);
        }
        return m;
    }

    // Asset paketi malzemesinin renk tonu kaydırılmış kopyası. Paket dosyaları değişmez.
    static Material Tinted(string name, string source, float hue)
    {
        var original = AssetDatabase.LoadAssetAtPath<Material>($"{Pack}Materials/{source}.mat");
        var m = AssetMaterial(name, original.shader, original);
        m.SetFloat("_Hue", hue);
        m.SetFloat("_Saturation", source == "M_Runes" ? .82f : .62f); // Neon yerine soluk masal kitabı tonları.
        return m;
    }

    static void TintRunes(Material material)
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (root.name.StartsWith("SM_Rune"))
                foreach (var r in root.GetComponentsInChildren<Renderer>()) r.sharedMaterial = material;
    }

    // ---------------------------------------------------------------- Düşük poligonlu örgüler

    static Transform Mesh(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Quaternion rotation)
    {
        var o = new GameObject(name);
        o.transform.SetParent(parent, false);
        o.transform.SetPositionAndRotation(position, rotation);
        mesh.name = name;
        if (!meshes.Contains(mesh)) meshes.Add(mesh);
        o.AddComponent<MeshFilter>().sharedMesh = mesh;
        o.AddComponent<MeshRenderer>().sharedMaterial = material;
        return o.transform;
    }

    static Transform Local(Transform parent, string name, Mesh mesh, Material material, Vector3 local)
    {
        var o = Mesh(parent, name, mesh, material, Vector3.zero, Quaternion.identity);
        o.localPosition = local;
        o.localRotation = Quaternion.identity;
        return o;
    }

    static void SaveMeshes()
    {
        const string path = Folder + "/RegionMeshes.asset";
        AssetDatabase.DeleteAsset(path);
        for (int i = 0; i < meshes.Count; i++)
        {
            meshes[i].name = $"{i:000} {meshes[i].name}";
            if (i == 0) AssetDatabase.CreateAsset(meshes[i], path);
            else AssetDatabase.AddObjectToAsset(meshes[i], path);
        }
    }

    static Mesh Faceted(List<Vector3> corners)
    {
        // Her üçgen kendi köşelerini kullanır: paketle aynı düz gölgeli görünüm.
        var mesh = new Mesh();
        mesh.SetVertices(corners);
        mesh.SetTriangles(Enumerable.Range(0, corners.Count).ToArray(), 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void Quad(List<Vector3> v, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        if ((b - a).sqrMagnitude > 1e-8f && (c - b).sqrMagnitude > 1e-8f) { v.Add(a); v.Add(b); v.Add(c); }
        if ((c - d).sqrMagnitude > 1e-8f && (d - a).sqrMagnitude > 1e-8f) { v.Add(a); v.Add(c); v.Add(d); }
    }

    static Mesh Lathe(int sides, params (float r, float y)[] profile)
    {
        var v = new List<Vector3>();
        Vector3 P(int i, int k)
        {
            float a = Mathf.PI * 2 * k / sides;
            return new Vector3(Mathf.Cos(a) * profile[i].r, profile[i].y, Mathf.Sin(a) * profile[i].r);
        }
        for (int i = 0; i < profile.Length - 1; i++)
        for (int k = 0; k < sides; k++)
            Quad(v, P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1));
        return Faceted(v);
    }

    static Mesh Bud(float s) => Lathe(6, (0, -s), (s * .62f, -s * .25f), (s * .5f, s * .35f), (0, s * 1.15f));

    static Mesh Tube(List<Vector3> path, float start, float end, int sides)
    {
        var v = new List<Vector3>();
        var rings = new Vector3[path.Count][];
        var normal = Vector3.zero;
        for (int i = 0; i < path.Count; i++)
        {
            var tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            normal = i == 0 ? Vector3.Cross(tangent, Mathf.Abs(tangent.y) > .9f ? Vector3.right : Vector3.up)
                : Vector3.ProjectOnPlane(normal, tangent);
            normal.Normalize();
            var binormal = Vector3.Cross(tangent, normal);
            float radius = Mathf.Lerp(start, end, i / (path.Count - 1f));
            rings[i] = new Vector3[sides];
            for (int k = 0; k < sides; k++)
            {
                float a = Mathf.PI * 2 * k / sides;
                rings[i][k] = path[i] + (normal * Mathf.Cos(a) + binormal * Mathf.Sin(a)) * radius;
            }
        }
        for (int i = 0; i < path.Count - 1; i++)
        for (int k = 0; k < sides; k++)
        {
            int n = (k + 1) % sides;
            Quad(v, rings[i][k], rings[i][n], rings[i + 1][n], rings[i + 1][k]);
        }
        return Faceted(v);
    }

    static List<Vector3> Curl()
    {
        var points = new List<Vector3>();
        for (int k = 0; k <= 10; k++)
        {
            float t = k / 10f;
            points.Add(new Vector3(t * .62f, Mathf.Sin(t * Mathf.PI * .5f) * .3f, 0));
        }
        for (int k = 1; k <= 14; k++)
        {
            float a = Mathf.PI / 2 - k * .42f, r = .15f * (1 - k / 18f);
            points.Add(new Vector3(.62f + Mathf.Cos(a) * r, .15f + Mathf.Sin(a) * r, 0));
        }
        return points;
    }

    static Mesh Leaf(float s)
    {
        var v = new List<Vector3>();
        Vector3 root = Vector3.zero, mid = new Vector3(0, .35f, .45f) * s, tip = new Vector3(0, .55f, 1f) * s;
        for (int side = -1; side <= 1; side += 2)
        {
            var edge = new Vector3(side * .26f, .42f, .4f) * s;
            v.AddRange(new[] { root, edge, mid, mid, edge, tip, root, mid, edge, mid, tip, edge });
        }
        return Faceted(v);
    }

    static Mesh Box(float x, float y, float z) => Board(x, y, z, false);

    // İki ön/arka yüz ve kenar bandı; pointed ise +X ucu ok biçimindedir.
    static Mesh Board(float x, float y, float z, bool pointed)
    {
        x /= 2; y /= 2; z /= 2;
        var o = pointed
            ? new[] { new Vector2(-x, -y), new Vector2(-x, y), new Vector2(x - y, y), new Vector2(x + y * .5f, 0), new Vector2(x - y, -y) }
            : new[] { new Vector2(-x, -y), new Vector2(-x, y), new Vector2(x, y), new Vector2(x, -y) };
        var v = new List<Vector3>();
        for (int i = 1; i < o.Length - 1; i++)
        {
            v.Add(new Vector3(o[0].x, o[0].y, -z)); v.Add(new Vector3(o[i].x, o[i].y, -z)); v.Add(new Vector3(o[i + 1].x, o[i + 1].y, -z));
            v.Add(new Vector3(o[0].x, o[0].y, z)); v.Add(new Vector3(o[i + 1].x, o[i + 1].y, z)); v.Add(new Vector3(o[i].x, o[i].y, z));
        }
        for (int i = 0; i < o.Length; i++)
        {
            var a = o[i];
            var b = o[(i + 1) % o.Length];
            Quad(v, new Vector3(a.x, a.y, -z), new Vector3(a.x, a.y, z), new Vector3(b.x, b.y, z), new Vector3(b.x, b.y, -z));
        }
        return Faceted(v);
    }

    static Mesh Draped(Vector3 center, float radius)
    {
        const int n = 24;
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var t = new List<int>();
        for (int z = 0; z <= n; z++)
        for (int x = 0; x <= n; x++)
        {
            var c = new Vector2(x, z) / n * 2 - Vector2.one;
            var p = Ground(center + new Vector3(c.x, 0, c.y) * radius) + Vector3.up * .05f;
            v.Add(p - center);
            uv.Add(c);
            if (x == n || z == n) continue;
            int i = z * (n + 1) + x;
            t.AddRange(new[] { i, i + n + 1, i + 1, i + 1, i + n + 1, i + n + 2 });
        }
        var mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
