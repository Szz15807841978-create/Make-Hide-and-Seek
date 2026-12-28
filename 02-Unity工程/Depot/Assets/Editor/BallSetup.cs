using UnityEngine;
using UnityEditor;
public static class BallSetup {
    static PhysicMaterial Rubber(int value){
        var path="Assets/SurfaceLab/Ball"+value+".physicMaterial";
        var m=AssetDatabase.LoadAssetAtPath<PhysicMaterial>(path);
        if(m)return m;
        m=new PhysicMaterial("Ball"+value){bounciness=value*.01f,bounceCombine=PhysicMaterialCombine.Maximum,
            staticFriction=.6f,dynamicFriction=.6f,frictionCombine=PhysicMaterialCombine.Multiply};
        AssetDatabase.CreateAsset(m,path);return m;
    }
    public static void Build(){
        if(Object.FindObjectOfType<BallDrop>())return;
        var original=GameObject.Find("Kick sample").GetComponent<Rigidbody>();
        original.GetComponent<SphereCollider>().sharedMaterial=Rubber(72);
        var rack=new GameObject("Ball comparison").AddComponent<BallDrop>();
        rack.transform.position=new Vector3(-3.5f,0,-9.6f);
        rack.balls=new Rigidbody[5];
        int[] values={2,22,45,72,90};
        string[] colors={"364663","3789EF","20B995","FFBA12","EA394D"};
        for(int i=0;i<5;i++){
            var rb=Object.Instantiate(original,rack.transform);
            rack.balls[i]=rb;rb.name="Ball "+values[i];
            rb.transform.localPosition=new Vector3((i-2)*1.35f,.215f,0);
            rb.GetComponent<SphereCollider>().sharedMaterial=Rubber(values[i]);
            string path="Assets/SurfaceLab/Ball"+values[i]+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){
                m=new Material(Shader.Find("Standard"));
                ColorUtility.TryParseHtmlString("#"+colors[i],out var tint);m.color=tint;
                AssetDatabase.CreateAsset(m,path);
            }
            rb.GetComponent<Renderer>().sharedMaterial=m;
            var text=new GameObject("Restitution").AddComponent<TextMesh>();
            text.transform.SetParent(rack.transform,false);
            text.transform.localPosition=new Vector3(rb.transform.localPosition.x,.008f,.56f);
            text.transform.localRotation=Quaternion.Euler(90,180,0);
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<Renderer>().sharedMaterial=text.font.material;
            text.anchor=TextAnchor.MiddleCenter;text.fontSize=64;text.characterSize=.042f;
            text.text=(values[i]*.01f).ToString("0.00");
        }
    }
    public static void Test(){
        var lab=Object.FindObjectOfType<BallDrop>();
        if(!lab.Drop())throw new System.Exception("Ball drop blocked");
        var original=GameObject.Find("Kick sample").GetComponent<Rigidbody>();
        original.position=new Vector3(-8,2.21f,-9.6f);original.velocity=original.angularVelocity=Vector3.zero;
        float[] peaks=new float[6];
        for(int j=0;j<72;j++){
            Physics.Simulate(.02f);
            if(j<33)continue;
            for(int i=0;i<6;i++)peaks[i]=Mathf.Max(peaks[i],(i==5?original:lab.balls[i]).position.y-.21f);
        }
        Debug.Log("BALL DROP "+string.Join(", ",peaks));
        for(int i=1;i<5;i++)if(peaks[i]<=peaks[i-1])throw new System.Exception("Ball rebound order");
        if(peaks[5]<.75f||Mathf.Abs(peaks[5]-peaks[3])>.06f)throw new System.Exception("Yellow rebound");
    }
}
