using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public static class PhysicsYard {
    static Material Paint(string key,string hex){
        string path="Assets/Yard"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        m=new Material(Shader.Find("Standard"));
        ColorUtility.TryParseHtmlString("#"+hex,out var color);m.color=color;
        m.SetFloat("_Glossiness",.36f);AssetDatabase.CreateAsset(m,path);return m;
    }
    static GameObject Part(Transform root,string name,Vector3 at,Vector3 size,Material color,bool solid=true,PrimitiveType type=PrimitiveType.Cube){
        var g=GameObject.CreatePrimitive(type);
        g.name=name;g.transform.SetParent(root,false);g.transform.localPosition=at;g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=color;
        if(!solid)Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Node(Transform parent,string name,Vector3 p){
        var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=p;return g;
    }
    // Revolve a radius/height profile, assigning bands and radial markings.
    static Mesh Turn(string key,List<Vector2> profile,int sides,System.Func<int,int,int> band,int colors){
        string path="Assets/Yard"+key+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh)return mesh;
        var vertices=new List<Vector3>();
        var tris=new List<int>[colors];
        for(int j=0;j<colors;j++)tris[j]=new List<int>();
        for(int i=0;i<profile.Count;i++){
            var p=profile[i];
            for(int s=0;s<sides;s++){
                float a=s*Mathf.PI*2/sides;
                vertices.Add(new Vector3(p.x*Mathf.Cos(a),p.y,p.x*Mathf.Sin(a)));
                if(i==0)continue;
                int l=(i-1)*sides+s,r=(i-1)*sides+(s+1)%sides;
                var t=tris[band(i,s)];
                if(profile[i-1].x>0)t.AddRange(new[]{l,l+sides,r});
                if(p.x>0)t.AddRange(new[]{r,l+sides,r+sides});
            }
        }
        mesh=new Mesh{name=key};mesh.SetVertices(vertices);mesh.subMeshCount=colors;
        for(int j=0;j<colors;j++)mesh.SetTriangles(tris[j],j);
        mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    public static void Build(){
        if(GameObject.Find("Physics Yard"))return;
        var root=new GameObject("Physics Yard").transform;
        var blue=Paint("Blue","21486A");var red=Paint("Red","F05433");var cream=Paint("Ivory","FFF2C5");
        var mint=Paint("Mint","21BFA7");var yellow=Paint("Yellow","FFBC26");
        var basePoint=new Vector3(11,.82f,-4);
        var board=Node(root,"Seesaw",basePoint);
        Part(board.transform,"Beam",Vector3.zero,new Vector3(6,.16f,1.06f),blue);
        foreach(int sign in new[]{-1,1}){
            var color=sign<0?red:mint;
            Part(board.transform,"Tread",new Vector3(sign*2.24f,.096f,0),new Vector3(1.49f,.04f,1.04f),color);
            for(int i=0;i<3;i++)Part(board.transform,"Stripe",new Vector3(sign*(2.64f+i*.1f),.118f,0),new Vector3(.04f,.005f,.82f),cream,false);
            Part(root,"Axle stand",basePoint+new Vector3(0,-.4f,sign*.65f),new Vector3(.55f,.84f,.17f),blue);
            Part(root,"Foot",basePoint+new Vector3(0,-.76f,sign*.65f),new Vector3(1.35f,.12f,.36f),yellow);
        }
        var axle=Part(root,"Axle",basePoint,new Vector3(.32f,.82f,.32f),yellow,false,PrimitiveType.Cylinder);
        axle.transform.localRotation=Quaternion.Euler(90,0,0);
        var beam=board.AddComponent<Rigidbody>();beam.mass=26;beam.angularDrag=.9f;beam.solverIterations=20;
        var joint=board.AddComponent<HingeJoint>();joint.axis=Vector3.forward;
        joint.autoConfigureConnectedAnchor=false;joint.connectedAnchor=basePoint;
        joint.limits=new JointLimits{min=-13.7f,max=13.7f,contactDistance=.25f};joint.useLimits=true;

        var ball=Node(root,"Yoga Ball",new Vector3(14,1.02f,-10));
        var shape=ball.AddComponent<SphereCollider>();shape.radius=1;
        const string rubberPath="Assets/YardRubber.physicMaterial";
        var rubber=AssetDatabase.LoadAssetAtPath<PhysicMaterial>(rubberPath);
        if(!rubber){
            rubber=new PhysicMaterial("Rubber"){dynamicFriction=.66f,staticFriction=.8f,bounciness=.64f,bounceCombine=PhysicMaterialCombine.Maximum};
            AssetDatabase.CreateAsset(rubber,rubberPath);
        }
        shape.sharedMaterial=rubber;
        var skin=Node(ball.transform,"Ribbed shell",Vector3.zero);
        var profile=new List<Vector2>();
        for(int i=0;i<=96;i++){
            float a=Mathf.PI*i/96;
            profile.Add(new Vector2(i==0||i==96?0:Mathf.Sin(a)*(i%4==0?.994f:1),-Mathf.Cos(a)));
        }
        skin.AddComponent<MeshFilter>().sharedMesh=Turn("Shell",profile,80,(i,s)=>i==46||i==51?1:i>46&&i<51?2:s%40<2?1:0,3);
        skin.AddComponent<MeshRenderer>().sharedMaterials=new[]{mint,cream,blue};
        skin.transform.localRotation=Quaternion.Euler(12,0,28);
        var air=ball.AddComponent<Rigidbody>();air.mass=3;air.angularDrag=.32f;air.drag=.08f;
        air.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;air.interpolation=RigidbodyInterpolation.Interpolate;

        var top=Node(root,"Giant Top",new Vector3(3,.015f,-14));
        var bodyProfile=new List<Vector2>{new Vector2(0,0),new Vector2(.075f,0),new Vector2(.11f,.16f),new Vector2(.9f,.79f),new Vector2(.98f,.89f),new Vector2(.98f,1.02f),new Vector2(.9f,1.12f),new Vector2(.45f,1.27f),new Vector2(.18f,1.31f),new Vector2(0,1.31f)};
        top.AddComponent<MeshFilter>().sharedMesh=Turn("Spinner",bodyProfile,72,(i,s)=>i<3?0:i==5?1:i==4||i==6?2:s%18<4?3:0,4);
        top.AddComponent<MeshRenderer>().sharedMaterials=new[]{red,blue,yellow,cream};
        var hull=top.AddComponent<MeshCollider>();hull.sharedMesh=Turn("Hull",bodyProfile,14,(i,s)=>0,1);hull.convex=true;
        Part(top.transform,"Spindle",new Vector3(0,1.53f,0),new Vector3(.26f,.25f,.26f),blue,true,PrimitiveType.Cylinder);
        Part(top.transform,"Crown",new Vector3(0,1.78f,0),new Vector3(.41f,.065f,.41f),yellow,false,PrimitiveType.Cylinder);
        var rotor=top.AddComponent<Rigidbody>();rotor.mass=12;rotor.angularDrag=.09f;
        rotor.interpolation=RigidbodyInterpolation.Interpolate;rotor.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        top.AddComponent<SpinStarter>();
    }
}
