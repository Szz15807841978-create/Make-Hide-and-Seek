using UnityEngine;

// One pull of a starter cord. No orientation correction or sustained motor.
[RequireComponent(typeof(Rigidbody))]
public sealed class SpinStarter : MonoBehaviour {
    public float impulse=65f;
    Rigidbody body;
    ScoutMotion player;
    void Awake(){
        body=GetComponent<Rigidbody>();
        body.maxAngularVelocity=36;
        player=FindObjectOfType<ScoutMotion>();
    }
    bool Near=>player&&Vector3.Distance(player.transform.position,body.worldCenterOfMass)<3;
    public void Spin(){
        if(!body.isKinematic)body.AddRelativeTorque(Vector3.up*impulse,ForceMode.Impulse);
    }
    void Update(){if(Near&&Input.GetKeyDown(KeyCode.T))Spin();}
    void OnGUI(){
        if(Near)GUI.Box(new Rect(Screen.width/2-92,Screen.height-94,184,30),"T   Pull spin cord");
    }
}
