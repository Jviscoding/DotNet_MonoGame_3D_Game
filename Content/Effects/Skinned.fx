
float4x4 World;
float4x4 View;
float4x4 Projection;

float4x4 Bones[64];

float4 MaterialColor;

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

    float4 worldPosition = mul(skinnedPosition, World);
    float4 viewPosition = mul(worldPosition, View);

    output.Position = mul(viewPosition, Projection);
    output.Color = input.Color * MaterialColor;

    return output;
}

float4 PSMain(VertexOutput input) : COLOR0
{
    return input.Color;
}

technique SkinnedModel
{
    pass P0
    {
        VertexShader = compile vs_3_0 VSMain();
        PixelShader = compile ps_3_0 PSMain();
    }
}
