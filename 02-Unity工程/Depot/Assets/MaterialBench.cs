using UnityEngine;

public sealed class MaterialBench : MonoBehaviour {
    public Rigidbody[] panels;
    public PhysicMaterial reference;
    public Material probeColor;
    public readonly Rigidbody[] probes=new Rigidbody[6];
    Transform player;
    bool released;
    string status="";
    void Start(){player=FindObjectOfType<ScoutMotion>().transform;}
    bool Near=>player&&Vector3.Distance(player.position,transform.position)<7;
    void Update(){
        if(!Near||released)return;
        if(Input.GetKeyDown(KeyCode.V))Run(false);
        if(Input.GetKeyDown(KeyCode.B))Run(true);
        if(Input.GetKeyDown(KeyCode.K)){
            Clear();
            foreach(var panel in panels){panel.isKinematic=false;panel.WakeUp();}
            released=true;
        }
    }
    void OnGUI(){
        if(!Near||released)return;
        GUI.Box(new Rect(Screen.width/2-240,64,480,48),"V   Slide        B   Drop        K   Release boards until restart\n"+status);
    }
    public void Clear(){
        for(int i=0;i<probes.Length;i++)if(probes[i]){
            probes[i].gameObject.SetActive(false);Destroy(probes[i].gameObject);probes[i]=null;
        }
    }
    public void Run(bool drop){
        if(released)return;
        Clear();
        foreach(var panel in panels){
            if(Physics.CheckBox(panel.position+Vector3.up*1.04f,new Vector3(.24f,.94f,1.55f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore)){
                status="Clear the test lanes";return;
            }
        }
        status=drop?"Same drop height   1.50 m":"Same starting speed   2.50 m/s";
        for(int i=0;i<panels.Length;i++){
            var g=GameObject.CreatePrimitive(drop?PrimitiveType.Sphere:PrimitiveType.Cube);
            g.name=drop?"Drop probe":"Slide probe";
            g.transform.position=panels[i].position+(drop?new Vector3(0,1.71f,0):new Vector3(0,.147f,-1.28f));
            g.transform.localScale=drop?Vector3.one*.28f:new Vector3(.32f,.15f,.32f);
            g.GetComponent<Renderer>().sharedMaterial=probeColor;
            g.GetComponent<Collider>().sharedMaterial=reference;
            var rb=probes[i]=g.AddComponent<Rigidbody>();rb.mass=.5f;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            if(!drop)rb.velocity=Vector3.forward*2.5f;
        }
    }
}
