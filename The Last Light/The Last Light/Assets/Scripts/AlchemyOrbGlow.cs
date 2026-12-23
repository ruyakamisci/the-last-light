using UnityEngine;
using UnityEngine.Rendering;

// Attached only to ForestGame's alchemy orb. The trigger and shared orb material stay unchanged.
[DisallowMultipleComponent]
[RequireComponent(typeof(LightOrb), typeof(MeshRenderer))]
public sealed class AlchemyOrbGlow : MonoBehaviour
{
    [SerializeField] Shader glowShader;
    [SerializeField] Shader coreShader;
    public bool HasShader => glowShader && coreShader;

    const int Motes = 12;
    static readonly int Pulse = Shader.PropertyToID("_Pulse");
    readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[Motes + 1];
    Material core, glow;
    ParticleSystem motes;
    Light halo;

    void Awake()
    {
        if (!HasShader)
        {
            Debug.LogError("Simya özü shader bağlantısı eksik.", this);
            enabled = false;
            return;
        }
        core = new Material(coreShader);
        GetComponent<MeshRenderer>().sharedMaterial = core;

        var fx = new GameObject("Alchemy • halo and sparks");
        fx.transform.SetParent(transform, false);
        halo = fx.AddComponent<Light>();
        halo.type = LightType.Point;
        halo.color = new Color(.56f, .18f, 1f);
        halo.range = 2.8f;
        halo.shadows = LightShadows.None;

        glow = new Material(glowShader);
        motes = fx.AddComponent<ParticleSystem>();
        motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = motes.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = particles.Length;
        var emission = motes.emission;
        emission.enabled = false;
        var renderer = fx.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = glow;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    void OnEnable()
    {
        // Local particles follow the orb when the wolf returns it at a different point.
        if (motes) motes.Play(false);
        Draw();
    }

    void Update()
    {
        if (Time.deltaTime > 0f) Draw();
    }

    void Draw()
    {
        float t = Time.time;
        float pulse = .5f + .5f * Mathf.Sin(t * (2f * Mathf.PI / 3.6f));
        core.SetFloat(Pulse, pulse);
        halo.intensity = 1.2f + pulse * .9f;
        if (!motes) return;

        // One soft violet billboard and a fixed number of rising embers share a single draw.
        SetParticle(0, Vector3.zero, 1.45f + .24f * pulse, new Color(.46f, .08f, 1f, .58f));
        for (int i = 1; i <= Motes; ++i)
        {
            float age = Mathf.Repeat(t * (.26f + .035f * (i % 4)) + i * .618f, 1f);
            float angle = i * 2.4f + age * 2.7f;
            float radius = .27f + .15f * Mathf.Sin(i + age * 3f);
            var offset = new Vector3(Mathf.Cos(angle) * radius, age * 1.15f - .38f,
                Mathf.Sin(angle) * radius);
            var color = i % 3 == 0 ? new Color(.76f, .42f, 1f) : new Color(1f, .8f, .4f);
            color.a = Mathf.Sin(age * Mathf.PI);
            SetParticle(i, offset, .055f + .04f * color.a, color);
        }
        motes.SetParticles(particles, particles.Length);
    }

    void SetParticle(int index, Vector3 offset, float size, Color color)
    {
        particles[index].position = offset;
        particles[index].startColor = color;
        particles[index].startSize = size;
        particles[index].startLifetime = particles[index].remainingLifetime = 2f;
    }

    void OnDestroy()
    {
        if (core) Destroy(core);
        if (glow) Destroy(glow);
    }
}
