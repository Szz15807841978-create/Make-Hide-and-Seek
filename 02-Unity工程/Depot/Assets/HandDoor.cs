using UnityEngine;

// A sliding curtain is counterbalanced. Only its exposed section collides.
[RequireComponent(typeof(Rigidbody))]
public class HandDoor : MonoBehaviour {
    public bool shutter;
    public Transform[] slats;
    public Vector3 bottom;
    public float travel=2.25f;
    Rigidbody body;
    BoxCollider shape;
    void Awake(){
        body=GetComponent<Rigidbody>();
        shape=GetComponent<BoxCollider>();
        body.solverIterations=18;
        body.solverVelocityIterations=8;
        body.maxAngularVelocity=2.8f;
        if(shutter){
            body.centerOfMass=Vector3.up*.22f;
            body.inertiaTensor=Vector3.one*6;
            Guide();
        }
    }
    public void Apply(Vector3 at,Vector3 force){
        if(shutter)force=Vector3.up*force.y;
        body.AddForceAtPosition(Vector3.ClampMagnitude(force,ScoutContact.PushStrength),at,ForceMode.Force);
    }
    void FixedUpdate(){Guide();}
    public void Guide(){
        if(!shutter)return;
        float y=body.position.y-bottom.y;
        var v=body.velocity;
        v.y=Mathf.Clamp(v.y,Mathf.Max(-1.65f,-y/Time.fixedDeltaTime),Mathf.Min(1.65f,(travel-y)/Time.fixedDeltaTime));
        if(Mathf.Abs(v.y)<.012f)v.y=0;
        body.velocity=v;
        float h=2.52f-Mathf.Clamp(y,0,travel);
        // Leave clearance inside the hood for the next physics step.
        shape.size=new Vector3(2.46f,h-.095f,.085f);
        shape.center=Vector3.up*((h-.095f)*.5f);
        for(int i=0;i<slats.Length;i++){
            float visible=Mathf.Clamp(h-i*.14f,0,.14f);
            slats[i].gameObject.SetActive(visible>.002f);
            if(visible>.002f){
                slats[i].localPosition=Vector3.up*(i*.14f+visible*.5f);
                slats[i].localScale=new Vector3(2.46f,Mathf.Max(.001f,visible-.006f),.085f);
            }
        }
    }
}
