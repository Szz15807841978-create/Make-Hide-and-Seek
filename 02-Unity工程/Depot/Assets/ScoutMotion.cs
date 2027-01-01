using UnityEngine;
using UnityEngine.Rendering;

public class ScoutMotion : MonoBehaviour {
    internal static readonly System.Collections.Generic.HashSet<ScoutMotion> Riders=new System.Collections.Generic.HashSet<ScoutMotion>();
    [Min(1)] public float playerMass=55;
    public readonly ScoutBackpack Pack=new ScoutBackpack();
    public float StandingMass=>playerMass+Pack.Mass+(action&&action.State==ScoutInteraction.Mode.Carry?action.TotalMass:0);
    readonly SupportedLoad balance=new SupportedLoad();
    int visibleSupports;
    void OnEnable(){
        Riders.Add(this);
        if(skin)ViewMesh();
    }
    public bool WeightOn(Rigidbody target,out Vector3 foot){
        foot=transform.position;
        return motor&&motor.enabled&&!climb.Active&&!pose.Active&&motor.isGrounded&&
            ScoutContact.Floor(transform,out foot)==target;
    }
    public void ApplyWeight(){
        visibleSupports=0;
        if(!motor||!motor.enabled||!motor.isGrounded||pose.Active||climb.Active)return;
        var floor=ScoutContact.Floor(transform,out var point,out bool rolling);
        if(!floor||floor.isKinematic)return;
        if(rolling){
            // A sphere transmits the normal reaction through its centre. A vertical
            // force on the skin would inject spin even as the foot slips off.
            var radial=(floor.worldCenterOfMass-point).normalized;
            if(radial.y<-.999f)radial=Vector3.down;
            var reaction=radial*(Physics.gravity.magnitude*StandingMass*Mathf.Clamp01(-radial.y));
            var lateral=Vector3.ProjectOnPlane(reaction,Vector3.up);
            // Prevent sustained controller weight from creating a new impact every tick.
            float restingLimit=floor.mass*Mathf.Max(0,Physics.bounceThreshold*.7f+Mathf.Min(0,floor.velocity.y))/Time.fixedDeltaTime;
            floor.AddForce(Vector3.up*Mathf.Max(reaction.y,-restingLimit)+Vector3.ClampMagnitude(lateral,floor.mass*6f));
        }else{
            float supported=hands&&hands.BarEquipped?hands.Bar.HandForce:0;
            floor.AddForceAtPosition(Physics.gravity*StandingMass+Vector3.up*supported,point);
        }
        balance.Measure(floor);
        visibleSupports=balance.Supports.Count;
    }
    void DrawBalance(){
        if(visibleSupports<2||!follow)return;
        foreach(var p in balance.Supports){
            var screen=follow.WorldToScreenPoint(p.point);
            if(screen.z<=0)continue;
            GUI.Box(new Rect(screen.x-52,Screen.height-screen.y-15,104,30),p.kg.ToString("0.0")+" kg");
        }
        GUI.Box(new Rect(Screen.width/2-155,20,310,30),"Support load    "+balance.Mass.ToString("0.0")+" kg total");
    }
    public Camera follow;
    public Mesh firstPersonMesh;
    public float sensitivity=2.4f;
    public bool FirstPerson {get;private set;}
    CharacterController motor;
    ScoutPose pose;
    ScoutInteraction action;
    ScoutClimb climb;
    ScoutLocomotion locomotion;
    SkinnedMeshRenderer skin,bodyShadow;
    ShadowCastingMode originalCasting;
    Mesh original;
    Vector3 spawn;
    float phase,speed,vy,yaw,pitch=14,camDistance=4.1f;
    bool unlocked,wasFirst;
    ScoutHands hands;
    readonly RaycastHit[] hits=new RaycastHit[48];
    void Start(){
        hands=GetComponent<ScoutHands>();
        locomotion=GetComponent<ScoutLocomotion>();spawn=transform.position;
        motor=GetComponent<CharacterController>();motor.minMoveDistance=0;
        pose=GetComponent<ScoutPose>();
        action=GetComponent<ScoutInteraction>();climb=GetComponent<ScoutClimb>();
        skin=GetComponentInChildren<SkinnedMeshRenderer>();
        original=skin.sharedMesh;
        originalCasting=skin.shadowCastingMode;
        Lock(true);
    }
    void Lock(bool on){
        Cursor.lockState=on?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!on;
    }
    void OnDisable(){
        Pack.Close();
        Riders.Remove(this);
        Lock(false);
        if(skin)SetFirstPersonBody(false);
        if(hands){hands.Exit();hands.EquipBar(false);}
        if(action)action.Release(true);
    }
    void OnDestroy(){
        if(bodyShadow)Destroy(bodyShadow.gameObject);
    }
    public void ToggleView(){
        FirstPerson=!FirstPerson;
        pitch=Mathf.Clamp(pitch,-60,70);
        ViewMesh();
    }
    void ViewMesh(){SetFirstPersonBody(FirstPerson&&!pose.Active&&firstPersonMesh);}
    void SetFirstPersonBody(bool first){
        // The camera mesh omits the head. Cast one complete silhouette from
        // the original mesh, driven by the same bones as the visible body.
        bool castFullBody=first&&originalCasting!=ShadowCastingMode.Off;
        if(castFullBody&&!bodyShadow){
            var shadow=new GameObject("Scout | full body shadow"){layer=skin.gameObject.layer};
            shadow.transform.SetParent(skin.transform,false);
            bodyShadow=shadow.AddComponent<SkinnedMeshRenderer>();
            bodyShadow.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
            bodyShadow.receiveShadows=false;
            bodyShadow.renderingLayerMask=skin.renderingLayerMask;
            bodyShadow.sharedMesh=original;
            bodyShadow.sharedMaterials=skin.sharedMaterials;
            bodyShadow.bones=skin.bones;
            bodyShadow.rootBone=skin.rootBone;
            bodyShadow.quality=skin.quality;
            bodyShadow.localBounds=skin.localBounds;
            bodyShadow.updateWhenOffscreen=true;
        }
        if(bodyShadow)bodyShadow.gameObject.SetActive(castFullBody);
        skin.shadowCastingMode=first?ShadowCastingMode.Off:originalCasting;
        skin.sharedMesh=first?firstPersonMesh:original;
    }
    bool inHands,tickHands;
    void RestoreView(){
        inHands=false;FirstPerson=wasFirst;ViewMesh();Lock(true);vy=speed=0;
    }
    void BeginHands(){
        wasFirst=FirstPerson;FirstPerson=true;
        if(locomotion.stance!=2)transform.rotation=Quaternion.Euler(0,yaw,0);
        hands.Enter();inHands=true;ViewMesh();Lock(true);
    }
    bool PackInput(float dt){
        bool tab=Input.GetKeyDown(KeyCode.Tab);
        if(!Pack.Open){
            if(!tab||unlocked||pose.Active||climb.Active||(ladder&&ladder.Active)||
                !motor.isGrounded||(action.Busy&&(!action.OneHanded||action.Lifting||action.Charging)))return false;
            if(hands.Active)hands.Clear();
            Pack.Show();Lock(false);return true;
        }
        if(Input.GetKeyDown(KeyCode.R)||!motor.isGrounded||transform.position.y<-3){
            Pack.Close();Lock(true);return false;
        }
        if(hands.Active)hands.Move(Vector3.zero,dt);
        else{
            MoveBody(Vector3.down*(2*dt),dt);
            if(action.OneHanded){pose.Rig.Reset();action.Animate(pose.Rig,0,dt);}
        }
        int choice=Pack.Choice();
        bool close=tab||Input.GetKeyDown(KeyCode.Escape)||choice==-2;
        if(!close&&choice==0){
            if(action.Busy)Pack.Notify("Put down or store the item before equipping a tool.");
            else{hands.EquipBar(!hands.BarEquipped);close=true;}
        }else if(!close&&choice>0){
            if(hands.Active)Pack.Notify("Exit X mode to place items.");
            else close=Pack.Transfer(choice,action,Quaternion.Euler(0,yaw,0)*Vector3.forward);
        }
        if(close){Pack.Close();Lock(true);}
        return true;
    }
    float driveSpeed;
    Vector3 driveDirection;
    Rigidbody bumped;
    Vector3 pushPoint,pushForce;
    Rigidbody support;
    Vector3 supportLocal,trackedPosition;
    bool riding;
    // Sample the same material point under the feet, including rotation about the load.
    public void FollowSupport(bool sampleOnly=false){
        if(!motor.enabled||climb.Active||pose.Active){
            support=null;return;
        }
        if(!sampleOnly&&support&&(transform.position-trackedPosition).sqrMagnitude<.0001f){
            var offset=support.position+support.rotation*supportLocal-trackedPosition;
            if(offset.sqrMagnitude>.00000001f&&offset.sqrMagnitude<.25f){
                riding=true;
                motor.Move(offset);
                riding=false;
            }
        }
        trackedPosition=transform.position;
        support=ScoutContact.Floor(transform,out _,out bool rolling);
        if(rolling)support=null;
        if(support)supportLocal=Quaternion.Inverse(support.rotation)*(trackedPosition-support.position);
    }
    void FixedUpdate(){ApplyPush();ApplyWeight();}
    public void ApplyPush(){
        if(bumped&&!hands.Active)bumped.AddForceAtPosition(ScoutContact.Limit(bumped,pushPoint,pushForce,9,Mathf.Max(ScoutContact.Strength,pushForce.y>0?1100:0)),pushPoint);
        bumped=null;
    }
    void OnControllerColliderHit(ControllerColliderHit hit){
        var body=hit.rigidbody;
        
        if(riding||!body||body.isKinematic||hands.Active||action.Steering)return;
        if(!body.GetComponent<HingeJoint>()){
            if(hit.normal.y>.55f||body.GetComponent<Joint>())return;
            bool top=hit.normal.y<-.45f&&hit.moveDirection.y>0;
            var dir=top?Vector3.up:Vector3.ProjectOnPlane(-hit.normal,Vector3.up).normalized;
            if(!top&&Vector3.Dot(dir,driveDirection)<.08f)return;
            bool kick=!top&&body.mass<=1.5f&&hit.point.y-transform.position.y<.55f;
            float target=top?vy:kick?driveSpeed*1.22f:.48f;
            float closing=target-Vector3.Dot(body.GetPointVelocity(hit.point),dir);
            if(closing<=0)return;
            if(kick)dir+=Vector3.up*.37f;
            bumped=body;pushPoint=hit.point;
            pushForce=dir*Mathf.Min(top?21:kick?9:Mathf.Min(ScoutContact.PushStrength*Time.fixedDeltaTime,body.mass*.13f),body.mass*closing)/Time.fixedDeltaTime;
            return;
        }
        var push=Vector3.ProjectOnPlane(hit.moveDirection,Vector3.up);
        if(push.sqrMagnitude<.01f)return;
        bumped=body;pushPoint=hit.point;pushForce=push*Mathf.Clamp(60+Vector3.ProjectOnPlane(motor.velocity,Vector3.up).magnitude*28,60,ScoutContact.PushStrength);
    }
    public void MoveBody(Vector3 delta,float dt){
        driveSpeed=Vector3.ProjectOnPlane(delta,Vector3.up).magnitude/Mathf.Max(.001f,dt);
        driveDirection=Vector3.ProjectOnPlane(delta,Vector3.up).normalized;
        motor.Move(delta);
        driveDirection=Vector3.zero;
        if(delta.y>0)support=null;
        else FollowSupport(true);
    }
    public RungLadder ladder;
    void Update(){
        tickHands=false;
        FollowSupport();
        if(inHands&&!hands.Active)RestoreView();
        float dt=Mathf.Min(Time.deltaTime,.05f);
        if(PackInput(dt))return;
        if(hands.Active){
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.X)||Input.GetKeyDown(KeyCode.R)){
                hands.Exit();RestoreView();
                if(!Input.GetKeyDown(KeyCode.R))return;
            }else{
                if(Application.isFocused){
                    if(Cursor.lockState!=CursorLockMode.Locked)Lock(true);
                    if(!Input.GetMouseButton(0)&&!Input.GetMouseButtonUp(0))Look();
                }
                if(motor.isGrounded&&(Input.GetKeyDown(KeyCode.LeftControl)||Input.GetKeyDown(KeyCode.RightControl)))locomotion.Change((locomotion.stance+1)%3);
                else if(locomotion.Low&&Input.GetKeyDown(KeyCode.Space))locomotion.Change(0);
                if(locomotion.stance!=2)transform.rotation=Quaternion.Euler(0,yaw,0);
                else{
                    yaw+=Input.GetAxisRaw("Horizontal")*88*dt;
                    yaw=transform.eulerAngles.y+Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y,yaw),-72,72);
                }
                var heading=Quaternion.Euler(0,yaw,0);
                hands.Move(heading*new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),dt,heading);
                if(hands.Active)tickHands=true;else RestoreView();
                return;
            }
        }
        if(Input.GetKeyDown(KeyCode.R)||transform.position.y<-3){
            hands.EquipBar(false);
            if(ladder)ladder.Detach();climb.Cancel();action.Release(true);
            if(pose.Active)pose.End(true);
            locomotion.Change(0,true);motor.enabled=false;transform.position=spawn;motor.enabled=true;
            vy=speed=yaw=0;pitch=14;unlocked=false;Lock(true);ViewMesh();
        }
        if(pose.Active){
            if(Input.GetMouseButton(1))Look();
            if(Input.GetKeyDown(KeyCode.Escape))pose.End(true);
            else if(Input.GetKeyDown(KeyCode.P))pose.End(false);
            else pose.Tick(yaw);
            if(!pose.Active){Lock(true);ViewMesh();}
            return;
        }
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(ladder&&ladder.Active){ladder.Detach();vy=0;return;}
            if(climb.Active){climb.Cancel();return;}
            if(action.GrippingDoor){action.LetGoDoor();return;}
            if(action.Busy){action.Release();return;}
            unlocked=true;Lock(false);return;
        }
        if(Input.GetMouseButtonDown(0)){unlocked=false;Lock(true);}
        if(!unlocked)Look();
        if(Input.GetKeyDown(KeyCode.F4))ToggleView();
        var facing=Quaternion.Euler(0,yaw,0);
        var controls=Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),1);
        if(locomotion.stance==2&&!locomotion.Transition){
            yaw+=controls.x*88*dt;
            yaw=transform.eulerAngles.y+Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y,yaw),-72,72);
            facing=Quaternion.Euler(0,yaw,0);
            controls.x=0;
        }
        var wish=facing*controls;
        var rig=pose.Rig;
        rig.Reset();
        if(ladder&&!action.Busy&&!locomotion.Low&&!climb.Active){
            if(!ladder.Active&&Input.GetKeyDown(KeyCode.E)&&ladder.Mount(motor)){
                hands.EquipBar(false);
                support=null;yaw=ladder.transform.eulerAngles.y;
            }
            if(ladder.Active){
                if(Input.GetKeyDown(KeyCode.Space)){ladder.Detach();vy=0;return;}
                ladder.Step(motor,rig,locomotion,controls.z,dt);
                vy=speed=0;
                return;
            }
        }
        bool standKey=locomotion.Low&&Input.GetKeyDown(KeyCode.Space);
        if(standKey)locomotion.Change(0);
        else if(!action.Busy&&!climb.Active&&motor.isGrounded&&(Input.GetKeyDown(KeyCode.LeftControl)||Input.GetKeyDown(KeyCode.RightControl)))
            locomotion.Change((locomotion.stance+1)%3);
        bool running=!locomotion.Low&&(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
        bool jump=!standKey&&!locomotion.Low&&Input.GetKeyDown(KeyCode.Space);
        if(climb.Active||(!action.Busy&&!locomotion.Low&&climb.Request(facing*Vector3.forward,controls.z>.1f,jump,running,motor.isGrounded,dt))){
            hands.EquipBar(false);
            climb.Step(rig,dt);speed=vy=0;return;
        }
        if(!unlocked&&!action.Busy&&Input.GetKeyDown(KeyCode.Alpha1))hands.EquipBar(!hands.BarEquipped);
        if(!unlocked&&Input.GetKeyDown(KeyCode.X)&&motor.isGrounded&&!action.Busy){
            BeginHands();return;
        }
        bool wasGripping=action.Steering;
        var forward=facing*Vector3.forward;
        if(Input.GetKeyDown(KeyCode.G))action.CancelCarry();
        else if(!unlocked&&Input.GetKeyDown(KeyCode.F)&&(motor.isGrounded||action.Busy)){
            if(action.GrippingDoor)action.LetGoDoor();
            else if(action.State==ScoutInteraction.Mode.Carry)action.Prepare();
            else if(!locomotion.Low)action.Cycle(forward);
            if(action.Busy)hands.EquipBar(false);
        }
        action.Aim(dt,Input.GetKey(KeyCode.F),forward);
        if(!locomotion.Low&&Input.GetKeyDown(KeyCode.P)&&motor.isGrounded&&!action.Busy){
            pose.Begin();speed=vy=0;
            if(pose.Active){hands.EquipBar(false);Lock(false);ViewMesh();}
            return;
        }
        float rate=locomotion.stance==2?.86f:locomotion.Low?1.42f:running?6.6f:2.45f;
        if(locomotion.stance!=2&&!action.Steering){
            if(action.State==ScoutInteraction.Mode.Carry){
                bool align=FirstPerson||action.Aiming;
                if(align||wish.sqrMagnitude>.01f)
                    action.TurnCarry(align?facing:Quaternion.LookRotation(wish),dt);
            }else if(FirstPerson)transform.rotation=facing;
            else if(wish.sqrMagnitude>.01f)
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(wish),680*dt);
        }
        float before=transform.eulerAngles.y;
        float lateral=action.State==ScoutInteraction.Mode.Grip?
            (Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0):0;
        var delta=action.Busy?action.Travel(action.Steering?controls:wish,dt,lateral):wish*rate*dt;
        if(action.Steering)yaw+=Mathf.DeltaAngle(wasGripping?before:yaw,transform.eulerAngles.y);
        
        if(motor.isGrounded)vy=jump?(!action.Busy?5.2f:action.CanHop?4.25f:-2):-2;
        vy-=17*dt;
        if(vy>0&&!action.Headroom(vy*dt))vy=0;
        MoveBody(delta+Vector3.up*vy*dt,dt);
        speed=Mathf.MoveTowards(speed,Mathf.Clamp01(Vector3.ProjectOnPlane(motor.velocity,Vector3.up).magnitude/1.35f),dt*7);
        phase+=dt*((action.Busy?action.Speed:rate)+5)*speed;
        float wave=Mathf.Sin(phase)*speed;
        if(action.Busy){action.Animate(rig,wave,dt);return;}
        locomotion.Play(rig,!motor.isGrounded,running,speed,dt,controls.z);
    }
    void Look(){
        yaw+=Input.GetAxis("Mouse X")*sensitivity;
        pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*sensitivity,-65,78);
    }
    public float Clearance(Vector3 focus,Vector3 direction,float distance){
        float radius=Mathf.Max(.14f,follow.nearClipPlane*Mathf.Tan(follow.fieldOfView*.5f*Mathf.Deg2Rad)*Mathf.Sqrt(1+follow.aspect*follow.aspect)+.035f);
        int n=Physics.SphereCastNonAlloc(focus,radius,direction,hits,distance,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(!hits[i].collider.transform.IsChildOf(transform))
            distance=Mathf.Min(distance,Mathf.Max(0,hits[i].distance-.035f));
        return distance;
    }
    void LateUpdate(){
        var q=Quaternion.Euler(pitch,yaw,0);
        if(hands.Active){
            follow.transform.SetPositionAndRotation(transform.position+Vector3.up*(locomotion.Low?locomotion.Focus*1.43f:1.55f),q);
            // Pick through this frame's camera. A click consumed by the pack must never pick a surface.
            if(tickHands)hands.Tick();
        }
        // Apply the one-handed carry pose after locomotion, in either camera mode.
        if(hands.BarEquipped&&hands.Bar.Stage!=2)hands.Bar.Hold(pose.Rig);
        if(hands.Active)return;
        if(FirstPerson&&!pose.Active){
            var eye=pose.parts[4].transform.TransformPoint(pose.parts[4].center);
            var origin=transform.position+Vector3.up*(eye.y-transform.position.y);
            var shift=eye+q*Vector3.forward*.055f-origin;
            follow.transform.SetPositionAndRotation(origin+shift.normalized*Clearance(origin,shift.normalized,shift.magnitude),q);
        }else{
            var focus=transform.position+Vector3.up*locomotion.Focus;
            var dir=q*Vector3.back;
            float limit=Clearance(focus,dir,pose.Active?pose.Zoom:4.1f);
            camDistance=Mathf.Min(limit,camDistance+Time.deltaTime*6);
            follow.transform.SetPositionAndRotation(focus+dir*camDistance,q);
        }
    }
    void OnGUI(){
        if(Pack.Open){Pack.Draw(action,hands.BarEquipped);return;}
        DrawBalance();
        if(!pose||pose.Active||(hands&&hands.Active))return;
        string info=ladder&&ladder.Active?"W climb   S descend   Space release":
            ladder&&!action.Busy&&ladder.Near(transform.position)?"E  Take ladder":climb.Active?"Climb   "+climb.Style+"    Esc cancel":
            action.Busy?action.Hint:hands.BarEquipped?"Crowbar in hand    X use    1 stow":
            locomotion.Hint;
        if((!action.Busy&&!climb.Active&&!(ladder&&ladder.Active))||(action.OneHanded&&!action.Lifting))info+="   Tab pack";
        if(action.Status.Length>0)info=action.Status;
        if(unlocked)info="Click to resume mouse look";
        float width=Mathf.Min(Screen.width-12,610);
        GUI.Box(new Rect((Screen.width-width)/2,Screen.height-46,width,30),info);
        if(FirstPerson)GUI.Label(new Rect(Screen.width/2-4,Screen.height/2-10,16,20),"+");
    }
}
