using UnityEngine;

public sealed class ScoutHands : MonoBehaviour {
    public bool Active {get;private set;}
    public bool BarEquipped {get;private set;}
    public ScoutPryBar Bar {get;private set;}
    public int Count {get;private set;}
    public float range=1.45f;
    readonly Collider[] surfaces=new Collider[2];
    readonly Vector3[] local=new Vector3[2],normal=new Vector3[2],rest=new Vector3[2];
    readonly int[] arms={5,8};
    readonly bool[] touching=new bool[2];
    ScoutMotion motion;
    ScoutLocomotion locomotion;
    readonly Vector3[] elbowRest=new Vector3[2];
    CharacterController motor;
    ScoutPose pose;
    Camera view;
    int held=-1;
    Vector2 drag;
    Vector3 load,recoil;
    float vy,phase,walking;
    public bool Right(int i)=>arms[i]==5;
    public Vector3 Point(int i)=>surfaces[i].transform.TransformPoint(local[i]);
    Vector3 SurfaceNormal(int i)=>surfaces[i].transform.TransformDirection(normal[i]);
    void Awake(){
        locomotion=GetComponent<ScoutLocomotion>();motor=GetComponent<CharacterController>();pose=GetComponent<ScoutPose>();
        motion=GetComponent<ScoutMotion>();view=motion.follow;
        Bar=new ScoutPryBar(transform,view);
    }
    public void Enter(){
        if(Active)return;
        pose.Rig.Reset();
        for(int i=0;i<2;i++)elbowRest[i]=pose.Rig[6+i*3].localPosition;
        for(int i=0;i<2;i++)rest[i]=pose.Rig[7+i*3].localPosition;
        Active=true;vy=phase=walking=0;Clear();
    }
    public void EquipBar(bool equip){
        if(BarEquipped==equip)return;
        if(Active)Clear();
        else Bar.Clear();
        BarEquipped=equip;
    }
    public void Stop(){held=-1;drag=Vector2.zero;load=recoil=Vector3.zero;Bar.Stop();}
    public void Clear(){
        Bar.Clear();
        Count=0;Stop();
        for(int i=0;i<2;i++){
            surfaces[i]=null;touching[i]=false;
            pose.Rig[6+i*3].localPosition=elbowRest[i];pose.Rig[7+i*3].localPosition=rest[i];
        }
        pose.Rig.Reset();
    }
    public void Exit(){
        if(!Active)return;
        Clear();Active=false;
    }
    void OnDisable(){Exit();EquipBar(false);}
    void OnDestroy(){Bar?.Dispose();}
    void OnApplicationFocus(bool focused){if(!focused&&Active)Stop();}
    float Cost(int i,int arm){
        var delta=Point(i)-pose.Rig[arm].position;
        return delta.sqrMagnitude;
    }
    void Assign(){
        float a=Cost(0,5),b=Cost(0,8);
        if(Count==2){a+=Cost(1,8);b+=Cost(1,5);}
        arms[0]=a<=b?5:8;arms[1]=13-arms[0];
    }
    public bool Pin(Ray ray){
        if(!Active||BarEquipped||Count>=2)return false;
        RaycastHit hit=default;
        foreach(var candidate in Physics.RaycastAll(ray,range+.3f,~0,QueryTriggerInteraction.Ignore))
            if(!candidate.transform.IsChildOf(transform)&&(!hit.collider||candidate.distance<hit.distance))hit=candidate;
        if(!hit.collider)return false;
        if(Count==1&&Vector3.Distance(hit.point,Point(0))<.05f)return false;
        int i=Count++;
        surfaces[i]=hit.collider;
        local[i]=hit.collider.transform.InverseTransformPoint(hit.point);
        normal[i]=hit.collider.transform.InverseTransformDirection(hit.normal);
        Assign();Pose();
        if(!touching[i]||(i==1&&!touching[0])){
            surfaces[--Count]=null;
            if(Count>0)Assign();
            Pose();return false;
        }
        return true;
    }
    public void Pull(int point,Vector2 drag,bool depth=false){
        if(point<0||point>=Count||!surfaces[point])return;
        held=point;
        var rb=surfaces[point].attachedRigidbody;
        var door=rb?rb.GetComponent<HandDoor>():null;
        Vector3 forward=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up).normalized;
        // For walls use the contact normal, independent of the camera's pitch.
        var n=SurfaceNormal(point);
        bool wall=(!rb||rb.isKinematic)&&Mathf.Abs(n.y)<.45f;
        load=Vector3.ClampMagnitude(wall&&!depth?Vector3.Cross(n,Vector3.up)*drag.x-n*drag.y:
            door&&door.shutter?Vector3.up*drag.y:
            (wall||!depth==ScoutContact.VerticalDrag(rb))?view.transform.right*drag.x+Vector3.up*drag.y:
            view.transform.right*drag.x+forward*drag.y,1)*(Count==1?ScoutContact.Strength*.55f:ScoutContact.Strength);
    }
    bool CheckContact(){
        if(!Active||Count==0)return false;
        if(!surfaces[0]||(Count==2&&!surfaces[1])){Exit();return false;}
        Pose();
        if(!touching[0]&&(Count==1||!touching[1])){Exit();return false;}
        if(Count==2&&(!touching[0]||!touching[1])){
            Stop();
            if(!touching[0]){
                surfaces[0]=surfaces[1];local[0]=local[1];normal[0]=normal[1];arms[0]=arms[1];
            }
            surfaces[1]=null;Count=1;Pose();return false;
        }
        return Count>0;
    }
    static void Apply(Rigidbody body,Vector3 at,Vector3 force){
        if(!body||body.isKinematic)return;
        var door=body.GetComponent<HandDoor>();
        if(door)door.Apply(at,force);
        else body.AddForceAtPosition(Limit(body,at,force),at,ForceMode.Force);
    }
    static Vector3 Limit(Rigidbody body,Vector3 at,Vector3 force){
        return ScoutContact.Limit(body,at,force,1.65f,Mathf.Min(ScoutContact.Strength,body.mass*(force.y>0?16:10)));
        
        

    }
    public void ForceStep(){
        if(!Active||motion.Pack.Open)return;
        motion.FollowSupport();
        if(BarEquipped){Bar.Step();return;}
        if(!CheckContact()||held<0)return;
        int support=1-held;
        var body=surfaces[held].attachedRigidbody;
        var brace=Count==2?surfaces[support].attachedRigidbody:null;
        var feet=ScoutContact.Floor(transform,out var foot);
        // A closed force loop on the same rigid body cannot propel it.
        if(feet&&feet==body&&(Count==1||brace==feet)){recoil=Vector3.zero;return;}
        Vector3 force=ScoutContact.Effort(load);
        // Stop adding energy once a loose contact outruns the arm.
        if(body&&!body.GetComponent<HandDoor>())force=Limit(body,Point(held),force);
        // Both hands on one wall transmit the entire reaction through the feet.
        bool common=body==brace&&(body||Count==2&&surfaces[held]==surfaces[support]);
        float share=Count==1||common&&!body?0:common?.32f:.72f;
        Apply(body,Point(held),force);
        if(brace)Apply(brace,Point(support),-force*share);
        if(feet){
            // The controller has no simulated mass. Account for rider inertia without
            // changing the support body's mass, inertia tensor or friction.
            var reaction=-force*(1-share);
            var axis=Vector3.ProjectOnPlane(reaction,Vector3.up).normalized;
            float remaining=Mathf.Max(0,2.4f-Vector3.Dot(feet.GetPointVelocity(foot),axis));
            // Full traction at rest to overcome loaded static friction.
            float traction=Mathf.Lerp(feet.mass/(feet.mass+motion.StandingMass),1,Mathf.Clamp01(remaining/2.4f));
            var drive=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(reaction,Vector3.up)*traction,
                feet.mass*remaining/Time.fixedDeltaTime);
            if(!feet.isKinematic)feet.AddForceAtPosition(drive+Vector3.up*Mathf.Min(0,reaction.y),foot);
            recoil=Vector3.zero;
            return;
        }
        recoil=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(-force*(1-share),Vector3.up)/180,.22f);
    }
    void FixedUpdate(){if(Active)ForceStep();}
    public void Move(Vector3 input,float dt,Quaternion? heading=null){
        motion.FollowSupport();
        vy=motor.isGrounded?-2:vy-17*dt;
        var orientation=heading??transform.rotation;
        var travel=(Vector3.ClampMagnitude(input,1)*(locomotion.stance==2?.72f:1.3f)+recoil)*dt;
        
        var delta=locomotion.Crawl(travel,orientation,dt)+Vector3.up*vy*dt;
        motor.Move(delta);
        motion.FollowSupport(true);
        walking=Mathf.Clamp01(Vector3.ProjectOnPlane(motor.velocity,Vector3.up).magnitude);
        phase+=dt*8*walking;
        if(locomotion.Low){
            var rig=pose.Rig;rig.Reset();
            locomotion.Play(rig,false,false,walking,dt,Vector3.Dot(input,transform.forward));
        }
        CheckContact();
    }
    public Ray AimRay=>view.ViewportPointToRay(new Vector3(.5f,.5f,0));
    int AimedHand(){
        int closest=-1;
        float best=30;
        var center=view.pixelRect.center;
        for(int i=0;i<Count;i++){
            if(!surfaces[i])continue;
            var p=view.WorldToScreenPoint(Point(i));
            float d=Vector2.Distance(p,center);
            if(p.z>0&&d<best){closest=i;best=d;}
        }
        return closest;
    }
    // Mouse axes report relative motion even when the cursor is locked.
    // Clamp accumulated travel so reversing the mouse immediately reduces effort.
    public static Vector2 HandDrag(Vector2 current,Vector2 delta)=>Vector2.ClampMagnitude(current+delta/18f,1);
    public void Tick(){
        if(!Application.isFocused){Stop();return;}
        if(Input.GetKeyDown(KeyCode.Alpha1)){EquipBar(!BarEquipped);return;}
        if(Input.GetKeyDown(KeyCode.G)){Clear();return;}
        bool down=Input.GetMouseButtonDown(0),pressed=Input.GetMouseButton(0);
        var delta=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
        if(BarEquipped){
            Bar.Tick(AimRay,down,pressed,delta.y);
        }else{
            if(down){
                Stop();
                held=AimedHand();
                if(held<0&&Count<2&&Pin(AimRay))held=Count-1;
            }
            if(!pressed)Stop();
            else if(!down&&held>=0){
                drag=HandDrag(drag,delta);
                Pull(held,drag,Input.GetMouseButton(1));
            }
        }
        Pose();
    }
    public void Pose(){
        if(!Active)return;
        var rig=pose.Rig;rig.Reset();
        for(int i=0;i<2;i++){
            rig[6+3*i].localPosition=elbowRest[i];rig[7+3*i].localPosition=rest[i];
        }
        if(locomotion.Low)locomotion.Play(rig,false,false,walking,0,Vector3.Dot(motor.velocity,transform.forward));
        if(BarEquipped&&Bar.Stage==2){Bar.Pose(rig);return;}
        if(Count==0){if(!locomotion.Low)rig.WalkGrip(.025f,phase,walking,0,0,0);return;}
        var center=Count==1?Point(0):(Point(0)+Point(1))*.5f;
        float bend=Mathf.Clamp(1.28f-(center.y-transform.position.y),0,.43f);
        if(!locomotion.Low)rig.WalkGrip(bend,phase,walking,12+bend*32,0,0);
        for(int i=0;i<Count;i++){
            int arm=arms[i];var c=surfaces[i];
            var n=SurfaceNormal(i);
            var point=Point(i);
            var wrist=point+n*.128f;
            var upper=rig[arm];var elbow=rig[arm+1];var palm=rig[arm+2];
            float length=Vector3.Distance(upper.position,elbow.position)+Vector3.Distance(elbow.position,palm.position);
            float scale=Mathf.Clamp(Vector3.Distance(upper.position,wrist)/length,1,1+.22f/length);
            elbow.localPosition*=scale;palm.localPosition*=scale;
            rig.Reach(arm,wrist,transform.right*(arm==5?.58f:-.58f)-Vector3.up);
            var hand=rig[arm+2];
            hand.rotation=Quaternion.FromToRotation(hand.up,-n)*hand.rotation;
            hand.position=Vector3.MoveTowards(hand.position,wrist,.16f);
            touching[i]=c.enabled&&c.gameObject.activeInHierarchy&&
                (wrist-hand.position).sqrMagnitude<.075f*.075f&&
                (c.ClosestPoint(point)-point).sqrMagnitude<.004f&&
                Vector3.Dot(point-transform.position,transform.forward)>-.05f;
        }
    }
    void DrawCrosshair(bool ready){
        var center=view.pixelRect.center;
        float x=Mathf.Round(center.x),y=Mathf.Round(Screen.height-center.y);
        var old=GUI.color;
        for(int border=1;border>=0;border--){
            GUI.color=border==1?new Color(0,0,0,.8f):ready?new Color(.32f,1,.52f):Color.white;
            float half=1+border,len=5+border*2;
            for(int side=-1;side<=1;side+=2){
                float offset=(side<0?-9:4)-border;
                GUI.DrawTexture(new Rect(x+offset,y-half,len,half*2),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x-half,y+offset,half*2,len),Texture2D.whiteTexture);
            }
        }
        GUI.color=old;
    }
    void OnGUI(){
        if(!Active||motion.Pack.Open)return;
        if(BarEquipped){Bar.Draw();DrawCrosshair(Bar.AimReady);return;}
        var old=GUI.color;
        int aimed=held>=0?held:AimedHand();
        for(int i=0;i<Count;i++){
            if(!surfaces[i])continue;
            var p=view.WorldToScreenPoint(Point(i));if(p.z<=0)continue;
            GUI.color=i==aimed?Color.green:Right(i)?Color.cyan:Color.yellow;
            GUI.DrawTexture(new Rect(p.x-2,Screen.height-p.y-2,4,4),Texture2D.whiteTexture);
            GUI.Box(new Rect(p.x-18,Screen.height-p.y-35,36,23),(i+1)+(Right(i)?"R":"L"));
        }
        GUI.color=old;
        DrawCrosshair(aimed>=0);
        GUI.Box(new Rect(Screen.width/2-295,Screen.height-58,590,45),
            (held>=0?"Drag to apply force    RMB changes depth    Release to look":
             Count==0?"Aim at a surface    Click to pin    Hold LMB and drag to apply force":
             Count==1?"Aim at the contact to drag, or click another surface for the second hand":
             "Aim at either contact and hold LMB to drag")+
            "\nMouse look    1 crowbar    Tab pack    Ctrl stance    G clear    X / Esc exit");
    }
}
