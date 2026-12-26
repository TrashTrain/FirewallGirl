Shader "FirewallGirl/VividSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Saturation ("Saturation", Range(1, 3)) = 1.7
    }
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
            half _Saturation;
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
                // 눈에 보이는 밝기를 유지하려고 감마 공간에서 채도를 올린다.
                half3 seen = LinearToGammaSpace(c.rgb);
                half gray = dot(seen, half3(.299, .587, .114));
                c.rgb = GammaToLinearSpace(saturate(lerp(gray.xxx, seen, _Saturation)));
                return c * i.color;
            }
            ENDCG
        }
    }
}
