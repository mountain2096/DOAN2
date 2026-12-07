using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(PlayerMovement))]
public sealed class GrappleSystem : MonoBehaviour
{
    public enum GrappleState { Ready, Flying, Attached, Retracting, Cooldown }
    [System.Serializable] private sealed class SwingSettings
    {
        [Header("Hook")][Min(.5f)] public float maxRange=40f; [Min(0f)] public float hookSpeed=110f; [Min(0f)] public float minFlightTime=.06f; [Min(0f)] public float retractSpeed=160f;
        [Header("Swing Tuning")]
        [Tooltip("Gravity multiplier while attached.")][Min(0f)] public float swingGravityMultiplier=1f;
        [Tooltip("Minimum rope length in meters.")][Min(.5f)] public float minRopeLength=3f;
        [Tooltip("Lateral acceleration from A/D in m/s².")][Min(0f)] public float swingLateralAccel=30f;
        [Tooltip("Forward acceleration from W/S in m/s².")][Min(0f)] public float swingForwardAccel=15f;
        [Tooltip("Rope shortening speed while Space is held, in m/s.")][Min(0f)] public float reelSpeed=20f;
        [Tooltip("Additional acceleration toward each hook while reeling.")][Min(0f)] public float reelPullAccel=25f;
        [Tooltip("Linear air drag per second while swinging.")][Min(0f)] public float swingAirDrag=.05f;
        [Tooltip("Hard maximum swing speed in m/s.")][Min(0f)] public float maxSwingSpeed=45f;
        [Tooltip("Release speed multiplier when above the minimum speed.")][Min(0f)] public float releaseBoost=1.08f;
        [Tooltip("Minimum speed for release boost in m/s.")][Min(0f)] public float releaseBoostMinSpeed=5f;
        [Tooltip("Air control multiplier immediately after release.")][Min(0f)] public float releaseAirControlMultiplier=.1f;
        [Tooltip("Duration of reduced air control after release.")][Min(0f)] public float releaseAirControlDuration=.4f;
        [Tooltip("Maximum time one rope may stay attached.")][Min(0f)] public float maxAttachSeconds=20f;
        [Tooltip("Cooldown per hook, in seconds.")][Min(0f)] public float grappleCooldown=.25f;
        [Tooltip("Seconds without an attached hook before chain reset.")][Min(0f)] public float chainResetSeconds=2f;
        [Header("Camera")][Min(0f)] public float maxFovBoost=8f; [Min(0f)] public float fovSpeedStart=0f; [Min(.1f)] public float fovSpeedFull=30f; [Min(0f)] public float cameraEffectSmooth=5f; [Range(0f,15f)] public float maxCameraRoll=6f;
        [Header("Rope and feedback")][Min(.01f)] public float ropeWidth=.05f; [Min(0f)] public float ropeShootSeconds=.1f; [Min(0f)] public float missFlickSeconds=.16f; [Min(0f)] public float missFlickDegrees=12f; [Min(0f)] public float handAimSmooth=14f; [Min(0f)] public float releaseWhooshSpeed=1f;
    }
    private sealed class Hook
    {
        public GrappleState state; public Vector3 point, normal=Vector3.up, position, origin; public Collider collider;
        public float ropeLength,cooldown,attachedTime,flightElapsed,flightDuration,missElapsed;
        public bool targetHit,missConsumed,wasMiss,storedTarget;
        public Transform muzzle;
    }
    [SerializeField] private SwingSettings swing=new SwingSettings();
    [Header("Hook Anchors")]
    [SerializeField] private Transform muzzle; [SerializeField] private Transform rightMuzzle;
    [SerializeField] private Vector3 leftHookAnchorOffset = new Vector3(0f, 0.035f, 0.045f);
    [SerializeField] private Vector3 leftHookAnchorRotation = Vector3.zero;
    [SerializeField] private Vector3 rightHookAnchorOffset = new Vector3(0f, 0.035f, 0.045f);
    [SerializeField] private Vector3 rightHookAnchorRotation = Vector3.zero;
    [SerializeField, Min(0.1f)] private float launcherScale = 1f;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioSource audioSource; [SerializeField] private AudioClip attachClip,releaseClip,swingWhooshClip;
    private readonly Hook left=new Hook(), right=new Hook(); private IInputProvider input; private PlayerMovement movement; private bool debugOverlay;
    private float jumpBlockUntil, releaseAirControlRemaining, baseFov,cameraRoll, chainIdle; private int chainCount; private float peakSpeed,speedAtAttach,speedAtRelease;
    private string lastAttachFailureReason="None"; private bool validAimTarget;
    public Camera PlayerCamera {get=>playerCamera;set=>playerCamera=value;} public Transform Muzzle {get=>muzzle;set{muzzle=value;left.muzzle=value;}}
    public event System.Action OnGrappleFired,OnGrappleEnded,OnGrappleMissed;
    public GrappleState State=>left.state; public float CooldownRemaining=>Mathf.Max(left.cooldown,right.cooldown); public float CooldownDuration=>swing.grappleCooldown;
    public bool IsPulling=>IsAttached&&input!=null&&input.PullHeld; public Vector3 AnchorPoint=>left.point; public Collider AnchorCollider=>left.collider; public Vector3 AnchorNormal=>left.normal;
    public bool HasStoredTarget=>left.storedTarget; public bool HasValidAimTarget=>validAimTarget; public float RopeLength=>left.ropeLength; public float CurrentDistance=>Distance(left); public float TangentialSpeed=>Tangential(left); public float RadialSpeed=>Radial(left);
    public float PlayerSpeed=>movement!=null?movement.Velocity.magnitude:0f; public float AnchorHeight=>left.point.y-transform.position.y; public bool IsAttached=>left.state==GrappleState.Attached||right.state==GrappleState.Attached;
    public bool LeftAttached=>left.state==GrappleState.Attached; public bool RightAttached=>right.state==GrappleState.Attached; public GrappleState LeftState=>left.state; public GrappleState RightState=>right.state;
    public float LeftRopeLength=>left.ropeLength; public float RightRopeLength=>right.ropeLength; public float LeftDistance=>Distance(left); public float RightDistance=>Distance(right);
    public float LeftCooldown=>left.cooldown; public float RightCooldown=>right.cooldown; public bool DebugOverlay {get=>debugOverlay;set=>debugOverlay=value;}
    public Vector3 HookPosition=>left.position; public Vector3 HookDirection=>left.state==GrappleState.Attached?left.normal:(left.position-left.origin).normalized; public float HookDistance=>Vector3.Distance(GetHookStart(left),left.position); public float FlightEtaMs=>left.state==GrappleState.Flying?Mathf.Max(0,left.flightDuration-left.flightElapsed)*1000f:0f;
    public string FailureStatus=>left.wasMiss?"Miss":lastAttachFailureReason; public float InwardSpeed=>LeftAttached?Mathf.Max(0,Vector3.Dot(movement.Velocity,(left.point-Pivot()).normalized)):0f;
    public float PullInput=>input!=null?Mathf.Clamp(input.Move.x,-1,1):0f; public float PullDirectionAngle{get;private set;} public Vector3 PullDirection{get;private set;}
    public float RopeDrawProgress=>1f; public float MissFlick=>Flick(left); public float LeftMissFlick=>Flick(left); public float RightMissFlick=>Flick(right); public float RopeWidth=>swing.ropeWidth; public float MissFlickDegrees=>swing.missFlickDegrees;
    public float MaxSpeed=>swing.maxSwingSpeed; public float LauncherScale=>launcherScale; public float PeakSpeed=>peakSpeed; public float SpeedAtAttach=>speedAtAttach; public float SpeedAtRelease=>speedAtRelease; public int ChainCount=>chainCount;
    public string LastAttachFailureReason=>lastAttachFailureReason; public Transform LeftMuzzle=>muzzle; public Transform RightMuzzle=>rightMuzzle;
    private void Awake(){ movement=GetComponent<PlayerMovement>(); input=GetComponent<IInputProvider>(); if(playerCamera==null)playerCamera=GetComponentInChildren<Camera>(); if(muzzle==null)muzzle=FindChildTransform("LeftWristHookAnchor"); if(muzzle==null)muzzle=FindChildTransform("LeftMuzzle"); if(rightMuzzle==null)rightMuzzle=FindChildTransform("RightWristHookAnchor"); if(rightMuzzle==null)rightMuzzle=CreateRuntimeAnchor("RightHandSlot","RightHand","RightWristHookAnchor"); if(muzzle!=null){muzzle.name="LeftWristHookAnchor";Transform leftHand=FindChildTransform("LeftHand");if(leftHand!=null&&muzzle.parent!=leftHand)muzzle.SetParent(leftHand,false);muzzle.localPosition=leftHookAnchorOffset;muzzle.localRotation=Quaternion.Euler(leftHookAnchorRotation);} if(rightMuzzle!=null){rightMuzzle.localPosition=rightHookAnchorOffset;rightMuzzle.localRotation=Quaternion.Euler(rightHookAnchorRotation);} left.muzzle=muzzle;right.muzzle=rightMuzzle;if(playerCamera!=null)baseFov=playerCamera.fieldOfView;if(audioSource==null)audioSource=GetComponent<AudioSource>();if(input==null||movement==null||playerCamera==null)enabled=false; }
    private void Update(){float udt=Time.unscaledDeltaTime,dt=Time.deltaTime; TickHook(left,input.LeftGrappleHeld,GetHookStart(left),dt,udt);TickHook(right,input.RightGrappleHeld,GetHookStart(right),dt,udt);
      if(releaseAirControlRemaining>0f){releaseAirControlRemaining=Mathf.Max(0,releaseAirControlRemaining-dt);if(releaseAirControlRemaining<=0)movement.SetAirControlMultiplier(1f);}
      if(!IsAttached){chainIdle+=udt;if(chainCount>0)peakSpeed=Mathf.Max(peakSpeed,PlayerSpeed);if(chainIdle>=swing.chainResetSeconds){chainCount=0;peakSpeed=0;} } else {chainIdle=0;peakSpeed=Mathf.Max(peakSpeed,PlayerSpeed);}
      validAimTarget=FindHookTarget(out _);UpdateCameraEffects(dt);}
    private void TickHook(Hook h,bool held,Vector3 hand,float dt,float udt){h.cooldown=Mathf.Max(0,h.cooldown-udt);h.missElapsed=Mathf.Max(0,h.missElapsed-dt);if(!held)h.missConsumed=false;
      if(held&&!h.missConsumed&&(h.state==GrappleState.Ready||h.state==GrappleState.Cooldown&&h.cooldown<=0)){if(FindHookTarget(out RaycastHit hit))Fire(h,hit,true);else Fire(h,default,false);}
      if(!held&&(h.state==GrappleState.Flying||h.state==GrappleState.Attached))Detach(h);
      if(h.state==GrappleState.Flying){h.flightElapsed+=dt;float t=Mathf.Clamp01(h.flightElapsed/h.flightDuration);h.position=Vector3.Lerp(h.origin,h.point,t);if(t>=1){if(h.targetHit&&held)Attach(h);else BeginRetract(h);}}
      else if(h.state==GrappleState.Retracting){h.position=Vector3.MoveTowards(h.position,hand,swing.retractSpeed*dt);if((h.position-hand).sqrMagnitude<.0025f)h.state=h.cooldown>0?GrappleState.Cooldown:GrappleState.Ready;}
      if(h.state==GrappleState.Attached){h.attachedTime+=dt;if(h.attachedTime>=swing.maxAttachSeconds)Detach(h);}}
    private bool FindHookTarget(out RaycastHit chosen){Ray ray=new Ray(playerCamera.transform.position,playerCamera.transform.forward);if(Physics.Raycast(ray,out chosen,swing.maxRange,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&Valid(chosen.collider))return true;if(Physics.SphereCast(ray,.3f,out chosen,swing.maxRange,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&Valid(chosen.collider)&&Vector3.Distance(chosen.point,ray.GetPoint(chosen.distance))<=.5f)return true;chosen=default;return false;}
    private bool Valid(Collider c)=>c!=null&&!c.isTrigger&&c.transform!=transform&&!c.transform.IsChildOf(transform)&&c.attachedRigidbody==null&&c.GetComponentInParent<Health>()==null&&c.GetComponentInParent<EnemyController>()==null&&c.GetComponentInParent<ExpOrb>()==null&&c.GetComponentInParent<TargetDummy>()==null&&c.gameObject.isStatic;
    private void Fire(Hook h,RaycastHit hit,bool valid){h.wasMiss=!valid;h.targetHit=valid;h.missConsumed=!valid;h.storedTarget=true;if(!valid)h.missElapsed=swing.missFlickSeconds;h.origin=GetHookStart(h);h.position=h.origin;if(valid){h.point=hit.point;h.normal=hit.normal;h.collider=hit.collider;}else{h.point=playerCamera.transform.position+playerCamera.transform.forward*swing.maxRange;h.normal=-playerCamera.transform.forward;h.collider=null;lastAttachFailureReason="Miss";}float d=Vector3.Distance(h.origin,h.point);h.flightDuration=Mathf.Max(swing.minFlightTime,d/Mathf.Max(.01f,swing.hookSpeed));h.flightElapsed=0;h.state=GrappleState.Flying;OnGrappleFired?.Invoke();if(!valid)OnGrappleMissed?.Invoke();}
    private void Attach(Hook h){h.ropeLength=Mathf.Max(swing.minRopeLength,Vector3.Distance(Pivot(),h.point));h.state=GrappleState.Attached;h.attachedTime=0;h.position=h.point;movement.SetExternalControl(true);movement.SuppressGroundResponse(.25f);jumpBlockUntil=Time.unscaledTime+.25f;lastAttachFailureReason="None";speedAtAttach=PlayerSpeed;chainCount++;peakSpeed=Mathf.Max(peakSpeed,speedAtAttach);if(attachClip!=null&&audioSource!=null)audioSource.PlayOneShot(attachClip);}
    private void Detach(Hook h){bool attached=h.state==GrappleState.Attached;h.cooldown=swing.grappleCooldown;h.state=GrappleState.Retracting;if(attached){speedAtRelease=PlayerSpeed;if(!AnyAttached()&&speedAtRelease>swing.releaseBoostMinSpeed)movement.Velocity*=swing.releaseBoost;movement.SetExternalControl(AnyAttached());releaseAirControlRemaining=swing.releaseAirControlDuration;movement.SetAirControlMultiplier(swing.releaseAirControlMultiplier);movement.SuppressGroundResponse(swing.releaseAirControlDuration);jumpBlockUntil=Time.unscaledTime+.25f;if(releaseClip!=null&&audioSource!=null)audioSource.PlayOneShot(releaseClip,swing.releaseWhooshSpeed);OnGrappleEnded?.Invoke();}}
    private void BeginRetract(Hook h){h.cooldown=swing.grappleCooldown;h.state=GrappleState.Retracting;}
    private void StepSwing(float dt){Vector3 velocity=movement.Velocity;Vector2 axis=input.Move;Transform cam=playerCamera.transform;int nsteps=Mathf.Clamp(Mathf.CeilToInt(dt*120),1,8);float step=dt/nsteps;PullDirection=Vector3.zero;PullDirectionAngle=0;
      for(int s=0;s<nsteps;s++){velocity+=Physics.gravity*swing.swingGravityMultiplier*step;Vector3 avg=AverageDirection();Vector3 lateral=Vector3.ProjectOnPlane(cam.right*axis.x,avg);if(lateral.sqrMagnitude>.0001f)velocity+=lateral.normalized*swing.swingLateralAccel*step;Vector3 forward=Vector3.ProjectOnPlane(cam.forward*axis.y,avg);if(forward.sqrMagnitude>.0001f)velocity+=forward.normalized*swing.swingForwardAccel*step;
        if(input.PullHeld){foreach(Hook h in AttachedHooks()){h.ropeLength=Mathf.Max(swing.minRopeLength,h.ropeLength-swing.reelSpeed*step);}Vector3 toward=-avg;velocity+=toward*swing.reelPullAccel*step;PullDirection=toward;}
        velocity=ApplyLinearDrag(velocity,step,1f);Vector3 pivot=Pivot()+velocity*step;
        foreach(Hook h in AttachedHooks()){Vector3 radial=pivot-h.point;float dist=radial.magnitude;if(dist>h.ropeLength&&dist>.0001f){Vector3 normal=radial/dist;float outward=Vector3.Dot(velocity,normal);if(outward>0)velocity-=normal*outward;pivot=h.point+normal*h.ropeLength;}}
        movement.Velocity=velocity;movement.MoveSwing(pivot-Pivot());velocity=movement.Velocity;
        for(int pass=0;pass<4;pass++){bool corrected=false;foreach(Hook h in AttachedHooks()){Vector3 radial=Pivot()-h.point;float dist=radial.magnitude;if(dist>h.ropeLength&&dist>.0001f){Vector3 normal=radial/dist;float outward=Vector3.Dot(velocity,normal);if(outward>0)velocity-=normal*outward;movement.Velocity=velocity;movement.MoveSwing(h.point+normal*h.ropeLength-Pivot());velocity=movement.Velocity;corrected=true;}}if(!corrected)break;}}
      movement.Velocity=Vector3.ClampMagnitude(velocity,swing.maxSwingSpeed);peakSpeed=Mathf.Max(peakSpeed,PlayerSpeed);if(swingWhooshClip!=null&&audioSource!=null&&PlayerSpeed>12&&!audioSource.isPlaying)audioSource.PlayOneShot(swingWhooshClip,Mathf.Clamp01(PlayerSpeed/30f));}
    private void FixedUpdate(){if(IsAttached)StepSwing(Time.fixedDeltaTime);}
    private Vector3 ApplyLinearDrag(Vector3 v,float dt,float strength){return v*Mathf.Max(0f,1f-swing.swingAirDrag*strength*dt);}
    private Vector3 AverageDirection(){Vector3 sum=Vector3.zero;int count=0;foreach(Hook h in AttachedHooks()){Vector3 d=(Pivot()-h.point).normalized;sum+=d;count++;}return count>0&&sum.sqrMagnitude>.001f?sum.normalized:Vector3.up;}
    private System.Collections.Generic.IEnumerable<Hook> AttachedHooks(){if(LeftAttached)yield return left;if(RightAttached)yield return right;} private bool AnyAttached()=>LeftAttached||RightAttached;
    private float Distance(Hook h)=>h.state==GrappleState.Attached?Vector3.Distance(Pivot(),h.point):Vector3.Distance(GetHookStart(h),h.position); private float Tangential(Hook h)=>h.state==GrappleState.Attached?Vector3.ProjectOnPlane(movement.Velocity,(Pivot()-h.point).normalized).magnitude:0; private float Radial(Hook h)=>h.state==GrappleState.Attached?Vector3.Dot(movement.Velocity,(Pivot()-h.point).normalized):0;
    private float Flick(Hook h)=>swing.missFlickSeconds<=0?0:Mathf.Clamp01(h.missElapsed/swing.missFlickSeconds); private Vector3 Pivot()=>transform.position+GetPivotOffset(); private Vector3 GetHookStart(Hook h)=>h.muzzle!=null?h.muzzle.position:transform.position;
    private Transform CreateRuntimeAnchor(string slotName,string handName,string anchorName){Transform slot=FindChildTransform(slotName);Transform hand=slot!=null?slot.Find(handName):null;if(hand==null)return null;Transform anchor=new GameObject(anchorName).transform;anchor.SetParent(hand,false);return anchor;}
    private Vector3 GetPivotOffset()=>Vector3.up*(movement!=null&&movement.Controller!=null?movement.Controller.height*.5f:1f); private Transform FindChildTransform(string n){foreach(Transform t in GetComponentsInChildren<Transform>(true))if(t.name==n)return t;return null;}
    private void UpdateCameraEffects(float dt){float sp=PlayerSpeed;float fov=baseFov+(IsAttached?swing.maxFovBoost*Mathf.InverseLerp(swing.fovSpeedStart,swing.fovSpeedFull,sp):0);playerCamera.fieldOfView=Mathf.Lerp(playerCamera.fieldOfView,fov,1-Mathf.Exp(-swing.cameraEffectSmooth*dt));Vector3 r=Vector3.ProjectOnPlane(playerCamera.transform.right,Vector3.up).normalized;float roll=IsAttached?Mathf.Clamp(Vector3.Dot(movement.Velocity.normalized,r)*swing.maxCameraRoll,-swing.maxCameraRoll,swing.maxCameraRoll):0;cameraRoll=Mathf.Lerp(cameraRoll,roll,1-Mathf.Exp(-swing.cameraEffectSmooth*dt));Vector3 e=playerCamera.transform.localEulerAngles;playerCamera.transform.localRotation=Quaternion.Euler(e.x,e.y,-cameraRoll);}
    public bool ShouldSuppressJump=>IsAttached||Time.unscaledTime<jumpBlockUntil;
    public void ResetForRespawn(){movement?.SetExternalControl(false);movement?.SetAirControlMultiplier(1);ResetHook(left);ResetHook(right);releaseAirControlRemaining=0;lastAttachFailureReason="Respawn reset";}
    private void ResetHook(Hook h){h.state=GrappleState.Ready;h.cooldown=0;h.attachedTime=0;h.missElapsed=0;h.storedTarget=false;}
    private void OnDisable(){ResetForRespawn();}
    private void OnDrawGizmosSelected(){if(muzzle!=null){Gizmos.color=Color.cyan;Gizmos.DrawWireSphere(muzzle.position,.035f);}if(rightMuzzle!=null){Gizmos.color=Color.magenta;Gizmos.DrawWireSphere(rightMuzzle.position,.035f);}if(left.state==GrappleState.Attached){Gizmos.color=Color.cyan;Gizmos.DrawWireSphere(left.point,left.ropeLength);}if(right.state==GrappleState.Attached){Gizmos.color=Color.magenta;Gizmos.DrawWireSphere(right.point,right.ropeLength);}}
    public GrappleState GetState(bool isLeft)=>isLeft?left.state:right.state; public bool IsHookAttached(bool isLeft)=> (isLeft?left:right).state==GrappleState.Attached; public Vector3 GetHookPoint(bool isLeft)=>(isLeft?left:right).point; public Vector3 GetHookPosition(bool isLeft)=>(isLeft?left:right).position; public Vector3 GetHookDirection(bool isLeft){Hook h=isLeft?left:right;return h.state==GrappleState.Attached?h.normal:(h.position-h.origin).normalized;} public float GetHookRopeLength(bool isLeft)=>(isLeft?left:right).ropeLength; public float GetHookDistance(bool isLeft)=>Distance(isLeft?left:right); public Transform GetHookMuzzle(bool isLeft)=>isLeft?muzzle:rightMuzzle; public bool HasHookTarget(bool isLeft)=>(isLeft?left:right).storedTarget; public float GetHookMissFlick(bool isLeft)=>Flick(isLeft?left:right);
    private void LateUpdate(){}
}
