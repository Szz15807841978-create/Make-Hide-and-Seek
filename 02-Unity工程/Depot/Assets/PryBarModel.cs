using UnityEngine;
using System.Collections.Generic;

// Two meshes, both visual only. Physics uses the three contacts resolved by
// ScoutPryBar, so the tool cannot intercept its own aim ray or push the player.
sealed class PryBarModel {
    readonly GameObject root;
    readonly Transform handle,blade;
    readonly Material[] finish;
    readonly Mesh shaftMesh,tipMesh;
    readonly List<Vector3> vertices=new List<Vector3>();
    readonly List<int>[] tris={new List<int>(),new List<int>(),new List<int>(),new List<int>()};
    public PryBarModel(){
        root=new GameObject("Pry bar | contact model");
        root.hideFlags=HideFlags.DontSave;
        var shader=Shader.Find("Standard")??Shader.Find("Unlit/Color");
        Material Coat(Color color,float metal,float gloss){
            var m=new Material(shader){color=color,hideFlags=HideFlags.DontSave};
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",gloss);
            return m;
        }
        finish=new[]{
            Coat(new Color(.72f,.095f,.045f),.35f,.42f),
            Coat(new Color(.32f,.38f,.42f),.78f,.59f),
            Coat(new Color(.045f,.058f,.067f),.06f,.23f),
            Coat(new Color(.97f,.58f,.08f),.25f,.4f)};
        // Local +Z runs along the octagonal shaft. The back end curves over
        // into a flattened fork, with two small unpainted claws.
        RingPair(1,-.014f,.025f,.024f,.024f,.024f,.024f);
        RingPair(0,.025f,.63f,.018f,.018f,.015f,.015f);
        RingPair(3,.595f,.615f,.019f,.019f,.019f,.019f);
        RingPair(2,.615f,.841f,.022f,.022f,.022f,.022f);
        for(int i=0;i<8;i++)RingPair(2,.63f+i*.025f,.637f+i*.025f,.024f,.024f,.024f,.024f);
        RingPair(3,.84f,.854f,.023f,.023f,.023f,.023f);
        RingPair(0,.854f,.89f,.017f,.017f,.018f,.018f,0,0,-.013f);
        RingPair(0,.89f,.912f,.018f,.018f,.024f,.013f,0,-.013f,-.045f);
        for(int s=-1;s<=1;s+=2)
            RingPair(1,.912f,.927f,.011f,.012f,.009f,.003f,.013f*s,-.045f,-.086f);
        shaftMesh=Build("Painted shaft");handle=Part(shaftMesh);
        RingPair(1,0,.30f,.026f,.022f,.023f,.015f);
        RingPair(1,.30f,1,.023f,.015f,.028f,.002f);
        tipMesh=Build("Tapered toe");blade=Part(tipMesh);
    }
    Transform Part(Mesh m){
        var part=new GameObject(m.name);
        part.transform.SetParent(root.transform,false);
        part.AddComponent<MeshFilter>().sharedMesh=m;
        part.AddComponent<MeshRenderer>().sharedMaterials=finish;
        return part.transform;
    }
    void RingPair(int material,float z0,float z1,float w0,float h0,float w1,float h1,float x=0,float y0=0,float y1=0){
        int first=vertices.Count;
        var indices=tris[material];
        for(int ring=0;ring<2;ring++)for(int j=0;j<8;j++){
            float a=(j+.5f)*Mathf.PI/4;
            vertices.Add(new Vector3(x+Mathf.Cos(a)*(ring==0?w0:w1),
                (ring==0?y0:y1)+Mathf.Sin(a)*(ring==0?h0:h1),ring==0?z0:z1));
        }
        for(int j=0;j<8;j++){
            int a=first+j,b=first+(j+1)%8;
            indices.AddRange(new[]{a,b,a+8,b,b+8,a+8});
            if(j>0&&j<7)indices.AddRange(new[]{first,b,a,first+8,a+8,b+8});
        }
    }
    Mesh Build(string name){
        var m=new Mesh{name=name,hideFlags=HideFlags.DontSave};
        m.SetVertices(vertices);m.subMeshCount=finish.Length;
        for(int i=0;i<tris.Length;i++){m.SetTriangles(tris[i],i);tris[i].Clear();}
        m.RecalculateNormals();m.RecalculateBounds();vertices.Clear();
        return m;
    }
    public void ShowHeld(Vector3 grip,Vector3 forward,Vector3 up){
        // The hand sits in the middle of the black wrap. Keep the toe folded
        // down and the fork behind the wrist while the tool is being carried.
        var heel=grip+(forward*.8f+up*.6f)*.72f;
        Place(heel,heel+(forward*.91f-up*.415f)*.16f,grip);
    }
    public void Show(Vector3 basePoint,Vector3 tip,Vector3 hand){
        Place(basePoint+Vector3.up*.028f,tip+Vector3.up*.003f,hand);
    }
    void Place(Vector3 heel,Vector3 end,Vector3 hand){
        root.SetActive(true);
        handle.SetPositionAndRotation(heel,Quaternion.LookRotation(hand-heel,Vector3.up));
        blade.SetPositionAndRotation(heel,Quaternion.LookRotation(end-heel,Vector3.up));
        blade.localScale=new Vector3(1,1,Vector3.Distance(heel,end));
    }
    public void Hide(){if(root)root.SetActive(false);}
    public void Dispose(){
        Object.Destroy(root);Object.Destroy(shaftMesh);Object.Destroy(tipMesh);
        foreach(var m in finish)Object.Destroy(m);
    }
}
