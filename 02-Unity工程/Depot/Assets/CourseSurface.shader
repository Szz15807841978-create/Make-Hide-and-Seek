Shader "Depot/CourseSurface" {
 Properties {
   _Color ("Base", Color) = (.3,.4,.5,1)
   _Platform ("Platform", Float) = 0
 }
 SubShader {
  Tags { "RenderType"="Opaque" "DisableBatching"="True" }
  CGPROGRAM
  #pragma surface surf Lambert addshadow
  #pragma target 3.0
  fixed4 _Color;
  float _Platform;
  struct Input {float3 worldPos; float3 worldNormal;};
  void surf(Input i,inout SurfaceOutput o) {
    float3 n=abs(i.worldNormal);
    float2 p=n.y>.5?i.worldPos.xz:(n.x>.5?i.worldPos.zy:i.worldPos.xy);
    float2 aa=max(fwidth(p),.0001);
    float2 d=abs(frac(p+.5)-.5);
    float2 lines=1-smoothstep(.005,.005+aa,d);
    float grid=max(lines.x,lines.y)*saturate(1-6*max(aa.x,aa.y));
    float3 base=_Color.rgb;
    if(_Platform>.5) {
      float3 local=mul(unity_WorldToObject,float4(i.worldPos,1)).xyz;
      float3 edge=(.5-local*float3(sign(local.x),1,sign(local.z)))*
        float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
      float dist=i.worldNormal.y>.5?min(edge.x,edge.z):edge.y;
      float band=1-smoothstep(.036,.036+max(.002,fwidth(dist)),dist);
      base=lerp(base,float3(.48,.62,.65),saturate(i.worldNormal.y));
      base=lerp(base,float3(.98,.66,.21),band);
      grid*=1-band;
    }
    o.Albedo=base*(1-.22*grid);
  }
  ENDCG
 }
 Fallback "Diffuse"
}
