Shader "Einab Man/2D/Windsock Wind"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FlutterAmount ("Tail Travel (Sprite Pixels)", Range(0, 8)) = 5.5
        _FlutterRate ("Flutters Per Second", Range(0, 4)) = 1.4
        _Attachment ("Fabric Attachment", Range(0, 1)) = 0.36
        [MaterialToggle] PixelSnap ("Pixel Snap", Float) = 0
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "False"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment WindsockFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            float4 _MainTex_TexelSize;
            float _FlutterAmount;
            float _FlutterRate;
            float _Attachment;

            fixed4 WindsockFrag(v2f input) : SV_Target
            {
                // The pole and the mouth of the sock lie before the attachment.
                float cloth = saturate((input.texcoord.x - _Attachment) / max(0.001, 1.0 - _Attachment));
                float phase = _Time.y * _FlutterRate * 6.2831853;
                float gust = 0.72 + 0.28 * sin(_Time.y * 1.15);
                float wave = sin(phase - cloth * 6.6) + 0.24 * sin(phase * 1.63 - cloth * 12.9);

                float2 uv = input.texcoord;
                float pixels = floor(wave * cloth * cloth * gust * _FlutterAmount + 0.5);
                uv.y -= pixels * _MainTex_TexelSize.y;

                fixed4 color = SampleSpriteTexture(uv) * input.color;
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }

    Fallback "Sprites/Default"
}
