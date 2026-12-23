using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Ormanın Ruhu'nun tül bedeni. Yalnızca görsel: ForestSpirit, diyalog ve ses aynen çalışır.
// Küre göğüste küçük çekirdek olur, duygu rengi doğrudan kürenin malzemesinden okunur.
[DisallowMultipleComponent]
[RequireComponent(typeof(ForestSpirit), typeof(MeshRenderer))]
public sealed class SpiritVeil : MonoBehaviour
{
    [SerializeField] Shader veilShader;
    [SerializeField] float coreDiameter = .085f;
    [Range(0, 1)] [SerializeField] float opacity = .62f;
    [Range(0, 3)] [SerializeField] float glow = 1f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Tint = Shader.PropertyToID("_Tint"),
        Drag = Shader.PropertyToID("_Drag"), Opacity = Shader.PropertyToID("_Opacity"), Glow = Shader.PropertyToID("_Glow");

    const int Sides = 20;
    Transform body, viewer;
    Material core, veil;
    Mesh mesh;
    Vector3 lastPosition, drag;
    Color color;

    void Start()
    {
        var player = GetComponent<ForestSpirit>().player;
        if (!veilShader || !player)
        {
            Debug.LogWarning("Ruh tülü bağlantıları eksik, küre görünümü korunuyor.", this);
            enabled = false;
            return;
        }
        viewer = player;
        core = GetComponent<MeshRenderer>().material;
        color = core.GetColor(BaseColor);
        transform.localScale = Vector3.one * coreDiameter;

        body = new GameObject("Tül beden").transform;
        body.SetParent(transform, false);
        body.localScale = Vector3.one / coreDiameter; // Örgü ölçüleri metre cinsindendir.
        mesh = BuildMesh();
        body.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        veil = new Material(veilShader);
        veil.SetFloat(Opacity, opacity);
        veil.SetFloat(Glow, glow);
        veil.SetColor(Tint, color);
        var renderer = body.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = veil;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        lastPosition = transform.position;
        body.rotation = Facing();
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        color = Color.Lerp(color, core.GetColor(BaseColor), 1 - Mathf.Exp(-2.5f * dt));
        veil.SetColor(Tint, color);

        body.rotation = Quaternion.Slerp(body.rotation, Facing(), 1 - Mathf.Exp(-3f * dt));
        // Etek uçları hareketin gerisinde kalır.
        var velocity = (transform.position - lastPosition) / dt;
        lastPosition = transform.position;
        var target = Vector3.ClampMagnitude(body.InverseTransformDirection(-velocity) * .09f, .38f);
        target.y *= .3f;
        drag = Vector3.Lerp(drag, target, 1 - Mathf.Exp(-3.5f * dt));
        veil.SetVector(Drag, drag);
    }

    Quaternion Facing()
    {
        var to = viewer.position - transform.position;
        to.y = 0;
        return to.sqrMagnitude > .01f ? Quaternion.LookRotation(to) : body.rotation;
    }

    void OnDestroy()
    {
        if (veil) Destroy(veil);
        if (mesh) Destroy(mesh);
    }

    // ------------------------------------------------------------------ Örgü
    // Halka: yükseklik, yarı genişlik, yarı derinlik, ileri kayma. Orijin göğüsteki çekirdektir.

    static readonly Vector4[] Figure =
    {
        new Vector4(.440f, .004f, .004f, -.004f), new Vector4(.425f, .040f, .044f, -.004f),
        new Vector4(.385f, .066f, .076f, 0), new Vector4(.330f, .072f, .082f, .004f),
        new Vector4(.275f, .060f, .068f, .008f), new Vector4(.235f, .038f, .042f, .002f),
        new Vector4(.185f, .034f, .036f, -.006f), new Vector4(.150f, .072f, .046f, -.008f),
        new Vector4(.120f, .146f, .060f, -.008f), new Vector4(.075f, .162f, .074f, -.002f),
        new Vector4(.000f, .138f, .086f, .006f), new Vector4(-.090f, .112f, .074f, .002f),
        new Vector4(-.180f, .092f, .064f, 0), new Vector4(-.270f, .106f, .076f, -.002f),
        new Vector4(-.370f, .126f, .092f, -.006f), new Vector4(-.500f, .136f, .104f, -.012f),
        new Vector4(-.660f, .132f, .106f, -.026f), new Vector4(-.830f, .110f, .090f, -.050f),
        new Vector4(-1.000f, .072f, .060f, -.085f), new Vector4(-1.160f, .022f, .020f, -.130f)
    };

    // Belden başlayan geniş dış etek.
    static readonly Vector4[] Skirt =
    {
        new Vector4(-.170f, .096f, .068f, 0), new Vector4(-.260f, .118f, .086f, 0),
        new Vector4(-.370f, .146f, .110f, -.004f), new Vector4(-.500f, .172f, .136f, -.012f),
        new Vector4(-.640f, .190f, .154f, -.028f), new Vector4(-.780f, .194f, .160f, -.050f),
        new Vector4(-.930f, .178f, .150f, -.080f), new Vector4(-1.090f, .142f, .124f, -.120f),
        new Vector4(-1.260f, .090f, .084f, -.170f)
    };

