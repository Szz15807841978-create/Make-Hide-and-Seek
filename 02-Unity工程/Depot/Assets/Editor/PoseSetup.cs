using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using System.Linq;
using System.Collections.Generic;
using H=UnityEngine.HumanBodyBones;

public static class PoseSetup {
 static readonly string[] names="Hips Spine Chest Neck Head ArmL ForearmL HandL ArmR ForearmR HandR ThighL ShinL FootL ThighR ShinR FootR".Split(' ');
 static readonly H[] human={H.Hips,H.Spine,H.Chest,H.Neck,H.Head,H.LeftUpperArm,H.LeftLowerArm,H.LeftHand,H.RightUpperArm,H.RightLowerArm,H.RightHand,H.LeftUpperLeg,H.LeftLowerLeg,H.LeftFoot,H.RightUpperLeg,H.RightLowerLeg,H.RightFoot};
 public static void Build(){
  var scene=EditorSceneManager.OpenScene("Assets/Depot.unity");
  var player=GameObject.Find("Player");
  Fit(player);
  EditorSceneManager.SaveScene(scene);
  Debug.Log("POSE BUILT");
 }
 [MenuItem("Warehouse/Rebuild Scout pose colliders and samples")]
 static void Refit(){
  var player=Object.FindObjectOfType<ScoutMotion>();
  if(!player||Application.isPlaying)return;
  Undo.RegisterFullObjectHierarchyUndo(player.gameObject,"Fit Scout");
  Fit(player.gameObject);
  EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
 }
 public static void Fit(GameObject player){
  if(!new[]{"Basic","ANIMSET","Crawl"}.All(p=>AssetDatabase.IsValidFolder("Assets/Motions/"+p)))
   throw new System.InvalidOperationException("Rebaking needs the optional source animations. Open Assets/Depot.unity for normal play.");
  var skin=player.GetComponentInChildren<SkinnedMeshRenderer>();
  var pose=player.GetComponent<ScoutPose>();if(!pose)pose=player.AddComponent<ScoutPose>();
  var rig=player.transform.Find("Scout").gameObject;
  var rb=rig.GetComponent<Rigidbody>();if(!rb)rb=rig.AddComponent<Rigidbody>();
  rb.isKinematic=true;rb.useGravity=false;
  var bones=names.Select(n=>rig.GetComponentsInChildren<Transform>().Single(t=>t.name==n)).ToArray();
  var mesh=new Mesh();skin.BakeMesh(mesh);
  var vertices=mesh.vertices;
  // Renderer bounds include animation padding. Align using the actual soles.
  float bottom=vertices.Min(v=>skin.transform.TransformPoint(v).y);
  rig.transform.position+=Vector3.up*(player.transform.position.y-player.GetComponent<CharacterController>().skinWidth+.003f-bottom);
  var weights=skin.sharedMesh.boneWeights;
  var indices=skin.bones;
  if(!player.GetComponent<ScoutInteraction>())player.AddComponent<ScoutInteraction>();
  // Exclude the head only from the local camera mesh. Keep the head collider and both arms.
  var fp=Object.Instantiate(skin.sharedMesh);
  for(int s=0;s<fp.subMeshCount;s++){
   var tri=fp.GetTriangles(s);
   var keep=new List<int>();
   for(int j=0;j<tri.Length;j+=3){
    if(indices[weights[tri[j]].boneIndex0]==bones[4])continue;
    keep.Add(tri[j]);keep.Add(tri[j+1]);keep.Add(tri[j+2]);
   }
   fp.SetTriangles(keep,s,false);
  }
  fp.name="ScoutFirstPerson";
  const string fpPath="Assets/Models/ScoutFirstPerson.asset";
  var existing=AssetDatabase.LoadAssetAtPath<Mesh>(fpPath);
  if(existing){EditorUtility.CopySerialized(fp,existing);Object.DestroyImmediate(fp);fp=existing;}
  else AssetDatabase.CreateAsset(fp,fpPath);
  player.GetComponent<ScoutMotion>().firstPersonMesh=fp;
  AssetDatabase.SaveAssets();

  pose.parts=new BoxCollider[bones.Length];
  for(int i=0;i<bones.Length;i++){
   var t=bones[i];
   var points=new List<Vector3>();
   for(int j=0;j<vertices.Length;j++)
    if(indices[weights[j].boneIndex0]==t)points.Add(t.InverseTransformPoint(skin.transform.TransformPoint(vertices[j])));
   Debug.Log("POSE "+t.name+" p="+t.position+" verts="+points.Count);
   if(points.Count<4)throw new System.Exception("Empty bone "+t.name);
   var data=new Bounds(points[0],Vector3.zero);
   foreach(var point in points)data.Encapsulate(point);
   var b=t.GetComponent<BoxCollider>();if(!b)b=t.gameObject.AddComponent<BoxCollider>();
   b.center=data.center;b.size=data.size*.96f;b.isTrigger=true;
   pose.parts[i]=b;
   Debug.Log("POSE size "+Vector3.Scale(b.size,t.lossyScale));
  }
  Object.DestroyImmediate(mesh);
  var locomotion=player.GetComponent<ScoutLocomotion>();if(!locomotion)locomotion=player.AddComponent<ScoutLocomotion>();
  var tracks=new List<ScoutLocomotion.Track>();
  var samples=new List<ScoutPose.Sample>();
  foreach(string pack in new[]{"Basic","ANIMSET"}){
   string folder="Assets/Motions/"+pack;
   var files=AssetDatabase.FindAssets("t:Model",new[]{folder}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
   var model=AssetDatabase.LoadAssetAtPath<GameObject>(files.Single(f=>!f.Contains("@")));
   var go=Object.Instantiate(model);
   try{
    var animator=go.GetComponent<Animator>();
    animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
    foreach(string mode in pack=="Basic"?new[]{"Idle","Walk","Crouch","Run","Jump","Sneak"}:new[]{"Idle","Walk","Crouch"}){
     var file=files.Single(f=>f.Contains("@")&&(mode=="Idle"?f.Contains("@Idle"):mode=="Sneak"?f.Contains("Crouch01_Walk"):f.Contains("@"+mode)&&!f.Contains("Crouch01_Walk")));
     var clip=AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
     if(!clip.isHumanMotion||!animator.isHuman)throw new System.Exception(file+" invalid rig");
     var graph=PlayableGraph.Create();
     var saved=bones.Select(t=>t.localRotation).ToArray(); var world=bones.Select(t=>t.rotation).ToArray();
     try{
      var output=AnimationPlayableOutput.Create(graph,"sample",animator);
      var play=AnimationClipPlayable.Create(graph,clip);
      output.SetSourcePlayable(play);graph.Play();
      int count=pack=="Basic"?48:0;
      var track=new ScoutLocomotion.Track{length=clip.length,keys=new Quaternion[count*17]};
      for(int k=-1;k<count;k++){
      for(int j=0;j<bones.Length;j++)bones[j].localRotation=saved[j];
      play.SetTime(clip.length*(k<0?.24:(double)k/count));graph.Evaluate(0);
      // Match segment directions in model space, preserving the Scout's own bone lengths and axes.
      foreach(int i in new[]{0,1,2,3,5,6,8,9,11,12,14,15}){
              // Scout's L bones are on positive X. Unity humanoid left is on negative X.
       int source=i<5?i:i+(i<8 || (i>=11 && i<14)?3:-3);
       var a=animator.GetBoneTransform(human[source]);var b=animator.GetBoneTransform(human[source+1]);
       if(i<2){a=animator.GetBoneTransform(H.Hips);b=animator.GetBoneTransform(H.Chest);}
       if(!a||!b)continue;
       var dir=b.position-a.position; if(i<4 && dir.y<.001f)continue;
       bones[i].rotation=Quaternion.FromToRotation(bones[i+1].position-bones[i].position,player.transform.TransformDirection(dir))*bones[i].rotation;
      }
      foreach(int i in new[]{13,16})bones[i].rotation=world[i];
      if(k>=0){for(int j=0;j<17;j++)track.keys[k*17+j]=bones[j].localRotation;continue;}
      if(mode=="Idle"||mode=="Walk"||mode=="Crouch")samples.Add(new ScoutPose.Sample{label=pack+" "+mode,rotations=bones.Select(t=>t.localRotation).ToArray()});
      Debug.Log("POSE sample "+clip.name+" thigh="+bones[11].localRotation);
      }
      if(count>0)tracks.Add(track);
     }finally{graph.Destroy();for(int i=0;i<bones.Length;i++)bones[i].localRotation=saved[i];}
    }
   }finally{Object.DestroyImmediate(go);}
  }
  foreach(var file in new[]{"Low Crawl","Crawling Backwards","Getting Up"})tracks.Add(CrawlBake.Bake(file,bones));
  locomotion.tracks=tracks.ToArray();
  pose.samples=samples.ToArray();
  TraversalSetup.Fit(player);
 }
}
