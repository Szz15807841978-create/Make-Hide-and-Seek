using UnityEngine;

// The bar is a unilateral lever. The handle follows the *actual* edge height.
// Mouse travel requests a stroke, not a target position for the rigidbody.
public sealed class ScoutPryBar {
    public const float Handle=.84f, MaxSwing=40f;
    public const float MinSpan=.09f, MaxSpan=.27f;
    const float Toes=.024f;
    readonly Transform player;
    readonly Camera view;
    readonly CharacterController motor;
    readonly ScoutLocomotion loco;
    readonly RaycastHit[] hits=new RaycastHit[32];
    readonly Collider[] blockers=new Collider[32];
    Collider edge,baseShape;
    Rigidbody load,baseBody;
    Vector3 localTip,localNormal,localHeel,localUp,heelStart,outward,tipStart;
    float span,stroke,pressure,force,travel;
    bool dragging,preview;
    Vector3 candidate;
    string feedback="";
    float until;
    PryBarModel model;
    public int Stage {get;private set;}
    public bool AimReady=>preview||dragging;
    public float LiftForce=>force;
    public float HandForce {get;private set;}
    Vector3 Tip=>edge.transform.TransformPoint(localTip);
    Vector3 Heel=>baseShape.transform.TransformPoint(localHeel);
    Vector3 Normal=>edge.transform.TransformDirection(localNormal);
    float Angle=>60-Mathf.Asin(Mathf.Clamp(travel/span,0,.75f))*Mathf.Rad2Deg;
    Vector3 Grip=>GripAt(Heel,outward,Angle);
    static Vector3 GripAt(Vector3 heel,Vector3 direction,float angle)=>
        heel+Vector3.up*.028f+Handle*(direction*Mathf.Cos(angle*Mathf.Deg2Rad)+Vector3.up*Mathf.Sin(angle*Mathf.Deg2Rad));
    public ScoutPryBar(Transform owner,Camera camera){
        player=owner;view=camera;
        motor=owner.GetComponent<CharacterController>();
        loco=owner.GetComponent<ScoutLocomotion>();
    }
    public static float Stroke(float arm)=>arm*Mathf.Sin(MaxSwing*Mathf.Deg2Rad);
    public static bool ValidSpan(float arm)=>arm>=MinSpan&&arm<=MaxSpan;
    public static float Output(float arm,float rise,float speed,float input,out float hand){
        hand=0;
        if(!ValidSpan(arm)||input<=0||rise>=Stroke(arm)||speed>=.46f)return 0;
        float angle=Mathf.Asin(Mathf.Clamp01(rise/arm));
        float ratio=Handle*Mathf.Cos(60*Mathf.Deg2Rad-angle)/(arm*Mathf.Cos(angle));
        float error=Mathf.Clamp01(input)-Mathf.Max(0,rise)/Stroke(arm);
        if(error<=0)return 0;
        float effort=92f*Mathf.Clamp01(error*2.3f)*Mathf.Clamp01((.46f-speed)/.32f);
        float output=Mathf.Min(360,effort*ratio);
        hand=output/ratio;
        return output;
    }
    public void Stop(){dragging=preview=false;pressure=force=HandForce=0;}
    public void Clear(){
        Stop();Stage=0;load=baseBody=null;edge=baseShape=null;
        span=travel=stroke=0;until=0;model?.Hide();
    }
    public void Dispose(){Clear();model?.Dispose();model=null;}
    bool Refuse(string why,bool reset=false){
        if(reset)Clear();
        feedback=why;until=Time.unscaledTime+1.6f;return false;
    }
    bool Trace(Ray ray,out RaycastHit first){
        first=default;
        int n=Physics.RaycastNonAlloc(ray,hits,2.42f,~0,QueryTriggerInteraction.Ignore);
        if(n==hits.Length)return false;
        for(int i=0;i<n;i++){
            var h=hits[i];
            if(h.collider.transform.IsChildOf(player))continue;
            if(!first.collider||h.distance<first.distance)first=h;
        }
        return first.collider;
    }
    static Vector3 Flat(Vector3 v)=>Vector3.ProjectOnPlane(v,Vector3.up);
    bool CanStand()=>motor.isGrounded&&!loco.Transition&&loco.stance!=2;
    bool Accessible(Vector3 tip,Vector3 normal){
        var toUser=Flat(player.position-tip);
        return toUser.magnitude>=.68f&&toUser.magnitude<=1.52f&&
            Vector3.Dot(toUser.normalized,normal)>.64f&&Vector3.Dot(player.forward,-toUser.normalized)>.48f;
    }
    string SupportError(RaycastHit h,out Vector3 delta){
        delta=Flat(h.point-Tip);
        if(h.rigidbody==load||h.normal.y<.9f||Mathf.Abs(h.point.y-Tip.y)>.055f)
            return "Choose a separate, level support next to the edge.";
        if(!ValidSpan(delta.magnitude)||Vector3.Dot(delta.normalized,Flat(Normal).normalized)<.89f)
            return "Hold on the marked floor and drag down (9 - 27 cm).";
        var direction=delta.normalized;
        if(!ClearBar(h.collider,h.point,direction,GripAt(h.point,direction,60)))
            return "No space for the bar. Try another support.";
        return null;
    }
    bool Choose(Ray ray){
        if(!CanStand())return Refuse("Plant your feet. Stand or crouch.");
        if(!Trace(ray,out var h))return Refuse(Stage==0?"Move closer. Aim at the lower side of a crate.":"Aim at the floor along the yellow line.");
        if(Stage==0){
            var rb=h.rigidbody;
            if(!rb||rb.isKinematic||rb.GetComponent<Joint>()||rb.GetComponent<HandDoor>()||
                (rb.constraints&RigidbodyConstraints.FreezePositionY)!=0||!(h.collider is BoxCollider))
                return Refuse("Choose a movable crate, plank or flat lid.");
            if(ScoutContact.Floor(player,out _)==rb)return Refuse("Step off the load first.");
            if(Mathf.Abs(h.normal.y)>.32f)return Refuse("Aim at the side, near its bottom edge.");
            var n=Flat(h.normal).normalized;
            // Approximate a tapered steel toe at an exposed box seam. Never
            // reach through a side panel to the far side of a container.
            var from=h.point-n*Toes;
            from.y=h.collider.bounds.min.y-.04f;
            if(!h.collider.Raycast(new Ray(from,Vector3.up),out var under,h.collider.bounds.size.y+.1f)||
                under.normal.y>-.82f||Mathf.Abs(h.point.y-under.point.y)>.145f)
                return Refuse("Aim within 14 cm of the lower edge.");
            if(!Accessible(under.point,n))return Refuse("Face the edge from about 1 metre away.");
            edge=h.collider;load=rb;
            localTip=edge.transform.InverseTransformPoint(under.point);
            localNormal=edge.transform.InverseTransformDirection(n);
            tipStart=under.point;Stage=1;until=0;
            return true;
        }
        if(!CheckEdge())return false;
        string error=SupportError(h,out var delta);
        if(error!=null)return Refuse(error);
        baseShape=h.collider;baseBody=h.rigidbody;
        localHeel=baseShape.transform.InverseTransformPoint(h.point);
        localUp=baseShape.transform.InverseTransformDirection(h.normal);
        heelStart=h.point;tipStart=Tip;span=delta.magnitude;stroke=Stroke(span);
        outward=delta.normalized;travel=0;Stage=2;until=0;
        return true;
    }
    bool CheckEdge(){
        if(!edge||!edge.enabled||edge.isTrigger||!edge.gameObject.activeInHierarchy||!load||load.isKinematic||
            load.GetComponent<Joint>()||(load.constraints&RigidbodyConstraints.FreezePositionY)!=0||
            edge.attachedRigidbody!=load||!CanStand()||ScoutContact.Floor(player,out _)==load)
            return Refuse("Contact lost. Set the bar again.",true);
        if(!Accessible(Tip,Flat(Normal).normalized)||(Stage==1&&Vector3.Distance(Tip,tipStart)>.075f))
            return Refuse("Moved off the edge. Reposition the tip.",true);
        return true;
    }
    bool ClearBar(Collider support,Vector3 heel,Vector3 direction,Vector3 grip){
        var start=heel+Vector3.up*.034f;
        int n=Physics.OverlapCapsuleNonAlloc(start,grip,.019f,blockers,~0,QueryTriggerInteraction.Ignore);
        if(n==blockers.Length)return false;
        for(int i=0;i<n;i++){
            var c=blockers[i];
            if(c==support||c.transform.IsChildOf(player))continue;
            return false;
        }
        // Check the approach to the seam as well as the long arm.
        n=Physics.OverlapCapsuleNonAlloc(start,Tip+direction*.032f+Vector3.up*.019f,.009f,blockers,~0,QueryTriggerInteraction.Ignore);
        if(n==blockers.Length)return false;
        for(int i=0;i<n;i++)
            if(blockers[i]!=support&&blockers[i]!=edge&&!blockers[i].transform.IsChildOf(player))return false;
        return true;
    }
    bool CheckBase(){
        if(!baseShape||!baseShape.enabled||baseShape.isTrigger||!baseShape.gameObject.activeInHierarchy||
            baseShape.attachedRigidbody!=baseBody||baseShape.transform.TransformDirection(localUp).y<.88f||
            Vector3.Distance(Heel,heelStart)>.045f)return Refuse("Support shifted. Reset the heel.",true);
        var separation=Tip-Heel;
        travel=separation.y-(tipStart.y-heelStart.y);
        if(travel<-.035f||travel>stroke+.026f||
            (Flat(separation)+outward*span).magnitude>.066f||Vector3.Dot(Normal,outward)<.57f)
            return Refuse("Tip slipped. Pick the edge again.",true);
        if(!ClearBar(baseShape,Heel,outward,Grip))return Refuse("Bar obstructed. Choose a clear path.",true);
        return true;
    }
    public bool PointerDown(Ray ray){
        Stop();
        if(Stage<2&&!Choose(ray))return false;
        // A valid heel placement is also the start of the stroke.
        if(Stage==2){
            dragging=true;until=0;
        }
        return true;
    }
    public static float DragPressure(float current,float deltaY)=>Mathf.Clamp01(current-deltaY/22f);
    public void Step(){
        force=HandForce=0;
        if(loco.Transition){Stop();return;}
        if(Stage==0||!CheckEdge()||Stage!=2||!CheckBase()||pressure<=0)return;
        var hand=Grip;
        var shoulder=player.position+Vector3.up*(loco.Low?1.02f:1.27f);
        if(Vector3.Distance(hand,shoulder)>.97f||Vector3.Dot(hand-player.position,player.forward)<.075f){
            Refuse("Handle out of reach. Crouch or adjust your stance.");return;
        }
        float speed=load.GetPointVelocity(Tip).y-(baseBody?baseBody.GetPointVelocity(Heel).y:0);
        float output=Output(span,travel,speed,pressure,out float handForce);
        if(output<=0)return;
        // Limit the point velocity increment, including rotation about the
        // centre of mass, to prevent launching a light or very narrow prop.
        var torque=Vector3.Cross(Tip-load.worldCenterOfMass,Vector3.up);
        var local=Quaternion.Inverse(load.rotation*load.inertiaTensorRotation)*torque;
        var tensor=load.inertiaTensor;
        float inverse=1/load.mass+local.x*local.x/Mathf.Max(.0001f,tensor.x)+
            local.y*local.y/Mathf.Max(.0001f,tensor.y)+local.z*local.z/Mathf.Max(.0001f,tensor.z);
        float cap=Mathf.Max(0,.46f-speed)/(Time.fixedDeltaTime*inverse);
        force=Mathf.Min(output,cap);
        HandForce=handForce*force/output;
        load.AddForceAtPosition(Vector3.up*force,Tip,ForceMode.Force);
        if(baseBody&&!baseBody.isKinematic)
            baseBody.AddForceAtPosition(Vector3.down*(force+HandForce),Heel,ForceMode.Force);
    }
    public void Tick(Ray aim,bool down,bool pressed,float deltaY){
        preview=false;
        if(down)PointerDown(aim);
        if(!pressed)Stop();
        else if(!down&&dragging)pressure=DragPressure(pressure,deltaY);
        if(!down&&Stage==1&&edge&&CanStand()&&Trace(aim,out var hit)&&SupportError(hit,out _)==null){
            candidate=hit.point;preview=true;until=0;
        }
    }
    public void Hold(ScoutRig rig){
        var right=player.right;
        var forward=player.forward;
        var shoulder=rig[5].position;
        var wrist=shoulder+right*.16f+forward*.28f-Vector3.up*.39f;
        wrist.y=Mathf.Max(wrist.y,player.position.y+.29f);
        rig.Reach(5,wrist,right*.6f-Vector3.up-forward*.45f);
        var hand=rig[7];
        hand.rotation=Quaternion.FromToRotation(hand.up,-right+forward*.55f)*hand.rotation;
        if(model==null)model=new PryBarModel();
        model.ShowHeld(hand.position+hand.up*.065f,forward,Vector3.up);
    }
    public void Pose(ScoutRig rig){
        if(Stage!=2||!edge||!baseShape)return;
        var grip=Grip;
        var shaft=(grip-Heel).normalized;
        if(!loco.Low)rig.WalkGrip(.37f,0,0,35,0,0);
        for(int i=0;i<2;i++){
            int arm=i==0?5:8;
            var side=player.right*(i==0?1:-1);
            var wrist=grip-shaft*(i*.135f)+side*.055f+Vector3.up*.045f;
            rig.Reach(arm,wrist,side*.6f-Vector3.up-player.forward*.4f);
            var palm=rig[arm+2];
            palm.rotation=Quaternion.FromToRotation(palm.up,-side)*palm.rotation;
        }
        if(model==null)model=new PryBarModel();
        model.Show(Heel,Tip,grip);
    }
    void Marker(Vector3 pos,string label,Color color,float side){
        var p=view.WorldToScreenPoint(pos);
        if(p.z<=0)return;
        GUI.color=color;
        GUI.DrawTexture(new Rect(p.x-2,Screen.height-p.y-2,4,4),Texture2D.whiteTexture);
        GUI.Box(new Rect(p.x+side*25-12,Screen.height-p.y-12,24,24),label);
    }
    void HeelGuide(){
        var n=Flat(Normal).normalized;
        var first=view.WorldToScreenPoint(Tip+n*MinSpan);
        var last=view.WorldToScreenPoint(Tip+n*MaxSpan);
        if(first.z<=0||last.z<=0)return;
        var a=new Vector2(first.x,Screen.height-first.y);
        var b=new Vector2(last.x,Screen.height-last.y);
        var delta=b-a;
        var saved=GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);
        GUI.color=new Color(1,.74f,.16f);
        GUI.DrawTexture(new Rect(a.x,a.y-2,delta.magnitude,4),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(a.x,a.y-5,2,10),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(a.x+delta.magnitude-2,a.y-5,2,10),Texture2D.whiteTexture);
        GUI.matrix=saved;
    }
    public void Draw(){
        var old=GUI.color;
        if(Stage>0&&edge){
            Marker(Tip,"T",Color.cyan,-1);
            if(Stage==1)HeelGuide();
            else if(baseShape)Marker(Heel,"H",Color.yellow,1);
        }
        float width=Mathf.Min(640,Screen.width-14);
        float x=(Screen.width-width)/2,y=Screen.height-98;
        GUI.color=Color.white;
        var hint=Stage==0?"1 / 2    Aim at the lower side of a crate and click LMB":
            Stage==1?(preview?"2 / 2    Hold LMB here and drag down   |   "+Mathf.RoundToInt(Flat(candidate-Tip).magnitude*100)+" cm arm":
                "2 / 2    Aim along the yellow line until the crosshair turns green"):
            (dragging?"Drag down   /   Release to stop":"Hold LMB and drag down")+"   |   "+Mathf.RoundToInt(span*100)+" cm arm    "+
            Mathf.RoundToInt(force)+" N    "+Mathf.RoundToInt(Mathf.Max(0,travel)*100)+" / "+Mathf.RoundToInt(stroke*100)+" cm";
        if(until>Time.unscaledTime)hint=feedback;
        else if(Stage==2&&pressure>.8f&&force>0&&travel<.003f)hint="Resisting  /  Try a closer support or remove weight    "+Mathf.RoundToInt(force)+" N";
        string controls=Stage==1?"Closer to T = more force, less lift     G reset     Mouse look     X exit":
            "G reset    Mouse look    Ctrl stance    1 stow    Tab pack    X exit";
        GUI.Box(new Rect(x,y,width,82),"CROWBAR     /     "+hint+"\n\n"+controls);
        GUI.color=new Color(.12f,.17f,.2f);
        GUI.DrawTexture(new Rect(x+16,y+29,width-32,7),Texture2D.whiteTexture);
        GUI.color=Color.yellow;
        if(pressure>0)GUI.DrawTexture(new Rect(x+16,y+29,(width-32)*pressure,7),Texture2D.whiteTexture);
        if(Stage==2){
            GUI.color=Color.cyan;
            GUI.DrawTexture(new Rect(x+16+(width-35)*Mathf.Clamp01(travel/stroke),y+27,3,11),Texture2D.whiteTexture);
        }
        GUI.color=old;
    }
}
