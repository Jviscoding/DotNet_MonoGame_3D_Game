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

float3 LightDirection; // Points FROM surface TO light
float3 LightColor;

float3 AmbientColor;

float4x4 LightView;
float4x4 LightProjection;

texture ShadowMapTexture;

float ShadowBias = 0.005;
float NormalBias = 0.05;              // Adjust between 0.02 and 0.15 depending on model scale
float ShadowTexelSize = 1.0 / 2048.0; // Match your _shadowMap resolution
float ShadowSoftness = 1.5;           // Increase to 2.0 or 2.5 for softer edges

sampler ShadowMapSampler = sampler_state
{
    Texture = <ShadowMapTexture>;
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = None;
    AddressU = Clamp;
    AddressV = Clamp;
};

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
    float3 Normal : NORMAL0;
    float2 TexCoord : TEXCOORD0;
    float4 BlendIndices : BLENDINDICES0;
    float4 BlendWeights : BLENDWEIGHT0;
};

struct VertexOutput
{
    float4 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
    float3 Normal : TEXCOORD1;
    float4 LightSpacePosition : TEXCOORD2;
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
    output.TexCoord = input.TexCoord;

    float3 worldNormal = normalize(mul(skinnedNormal, (float3x3)World));
    output.Normal = worldNormal;

    // Push shadow sample point slightly outward along the surface normal
    // Scale by (1 - dot(N, L)) so grazing angles get more offset
    float3 lightDir = normalize(LightDirection);
    float slopeFactor = saturate(1.0 - dot(worldNormal, lightDir));
    float4 biasedWorldPos = float4(worldPosition.xyz + worldNormal * (NormalBias * slopeFactor), 1.0);

    float4 lightPosition = mul(biasedWorldPos, LightView);
    output.LightSpacePosition = mul(lightPosition, LightProjection);

    return output;
}

float CalculateShadow(float4 lightSpacePosition, float3 normal, float3 lightDir)
{
    float3 projectedPosition = lightSpacePosition.xyz / lightSpacePosition.w;

    float2 shadowUV;
    shadowUV.x = projectedPosition.x * 0.5 + 0.5;
    shadowUV.y = 0.5 - projectedPosition.y * 0.5;

    if (shadowUV.x < 0.0 || shadowUV.x > 1.0 ||
        shadowUV.y < 0.0 || shadowUV.y > 1.0 ||
        projectedPosition.z < 0.0 || projectedPosition.z > 1.0)
    {
        return 1.0;
    }

    float currentDepth = projectedPosition.z;
    float bias = max(ShadowBias * (1.0 - dot(normal, lightDir)), 0.001);

    float shadowSum = 0.0;
    float2 texelStep = ShadowTexelSize * ShadowSoftness;

    // 5x5 PCF grid (25 samples) for smooth shadow edges
    for (int x = -2; x <= 2; x++)
    {
        for (int y = -2; y <= 2; y++)
        {
            float2 offset = float2(x, y) * texelStep;
            float storedDepth = tex2D(ShadowMapSampler, shadowUV + offset).r;
            shadowSum += (currentDepth - bias > storedDepth) ? 0.0 : 1.0;
        }
    }

    return shadowSum / 25.0;
}

float4 PSMain(VertexOutput input) : COLOR0
{
    float4 textureColor = tex2D(BaseColorSampler, input.TexCoord);
    float3 emissiveColor = tex2D(EmissiveSampler, input.TexCoord).rgb * EmissiveFactor;

    float3 normal = normalize(input.Normal);
    float3 lightDirection = normalize(LightDirection);

    float ndotl = dot(normal, lightDirection);
    float diffuseStrength = max(ndotl, 0.0);

    // Only apply shadow map where the surface actually faces the light
    float shadow = (ndotl > 0.02)
        ? CalculateShadow(input.LightSpacePosition, normal, lightDirection)
        : 1.0;

    // Smoothly fade shadow edge right at the terminator (ndotl between 0.02 and 0.15)
    shadow = lerp(1.0, shadow, smoothstep(0.02, 0.15, ndotl));

    float3 diffuse = LightColor * diffuseStrength * shadow;
    float3 ambient = AmbientColor;
    float3 baseColor = textureColor.rgb * MaterialColor.rgb;

    float3 finalColor = baseColor * (ambient + diffuse) + emissiveColor;

    return float4(finalColor, textureColor.a * MaterialColor.a);
}

technique SkinnedModel
{
    pass P0
    {
        VertexShader = compile vs_3_0 VSMain();
        PixelShader = compile ps_3_0 PSMain();
    }
}
