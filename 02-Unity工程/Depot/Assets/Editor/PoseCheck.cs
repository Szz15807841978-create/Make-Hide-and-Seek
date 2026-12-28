using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;

[InitializeOnLoad]
public static class PoseCheck {
 const string key="Depot.PoseTest";
 static int frame;
 static PoseCheck(){if(SessionState.GetBool(key,false)) EditorApplication.update+=Step;}
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/Depot.unity");
  SessionState.SetBool(key,true);
  EditorApplication.EnterPlaymode();
 }
 static void Check(bool ok,string message){if(!ok)throw new System.Exception(message);}
 static void Step(){
  if(!EditorApplication.isPlaying||Time.frameCount<10)return;
  try{
   var p=Object.FindObjectOfType<ScoutPose>();
   if(!p)return;
   var cc=p.GetComponent<CharacterController>();
   if(!cc.isGrounded && ++frame<120)return;
   Debug.Log("TEST start "+p.transform.position+" grounded "+cc.isGrounded);
   Check(cc.isGrounded,"ground");
   p.Begin();
   Check(p.Active&&!cc.enabled&&p.parts.Length==17&&p.parts.All(b=>!b.isTrigger),"enter");
   Check(p.samples.Length==6,"samples");
   for(int i=0;i<6;i++){
    p.Edit(Vector3.zero,Vector3.zero,i);
    float height=p.parts[4].bounds.max.y;
    Debug.Log("TEST "+p.samples[i].label+" head "+height+" feet "+p.parts.Min(b=>b.bounds.min.y)+" hand "+p.parts[7].bounds.center);
    Check(Quaternion.Angle(p.parts[11].transform.localRotation,p.samples[i].rotations[11])<.2f&&height>0.8f,"preset "+i);
   }
   p.Edit(Vector3.zero,Vector3.zero,-1);
   var at=p.transform.position;
   p.Edit(Vector3.down*.15f,Vector3.zero);
   Check(Vector3.Distance(at,p.transform.position)<.001f,"floor");
   p.selected=6;
   var old=p.parts[6].transform.rotation;
   p.Edit(Vector3.zero,Vector3.left*10);
   Check(Quaternion.Angle(old,p.parts[6].transform.rotation)>9,"arm");
   Check(p.End(false)&&cc.enabled,"stand");
   p.Begin();
   p.Edit(Vector3.right*.02f,Vector3.zero);
   p.End(true);
   Check(Vector3.Distance(at,p.transform.position)<.001f,"cancel");
   p.Begin();
   p.Edit(Vector3.zero,Vector3.zero,2);
   var ceiling=GameObject.CreatePrimitive(PrimitiveType.Cube);
   ceiling.transform.position=new Vector3(0,1.62f,-2);
   ceiling.transform.localScale=new Vector3(2,.08f,2);
   Physics.SyncTransforms();
   Check(!p.End(false)&&p.Active,"ceiling");
   ceiling.SetActive(false);
   p.Edit(Vector3.zero,Vector3.zero,-1);
   var hand=p.parts[7];
   var prop=GameObject.CreatePrimitive(PrimitiveType.Cube);
   prop.transform.localScale=Vector3.one*.12f;
   prop.transform.position=hand.bounds.center+Vector3.forward*(hand.bounds.extents.z+.061f);
   var body=prop.AddComponent<Rigidbody>();body.useGravity=false;body.mass=6;
   Physics.simulationMode=SimulationMode.Script;
   float start=body.position.z;
   for(int step=0;step<12;step++){
    p.Edit(Vector3.forward*.008f,Vector3.zero);
    Physics.Simulate(.02f);
   }
   Debug.Log("TEST prop displacement "+(body.position.z-start));
   Check(body.position.z-start>.02f,"push");
   prop.SetActive(false);p.End(true);InteractionCheck.Test(p);
   Physics.simulationMode=SimulationMode.FixedUpdate;
   Debug.Log("POSE PLAY PASS");
   Finish(0);
  }catch(System.Exception e){Debug.LogException(e);Finish(1);}
 }
 static void Finish(int code){SessionState.SetBool(key,false);EditorApplication.update-=Step;EditorApplication.Exit(code);}
}
