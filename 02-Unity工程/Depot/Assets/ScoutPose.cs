using UnityEngine;

public class ScoutPose : MonoBehaviour
{
    public BoxCollider[] parts;
    public ScoutRig Rig {get;private set;}
    public bool IK {get;private set;}
    public void ToggleIK(){IK=!IK;dragging=false;}
    [System.Serializable] public class Sample { public string label; public Quaternion[] rotations; }
    public Sample[] samples;
    public bool Active {get; private set;}
    public float Zoom {get; private set;} = 3.1f;
    public int selected;
    CharacterController motor;
    Quaternion[] rest, previous;
    Vector3 origin;
    bool dragging, blocked;
    int sample = -1;
    readonly Collider[] candidates = new Collider[64];
    Camera view;
    void Awake()
    {
        motor = GetComponent<CharacterController>();
        view = GetComponent<ScoutMotion>().follow;
        rest = new Quaternion[parts.Length];
        previous = new Quaternion[parts.Length];
        Read(rest);Rig=new ScoutRig(transform,parts);
    }
    void Read(Quaternion[] q) { for(int i=0;i<parts.Length;i++) q[i]=parts[i].transform.localRotation; }
    void Apply(Quaternion[] q) { for(int i=0;i<parts.Length;i++) parts[i].transform.localRotation=q[i]; }
    public void Begin()
    {
        Rig.Reset();origin=transform.position;
        motor.enabled=false;
        Active=true;
        sample=-1;
        Apply(rest);
        foreach(var b in parts) b.isTrigger=false;
        Ground();
        blocked=Intersects();
        if(blocked) End(true);
    }
    void Ground()
    {
        Physics.SyncTransforms();
        float low=float.PositiveInfinity;
        foreach(var b in parts) low=Mathf.Min(low,b.bounds.min.y);
        transform.position+=Vector3.up*(origin.y+.004f-low);
        Physics.SyncTransforms();
    }
    bool Intersects()
    {
        Physics.SyncTransforms();
        foreach(var b in parts)
        {
            var bounds=b.bounds;
            int count=Physics.OverlapBoxNonAlloc(bounds.center,bounds.extents,candidates,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            if(count==candidates.Length)return true;
            for(int j=0;j<count;j++)
            {
                var c=candidates[j];
                if(c.transform.IsChildOf(transform))continue;
                if(Physics.ComputePenetration(b,b.transform.position,b.transform.rotation,
                    c,c.transform.position,c.transform.rotation,out _,out float depth) &&
                    depth>(c.attachedRigidbody && !c.attachedRigidbody.isKinematic ? .025f : .001f))return true;
            }
        }
        return false;
    }
    public bool End(bool cancel)
    {
                var p=cancel?origin:transform.position;
        // Verify the actual standing silhouette as well as the movement capsule.
        if(!cancel){
            Read(previous);
            Apply(rest);
            bool obstructed=Intersects();
            Apply(previous);
            Physics.SyncTransforms();
            if(obstructed){blocked=true;return false;}
        }
        if(!cancel){
            var center=p+transform.rotation*motor.center;
            var axis=Vector3.up*(motor.height*.5f-motor.radius);
            foreach(var c in Physics.OverlapCapsule(center-axis,center+axis,motor.radius-.005f,~0,QueryTriggerInteraction.Ignore))
                if(!c.transform.IsChildOf(transform)){blocked=true;return false;}
        }
        foreach(var b in parts)b.isTrigger=true;
        Apply(rest);
        transform.position=p;
        motor.enabled=true;
        dragging=Active=false;
        return true;
    }
    public void Edit(Vector3 move,Vector3 angles,int preset=-2)
    {
        Read(previous);
        var pos=transform.position;
        if(preset!=-2) {
            Apply(preset<0?rest:samples[preset].rotations);
            Ground();
        }
        transform.position+=move;
        var t=parts[selected].transform;
                if(angles!=Vector3.zero){
            t.rotation=Quaternion.Euler(angles)*t.rotation;
            Rig.Limit(selected);
        }
        blocked=Intersects();
        if(blocked){
            Apply(previous);
            transform.position=pos;
            Physics.SyncTransforms();
        }else if(preset!=-2)sample=preset;
    }
    public void MoveIK(Vector3 delta){
        int start=ScoutRig.Chain(selected);
        if(start<0)return;
        Read(previous);
        Rig.Drag(selected,Rig[start+2].position+delta);
        blocked=Intersects();
        if(blocked){Apply(previous);Physics.SyncTransforms();}
    }
    public void Tick(float yaw)
    {
        if(Input.GetKeyDown(KeyCode.I))ToggleIK();
        if(dragging&&IK&&ScoutRig.Chain(selected)>=0){
            MoveIK(view.transform.forward*Input.mouseScrollDelta.y*.06f);
        }else Zoom=Mathf.Clamp(Zoom-Input.mouseScrollDelta.y*.24f,1.2f,5);
        if(Input.GetKeyDown(KeyCode.Tab)) selected=(selected+1)%parts.Length;
        if(Input.GetMouseButtonDown(0)){
            Ray ray=view.ScreenPointToRay(Input.mousePosition);
            dragging=false;
            if(Physics.Raycast(ray,out var hit,20,~0,QueryTriggerInteraction.Ignore)){
                int index=System.Array.IndexOf<Collider>(parts,hit.collider);
                if(index>=0){selected=index;dragging=true;}
            }
        }
        if(!Input.GetMouseButton(0))dragging=false;
        int preset=-2;
        if(Input.GetKeyDown(KeyCode.Backspace))preset=-1;
        for(int i=0;i<samples.Length;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))preset=i;
        float dt=Mathf.Min(Time.deltaTime,.04f);
        var q=Quaternion.Euler(0,yaw,0);
        var move=q*Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"),Key(KeyCode.E,KeyCode.Q),Input.GetAxisRaw("Vertical")),1)*(.55f*dt);
        var angles=new Vector3(Key(KeyCode.UpArrow,KeyCode.DownArrow),Key(KeyCode.RightArrow,KeyCode.LeftArrow),Key(KeyCode.X,KeyCode.Z))*75*dt;
        if(dragging&&IK&&ScoutRig.Chain(selected)>=0){
            var delta=view.transform.right*Input.GetAxis("Mouse X")+view.transform.up*Input.GetAxis("Mouse Y");
            if(delta.sqrMagnitude>0)MoveIK(Vector3.ClampMagnitude(delta*.035f,.055f));
        }else if(dragging)angles+=Vector3.ClampMagnitude(new Vector3(-Input.GetAxis("Mouse Y"),Input.GetAxis("Mouse X"),0)*3,4);
        if(move!=Vector3.zero||angles!=Vector3.zero||preset!=-2)Edit(move,q*angles,preset);
    }
    static int Key(KeyCode a,KeyCode b)=>(Input.GetKey(a)?1:0)-(Input.GetKey(b)?1:0);
    void OnGUI(){
        if(!Active)return;
        string label=sample<0?"Manual":samples[sample].label;
        GUI.Box(new Rect(10,10,535,74),"I: "+(IK?"IK":"FK")+"   /   "+parts[selected].name+"   /   "+label+(blocked?"   /   BLOCKED":"")+
          "\nDrag limb   RMB orbit   Tab + arrows   Z/X roll   WASD   Q/E"+
          "\n1-3 Basic   4-6 Animset   Backspace neutral   P stand   Esc cancel");
        var box=parts[selected];
        var p=view.WorldToScreenPoint(box.bounds.center);
        if(p.z>0){
            var old=GUI.color;GUI.color=blocked?Color.red:Color.cyan;
                        GUI.DrawTexture(new Rect(p.x-5,Screen.height-p.y-5,10,10),Texture2D.whiteTexture);
            GUI.Label(new Rect(p.x+8,Screen.height-p.y-12,100,24),box.name);
            GUI.color=old;
        }
    }
    void OnDrawGizmosSelected(){
        if(parts==null||selected<0||selected>=parts.Length)return;
        foreach(var b in parts)if(b){
            Gizmos.matrix=b.transform.localToWorldMatrix;
            Gizmos.color=b==parts[selected]?Color.yellow:Color.cyan;
            Gizmos.DrawWireCube(b.center,b.size);
        }
        Gizmos.matrix=Matrix4x4.identity;
    }
}