    // Baştan omuzlara ve sırta dökülen açık önlü örtü: uzun saç izlenimi verir.
    static readonly Vector4[] Hood =
    {
        new Vector4(.462f, .010f, .012f, -.012f), new Vector4(.440f, .058f, .062f, -.014f),
        new Vector4(.385f, .088f, .096f, -.014f), new Vector4(.310f, .096f, .102f, -.016f),
        new Vector4(.220f, .098f, .092f, -.022f), new Vector4(.130f, .128f, .096f, -.030f),
        new Vector4(.020f, .150f, .108f, -.042f), new Vector4(-.120f, .142f, .112f, -.056f),
        new Vector4(-.280f, .118f, .104f, -.076f), new Vector4(-.440f, .076f, .076f, -.104f)
    };

    static Mesh BuildMesh()
    {
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var c = new List<Color>();
        var t = new List<int>();
        Loft(Figure, 0, 360, .92f, 0, v, uv, c, t);
        Loft(Skirt, 0, 360, .55f, .30f, v, uv, c, t);
        Loft(Hood, 48, 312, .70f, .06f, v, uv, c, t);
        // Omuzlardan ve belden süzülen tül şeritleri.
        for (int side = -1; side <= 1; side += 2)
        {
            Ribbon(new Vector3(side * .145f, .10f, -.02f), new Vector3(side * .30f, -.32f, -.10f),
                new Vector3(side * .24f, -.98f, -.30f), .06f, v, uv, c, t);
            Ribbon(new Vector3(side * .085f, -.20f, -.05f), new Vector3(side * .27f, -.62f, -.12f),
                new Vector3(side * .16f, -1.36f, -.36f), .055f, v, uv, c, t);
        }
        var mesh = new Mesh { name = "Ruh tülü" };
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        mesh.SetColors(c);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals();
        Weld(mesh);
        // Dalga ve sürüklenme payı.
        mesh.bounds = new Bounds(new Vector3(0, -.4f, 0), new Vector3(1.8f, 2.6f, 1.8f));
        return mesh;
    }

    static void Loft(Vector4[] rings, float from, float to, float alpha, float uvStart,
        List<Vector3> v, List<Vector2> uv, List<Color> c, List<int> t)
    {
        int first = v.Count;
        float top = rings[0].x, bottom = rings[rings.Length - 1].x;
        for (int r = 0; r < rings.Length; r++)
        for (int k = 0; k <= Sides; k++)
        {
            float u = k / (float)Sides, a = Mathf.Lerp(from, to, u) * Mathf.Deg2Rad;
            var ring = rings[r];
            v.Add(new Vector3(Mathf.Sin(a) * ring.y, ring.x, Mathf.Cos(a) * ring.z + ring.w));
            uv.Add(new Vector2(u, Mathf.Lerp(uvStart, 1, (top - ring.x) / (top - bottom))));
            c.Add(new Color(Loose(ring.x), alpha, 0));
            if (r == 0 || k == 0) continue;
            int i = first + r * (Sides + 1) + k, up = i - Sides - 1;
            t.AddRange(new[] { up - 1, up, i, up - 1, i, i - 1 });
        }
    }

    static void Ribbon(Vector3 a, Vector3 b, Vector3 d, float width,
        List<Vector3> v, List<Vector2> uv, List<Color> c, List<int> t)
    {
        const int steps = 12;
        int first = v.Count;
        for (int s = 0; s <= steps; s++)
        {
            float k = s / (float)steps;
            var p = Vector3.Lerp(Vector3.Lerp(a, b, k), Vector3.Lerp(b, d, k), k);
            var across = Quaternion.Euler(0, k * 70, 0) * new Vector3(.35f, 0, 1) * width * Mathf.Sin(Mathf.PI * (.18f + .82f * k) );
            for (int e = 0; e < 2; e++)
            {
                v.Add(p + across * (e - .5f));
                uv.Add(new Vector2(e * .16f, Mathf.Lerp(.25f, 1, k)));
                c.Add(new Color(Mathf.Max(Loose(p.y), k * .8f), .55f, 0));
            }
            if (s == 0) continue;
            int i = first + s * 2;
            t.AddRange(new[] { i - 2, i - 1, i + 1, i - 2, i + 1, i });
        }
    }

    // Baş ve gövde sabit kalır, belden aşağısı giderek serbestleşir.
    static float Loose(float y) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.05f, -1.1f, y));

    // Dikişteki çift köşelerin normallerini birleştirir.
    static void Weld(Mesh mesh)
    {
        var vertices = mesh.vertices;
        var normals = mesh.normals;
        var sums = new Dictionary<Vector3, Vector3>();
        for (int i = 0; i < vertices.Length; i++)
        {
            sums.TryGetValue(vertices[i], out var sum);
            sums[vertices[i]] = sum + normals[i];
        }
        for (int i = 0; i < vertices.Length; i++) normals[i] = sums[vertices[i]].normalized;
        mesh.normals = normals;
    }
}
