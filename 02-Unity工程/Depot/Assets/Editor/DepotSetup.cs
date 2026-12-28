using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.IO;
[InitializeOnLoad]
public static class DepotSetup {
 const string path="Assets/Depot.unity";
 static DepotSetup(){EditorApplication.delayCall+=First;}
 static void First(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||File.Exists(path))return;
  if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=First;return;}
  Build();
 }
 static Material Mat(string key,string hex){
  var file="Assets/"+key+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(file);
  if(m)return m;
  m=new Material(Shader.Find("Standard")); ColorUtility.TryParseHtmlString("#"+hex,out var col);m.color=col;m.SetFloat("_Glossiness",.15f);AssetDatabase.CreateAsset(m,file);return m;
 }
 static void Box(Vector3 p,Vector3 size,Material m){
  var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=m.name;g.transform.position=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;
 }
 static GameObject Model(string n, Vector3 pos,float mass=0){
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/"+n+".fbx");
  var g=Object.Instantiate(prefab);g.name=n;
  var anim=g.GetComponent<Animator>();if(anim)Object.DestroyImmediate(anim);
  if(n=="Scout"){
   var skin=g.GetComponentInChildren<SkinnedMeshRenderer>();skin.updateWhenOffscreen=true;
   var mesh=new Mesh();skin.BakeMesh(mesh);
   var ix=System.Array.FindIndex(skin.sharedMaterials,m=>m&&m.name.StartsWith("ink"));
   if(ix>=0){
    var v=mesh.vertices;
    if(mesh.GetTriangles(ix).Average(i=>skin.transform.TransformPoint(v[i]).z)<0)g.transform.Rotate(0,180,0);
   }
   Object.DestroyImmediate(mesh);
  }else if(n=="Locker"){
   var grip=g.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name.StartsWith("Grip"));
   if(grip&&grip.position.z>0)g.transform.Rotate(0,180,0);
  }
  var rr=g.GetComponentsInChildren<Renderer>();var bounds=rr[0].bounds;foreach(var a in rr)bounds.Encapsulate(a.bounds);
  g.transform.position=pos-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
  if(n!="Scout"){
   var box=g.AddComponent<BoxCollider>();box.center=g.transform.InverseTransformPoint(pos+Vector3.up*bounds.extents.y);
   box.size=g.transform.InverseTransformVector(bounds.size);box.size=new Vector3(Mathf.Abs(box.size.x),Mathf.Abs(box.size.y),Mathf.Abs(box.size.z));
   if(mass>0){var rb=g.AddComponent<Rigidbody>();rb.mass=mass;rb.interpolation=RigidbodyInterpolation.Interpolate;}
  }
  return g;
 }
 [MenuItem("Warehouse/Open validation scene")]
 public static void Build(){
  if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
  if(File.Exists(path)){EditorSceneManager.OpenScene(path);return;}
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var ground=Mat("Concrete","87999C");var beam=Mat("Steel","244757");var shelf=Mat("Ochre","D88B39");
  Box(new Vector3(0,-.1f,0),new Vector3(20,.2f,20),ground);
  for(int s=-1;s<=1;s+=2){
   Box(new Vector3(s*10,2,0),new Vector3(.2f,4,20),ground);
   Box(new Vector3(0,2,10*s),new Vector3(20,4,.2f),ground);
   for(int j=-2;j<3;j++){
    Box(new Vector3(s*7,2,j*3),new Vector3(.15f,4,.15f),beam);
    if(j==2)continue;
    foreach(float h in new[]{.25f,1.6f,2.95f}){
     Box(new Vector3(s*7.6f,h,j*3+1.5f),new Vector3(1.5f,.12f,3),shelf);
     Model("Crate",new Vector3(s*7.6f,h+.06f,j*3+1.5f));
    }
   }
  }
  Model("Locker",new Vector3(-1.9f,0,1.4f));Model("Crate",new Vector3(0,.015f,1),6);Model("Cart",new Vector3(2,.015f,1),9);
  var player=new GameObject("Player");player.transform.position=new Vector3(0,.04f,-2);
  var visual=Model("Scout",player.transform.position);visual.transform.SetParent(player.transform,true);
  var motor=player.AddComponent<CharacterController>();motor.height=1.7f;motor.radius=.235f;motor.center=new Vector3(0,.85f,0);motor.skinWidth=.025f;
  var cam=new GameObject("Main Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.nearClipPlane=.05f;
  cam.transform.position=new Vector3(3,2.6f,-6);cam.transform.LookAt(new Vector3(0,1,0));
  player.AddComponent<ScoutMotion>().follow=cam; PoseSetup.Fit(player);
  var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.1f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(48,-31,0);
  RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.68f,.71f,.76f);
  EditorSceneManager.SaveScene(scene,path);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
  Selection.activeGameObject=player;if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.FrameSelected();
 }
}

