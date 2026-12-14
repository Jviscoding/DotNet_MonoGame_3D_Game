
float4x4 World;
float4x4 View;
float4x4 Projection;

float4x4 Bones[64];

float4 MaterialColor;
texture BaseColorTexture;

float MetallicFactor;
float RoughnessFactor;

float3 EmissiveFactor;
texture EmissiveTexture;

float3 LightDirection;
float3 LightColor;

float3 AmbientColor;

sampler EmissiveSampler = sampler_state
{
    Texture = <EmissiveTexture>;

    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;

    AddressU = Wrap;
    AddressV = Wrap;
};

sampler BaseColorSampler = sampler_state
{
    Texture = <BaseColorTexture>;

    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;

    AddressU = Wrap;
    AddressV = Wrap;
};

struct VertexInput
{
    float3 Position : POSITION0;
    float4 Color : COLOR0;
    float3 Normal : NORMAL0;
    float2 TexCoord : TEXCOORD0;

    float4 BlendIndices : BLENDINDICES0;
    float4 BlendWeights : BLENDWEIGHT0;
};

struct VertexOutput
{
    float4 Position : POSITION0;
    float4 Color : COLOR0;
    float2 TexCoord : TEXCOORD0;
    float3 Normal : TEXCOORD1;
};

VertexOutput VSMain(VertexInput input)
{
    VertexOutput output;

    float4 position = float4(input.Position, 1.0);

    float4 skinnedPosition =
        mul(position, Bones[(int)input.BlendIndices.x]) * input.BlendWeights.x +
        mul(position, Bones[(int)input.BlendIndices.y]) * input.BlendWeights.y +
        mul(position, Bones[(int)input.BlendIndices.z]) * input.BlendWeights.z +
        mul(position, Bones[(int)input.BlendIndices.w]) * input.BlendWeights.w;

    float3 skinnedNormal =
        mul(input.Normal, (float3x3)Bones[(int)input.BlendIndices.x]) * input.BlendWeights.x +
        mul(input.Normal, (float3x3)Bones[(int)input.BlendIndices.y]) * input.BlendWeights.y +
        mul(input.Normal, (float3x3)Bones[(int)input.BlendIndices.z]) * input.BlendWeights.z +
        mul(input.Normal, (float3x3)Bones[(int)input.BlendIndices.w]) * input.BlendWeights.w;

    float4 worldPosition = mul(skinnedPosition, World);
    float4 viewPosition = mul(worldPosition, View);

    output.Position = mul(viewPosition, Projection);

    output.Color = input.Color * MaterialColor;
    output.TexCoord = input.TexCoord;

    float3 worldNormal = mul(skinnedNormal, (float3x3)World);

    output.Normal = normalize(worldNormal);


    return output;
}

float4 PSMain(VertexOutput input) : COLOR0
{
    float4 textureColor = tex2D(
        BaseColorSampler,
        input.TexCoord
    );

    float3 emissiveColor = tex2D(
    EmissiveSampler,
    input.TexCoord
    ).rgb * EmissiveFactor;

    float3 normal = normalize(input.Normal);
    float3 lightDirection = normalize(LightDirection);

    float diffuseStrength = max(
        dot(normal, lightDirection),
        0.0
    );

    float3 diffuse = LightColor * diffuseStrength;

    float3 ambient = AmbientColor;

    float3 baseColor = textureColor.rgb * input.Color.rgb;

    float3 finalColor = baseColor * (ambient + diffuse) + emissiveColor;    return float4(
        finalColor,
        textureColor.a * input.Color.a
    );

}

technique SkinnedModel
{
    pass P0
    {
        VertexShader = compile vs_3_0 VSMain();
        PixelShader = compile ps_3_0 PSMain();
    }
}
