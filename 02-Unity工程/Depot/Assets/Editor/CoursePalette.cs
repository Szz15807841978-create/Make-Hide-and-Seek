using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class CoursePalette {
    static Material Surface(string key,string hex,bool isPlatform=false){
        string path="Assets/"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader=Shader.Find("Depot/CourseSurface");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new System.Exception("Course shader failed");
        if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        m.color=color;m.SetFloat("_Platform",isPlatform?1:0);
        EditorUtility.SetDirty(m);
        return m;
    }
    public static void Apply(){
        var floor=Surface("CourseFloor","82939F");
        var wall=Surface("CourseWall","51687A");
        var platform=Surface("CoursePlatform","35536A",true);
        foreach(var r in Object.FindObjectsOfType<MeshRenderer>()){
            if(r.name=="Concrete"&&!r.transform.parent)r.sharedMaterial=r.transform.position.y<0?floor:wall;
            else if(r.transform.parent&&r.transform.parent.name=="Traversal Course")r.sharedMaterial=platform;
        }
        AssetDatabase.SaveAssets();
    }
    public static void Preview(){
        var scene=EditorSceneManager.OpenScene("Assets/Depot.unity");
        Apply();
        var cam=Camera.main;
        var rt=RenderTexture.GetTemporary(960,540,24);
        cam.targetTexture=rt;cam.aspect=16f/9;
        cam.transform.position=new Vector3(4,3.4f,-5);
        cam.transform.LookAt(new Vector3(-.5f,1,3));
        cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();
        System.IO.File.WriteAllBytes("Logs/CoursePreview.png",tex.EncodeToPNG());
        RenderTexture.active=null;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
        EditorSceneManager.OpenScene("Assets/Depot.unity",OpenSceneMode.Single);
        Apply();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
}
