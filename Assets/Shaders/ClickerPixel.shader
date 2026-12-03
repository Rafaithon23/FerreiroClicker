Shader "UI/ClickerPixel"
{
 Properties {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  _Color("Tint",Color)=(1,1,1,1)
  [HideInInspector] _Palette0("Palette 0",Vector)=(0,0,0,1)
  [HideInInspector] _Palette1("Palette 1",Vector)=(0,0,0,1)
  [HideInInspector] _Palette2("Palette 2",Vector)=(0,0,0,1)
  [HideInInspector] _Palette3("Palette 3",Vector)=(0,0,0,1)
  [HideInInspector] _Palette4("Palette 4",Vector)=(0,0,0,1)
  [HideInInspector] _Palette5("Palette 5",Vector)=(0,0,0,1)
  [HideInInspector] _Palette6("Palette 6",Vector)=(0,0,0,1)
  [HideInInspector] _Palette7("Palette 7",Vector)=(0,0,0,1)
  [HideInInspector] _Palette8("Palette 8",Vector)=(0,0,0,1)
  [HideInInspector] _Palette9("Palette 9",Vector)=(0,0,0,1)
  [HideInInspector] _Palette10("Palette 10",Vector)=(0,0,0,1)
  [HideInInspector] _Palette11("Palette 11",Vector)=(0,0,0,1)
  [HideInInspector] _Palette12("Palette 12",Vector)=(0,0,0,1)
  [HideInInspector] _Palette13("Palette 13",Vector)=(0,0,0,1)
  [HideInInspector] _Palette14("Palette 14",Vector)=(0,0,0,1)
  [HideInInspector] _Palette15("Palette 15",Vector)=(0,0,0,1)
  _PixelResolution("Pixel grid",Vector)=(64,80,0,0)
  _StencilComp("Stencil comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil operation",Float)=0
  _StencilWriteMask("Stencil write mask",Float)=255
  _StencilReadMask("Stencil read mask",Float)=255
  _ColorMask("Color mask",Float)=15
  [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Alpha clip",Float)=0
 }
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
  Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 world:TEXCOORD1;};
   sampler2D _MainTex;float4 _Color,_ClipRect,_PixelResolution;
   float4 _Palette0,_Palette1,_Palette2,_Palette3,_Palette4,_Palette5,_Palette6,_Palette7;
   float4 _Palette8,_Palette9,_Palette10,_Palette11,_Palette12,_Palette13,_Palette14,_Palette15;
   v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color*_Color;o.uv=v.uv;return o;}
   void choose(float3 s,float4 p,inout float best,inout float3 result){float d=dot(s-p.rgb,s-p.rgb);if(d<best){best=d;result=p.rgb;}}
   float4 frag(v2f i):SV_Target {
    float2 size=max(1,_PixelResolution.xy);float2 uv=(floor(saturate(i.uv)*size)+.5)/size;
    float4 s=tex2D(_MainTex,uv);clip(s.a-.5);float best=1e5;float3 c=0;
    choose(s.rgb,_Palette0,best,c);choose(s.rgb,_Palette1,best,c);choose(s.rgb,_Palette2,best,c);choose(s.rgb,_Palette3,best,c);
    choose(s.rgb,_Palette4,best,c);choose(s.rgb,_Palette5,best,c);choose(s.rgb,_Palette6,best,c);choose(s.rgb,_Palette7,best,c);
    choose(s.rgb,_Palette8,best,c);choose(s.rgb,_Palette9,best,c);choose(s.rgb,_Palette10,best,c);choose(s.rgb,_Palette11,best,c);
    choose(s.rgb,_Palette12,best,c);choose(s.rgb,_Palette13,best,c);choose(s.rgb,_Palette14,best,c);choose(s.rgb,_Palette15,best,c);
    float alpha=i.color.a;
    #ifdef UNITY_UI_CLIP_RECT
    alpha*=UnityGet2DClipping(i.world.xy,_ClipRect);
    #endif
    return float4(c*i.color.rgb,alpha);
   }
   ENDCG
  }
 }
}

