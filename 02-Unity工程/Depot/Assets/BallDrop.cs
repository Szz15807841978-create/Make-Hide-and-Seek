using UnityEngine;
public sealed class BallDrop : MonoBehaviour {
    public Rigidbody[] balls;
    Transform player;
    string message="H   Drop five balls from 2 m";
    void Start(){player=FindObjectOfType<ScoutMotion>().transform;}
    bool Near=>player&&Vector3.Distance(player.position,transform.position)<5;
    public bool Drop(){
        for(int i=0;i<balls.Length;i++){
            var rb=balls[i];
            if(!rb||rb.isKinematic)return false;
            var p=transform.TransformPoint(new Vector3((i-2)*1.35f,2.21f,0));
            foreach(var c in Physics.OverlapSphere(p,.22f,~0,QueryTriggerInteraction.Ignore))
                if(c.attachedRigidbody!=rb)return false;
        }
        for(int i=0;i<balls.Length;i++){
            var rb=balls[i];
            rb.position=transform.TransformPoint(new Vector3((i-2)*1.35f,2.21f,0));
            rb.velocity=rb.angularVelocity=Vector3.zero;
            rb.WakeUp();
        }
        return true;
    }
    void Update(){
        if(Near&&Input.GetKeyDown(KeyCode.H))message=Drop()?"H   Repeat drop   /   2 m":"Clear drop points and release balls";
    }
    void OnGUI(){
        if(Near)GUI.Box(new Rect(Screen.width/2-155,121,310,32),message);
    }
}
