float4x4 World;
float4x4 LightView;
float4x4 LightProjection;
float4x4 Bones[64];

struct VertexInput
{
    float3 Position : POSITION0;
    float4 BlendIndices : BLENDINDICES0;
    float4 BlendWeights : BLENDWEIGHT0;
};

struct VertexOutput
{
    float4 Position : POSITION0;
    float4 LightSpacePosition : TEXCOORD0;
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
    float4 lightViewPosition = mul(worldPosition, LightView);

    output.Position = mul(lightViewPosition, LightProjection);
    output.LightSpacePosition = output.Position;

    return output;
}

float4 PSMain(VertexOutput input) : COLOR0
{
    float depth = input.LightSpacePosition.z / input.LightSpacePosition.w;
    return float4(depth, depth, depth, 1.0);
}

technique ShadowDepth
{
    pass P0
    {
        VertexShader = compile vs_3_0 VSMain();
        PixelShader = compile ps_3_0 PSMain();
    }
}
