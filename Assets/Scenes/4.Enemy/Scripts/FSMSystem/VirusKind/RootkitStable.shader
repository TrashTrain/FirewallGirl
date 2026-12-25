Shader "FirewallGirl/StableCPU"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Vertex { float4 pos : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Fragment { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            Fragment vert(Vertex input)
            {
                Fragment o;
                o.pos = UnityObjectToClipPos(input.pos);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }
            fixed4 frag(Fragment i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                c.rgb = fixed3(c.b * .75, c.g * .75 + c.r * .3, max(c.r, c.b));
                return c * i.color;
            }
            ENDCG
        }
    }
}
