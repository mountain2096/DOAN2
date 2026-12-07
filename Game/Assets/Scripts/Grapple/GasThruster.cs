using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-40)]
[RequireComponent(typeof(PlayerMovement), typeof(GasTank))]
public sealed class GasThruster : MonoBehaviour
{
    [Header("Gas Thruster")]
    [SerializeField] private bool thrusterEnabled = true;
    [SerializeField] private Key thrustKey = Key.LeftShift;
    [Min(0f)][SerializeField] private float thrustAcceleration = 22f;
    [Min(0f)][SerializeField] private float maxThrustSpeed = 50f;
    [Min(0f)][SerializeField] private float rampUpTime = .15f;
    [Min(0f)][SerializeField] private float drainPerSecond = 30f;
    [SerializeField] private bool thrustRaisesCap = true;
    [Min(0f)][SerializeField] private float fovBoost = 3f;
    [SerializeField] private AudioClip thrustLoop;
    private PlayerMovement movement;
    private GasTank tank;
    private GrappleSystem grapple;
    private Camera cam;
    private ParticleSystem particles;
    private Material runtimeMaterial;
    private AudioSource source;
    private float thrustAmount, fov;
    public bool IsThrusting { get; private set; }
    public bool SuppressReel => IsThrusting;
    public float FovBoost => fov;
    public float Cap => thrustRaisesCap && IsThrusting ? maxThrustSpeed : 0f;
    public string DebugStatus => !thrusterEnabled ? "OFF" : IsThrusting ? $"THRUST {thrustAmount:P0}" : tank.LockedOut ? $"LOCKED {tank.LockoutRemaining:0.00}s" : "READY";
    private void Reset() => thrustKey = Key.LeftShift;
    private void OnValidate()
    {
        if (thrustKey == Key.None) thrustKey = Key.LeftShift;
    }
    private void Awake()
    {
        movement = GetComponent<PlayerMovement>(); tank = GetComponent<GasTank>(); grapple = GetComponent<GrappleSystem>();
        cam = grapple != null && grapple.PlayerCamera != null ? grapple.PlayerCamera : GetComponentInChildren<Camera>();
        GameObject audioObject = new GameObject("GasThrusterAudio"); audioObject.transform.SetParent(transform, false);
        source = audioObject.AddComponent<AudioSource>(); source.spatialBlend = 0f; source.playOnAwake = false;
        if (cam != null)
        {
            GameObject go = new GameObject("GasThrusterStream"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.back * .35f + Vector3.up * .8f;
            particles = go.AddComponent<ParticleSystem>(); var main = particles.main; main.loop = true; main.playOnAwake = false; main.maxParticles = 30; main.startLifetime = .22f; main.startSpeed = 2f; main.startSize = .08f; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission; emission.rateOverTime = 0; var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 12f; shape.radius = .12f;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit"); if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null) { runtimeMaterial = new Material(shader); runtimeMaterial.name = "Runtime Gas Thruster (URP Safe)"; runtimeMaterial.color = new Color(.2f,.85f,1f,.8f); particles.GetComponent<ParticleSystemRenderer>().material = runtimeMaterial; }
        }
    }
    private void Update()
    {
        float dt = Time.deltaTime;
        bool held = thrusterEnabled && InputKeys.IsPressed(thrustKey) && tank.CanSpend(0f);
        float target = held ? 1f : 0f;
        thrustAmount = rampUpTime > 0f ? Mathf.MoveTowards(thrustAmount, target, dt / rampUpTime) : target;
        IsThrusting = held && thrustAmount > 0f;
        fov = Mathf.MoveTowards(fov, IsThrusting ? fovBoost * thrustAmount : 0f, dt * 12f);
        if (IsThrusting && !tank.Drain(drainPerSecond * dt)) { IsThrusting = false; thrustAmount = 0f; }
        if (particles != null) { var e=particles.emission; e.rateOverTime=IsThrusting?45f*thrustAmount:0f; if(IsThrusting&&!particles.isPlaying)particles.Play(); else if(!IsThrusting&&particles.isPlaying)particles.Stop(false,ParticleSystemStopBehavior.StopEmitting); }
        if (source != null) { source.loop=true; source.clip=thrustLoop; source.volume=thrustAmount; source.pitch=Mathf.Lerp(.8f,1.25f,thrustAmount); if(IsThrusting&&thrustLoop!=null&&!source.isPlaying)source.Play(); else if((!IsThrusting||thrustLoop==null)&&source.isPlaying)source.Stop(); }
    }
    private void FixedUpdate()
    {
        if (!IsThrusting || cam == null) return;
        Vector3 direction = cam.transform.forward.normalized, velocity = movement.Velocity;
        float along = Vector3.Dot(velocity, direction);
        if (along >= maxThrustSpeed) return;
        float softScale = grapple != null ? grapple.ThrustSoftCapScale(velocity.magnitude) : 1f;
        float add = Mathf.Min(thrustAcceleration * thrustAmount * softScale * Time.fixedDeltaTime, maxThrustSpeed - along);
        movement.Velocity = velocity + direction * add;
    }
    private void OnDestroy() { if (runtimeMaterial != null) Destroy(runtimeMaterial); }
}
