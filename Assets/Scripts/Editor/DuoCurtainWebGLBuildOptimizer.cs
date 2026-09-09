using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DuoCurtain.Editor
{
    public static class DuoCurtainWebGLBuildOptimizer
    {
        [MenuItem("Duo Curtain/WebGL/Apply Release Optimization")]
        public static void ApplyReleaseOptimizationMenu() => ApplyReleaseOptimization();

        public static void ApplyReleaseOptimization()
        {
            SetWebGL("compressionFormat", "Disabled");
            SetWebGL("decompressionFallback", false);
            SetWebGL("dataCaching", true);
            SetWebGL("nameFilesAsHashes", true);
            SetWebGL("threadsSupport", false);
            SetWebGL("initialMemorySize", 256);
            SetWebGL("memorySize", 256);
            SetWebGL("maximumMemorySize", 2048);
            SetWebGL("exceptionSupport", false);
            SetWebGL("wasm2023", true);
            SetWebGL("template", "APPLICATION:DuoCurtain");
            SetWebGL("debugSymbols", false);
            SetWebGL("emscriptenArgs", "-Oz");
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.High);

            var shaders = (GraphicsSettings.alwaysIncludedShaders ?? Array.Empty<Shader>()).Where(shader => shader != null).ToList();
            foreach (var shaderName in new[] { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit" })
            {
                var shader = Shader.Find(shaderName);
                if (shader != null && !shaders.Contains(shader)) shaders.Add(shader);
            }
            GraphicsSettings.alwaysIncludedShaders = shaders.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Duo Curtain WebGL release profile applied: Disabled compression, hashed names, data caching, wasm2023, 256 MB initial / 2048 MB max, threads off, stripping high, -Oz.");
        }

        private static void SetWebGL(string propertyName, object value)
        {
            var webglType = typeof(PlayerSettings).GetNestedType("WebGL", BindingFlags.Public | BindingFlags.NonPublic);
            var property = webglType?.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
            if (property == null || !property.CanWrite) return;
            try
            {
                object converted = value;
                if (property.PropertyType.IsEnum) converted = Enum.Parse(property.PropertyType, value.ToString(), true);
                else if (property.PropertyType != typeof(string)) converted = Convert.ChangeType(value, property.PropertyType);
                property.SetValue(null, converted);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not set PlayerSettings.WebGL.{propertyName}: {exception.Message}");
            }
        }
    }
}
