
using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace MyFirstGame.Graphics.Lighting {
    public static class GlbLightInspector {
        public static DirectionalLightData LoadDirectionalLight(string path) {
            ModelRoot model = ModelRoot.Load(path);

            foreach (var node in model.LogicalNodes) {
                PropertyInfo lightProperty = node.GetType()
                    .GetProperty("PunctualLight");

                object light = lightProperty?.GetValue(node);

                if (light == null)
                    continue;

                // Only process directional lights for now.
                var lightType = light.GetType();

                var typeProperty = lightType.GetProperty("LightType");
                var type = typeProperty?.GetValue(light)?.ToString();

                if (type != "Directional")
                    continue;

                // Extract the light's world direction.
                Matrix worldMatrix = ToMonoGameMatrix(node.WorldMatrix);

                Vector3 localDirection = new Vector3(0, 0, -1);

                Vector3 worldDirection = Vector3.Normalize(
                    Vector3.TransformNormal(localDirection, worldMatrix)
                );

                var sourceColor = (System.Numerics.Vector3)lightType
                .GetProperty("Color")
                .GetValue(light);

                Vector3 color = new Vector3(
                sourceColor.X,
                sourceColor.Y,
                sourceColor.Z
                );
                float intensity = Convert.ToSingle(
                    lightType.GetProperty("Intensity").GetValue(light)
                );

                return new DirectionalLightData {
                    Direction = -worldDirection,
                    Color = color,
                    Intensity = intensity
                };
            }

            return null;
        }

        private static Matrix ToMonoGameMatrix(
            System.Numerics.Matrix4x4 source) {
            return new Matrix(
                source.M11, source.M12, source.M13, source.M14,
                source.M21, source.M22, source.M23, source.M24,
                source.M31, source.M32, source.M33, source.M34,
                source.M41, source.M42, source.M43, source.M44
            );
        }
    }
}
