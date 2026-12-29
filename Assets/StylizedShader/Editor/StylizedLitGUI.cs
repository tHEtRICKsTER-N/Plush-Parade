using UnityEditor;
using UnityEngine;

namespace StylizedShader.EditorTools
{
    /// <summary>
    /// Material inspector for "Stylized/Stylized Lit".
    /// Draws the default property list, then turns the outline pass on or off
    /// so a material without an outline costs no extra draw call.
    /// </summary>
    public class StylizedLitGUI : ShaderGUI
    {
        /// <summary>Shader float property name toggling the inverted-hull outline pass.</summary>
        const string OutlineProperty = "_Outline";

        /// <summary>LightMode pass name enabled only when <see cref="OutlineProperty"/> is active.</summary>
        const string OutlinePassLightMode = "SRPDefaultUnlit";

        /// <summary>Draws default material properties, shows palette import tips, and syncs the outline pass on all selected materials.</summary>
        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            base.OnGUI(materialEditor, properties);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Palette textures: set Filter Mode to Point (or Bilinear), and turn off Generate Mip Maps " +
                "if colours bleed between swatches at a distance.\n" +
                "Outline adds one extra draw per object. Leave it off where you don't need it.",
                MessageType.Info);

            // Keep the outline shader pass synchronized across multi-material selections.
            foreach (Object target in materialEditor.targets)
            {
                if (target is Material material)
                    ApplyOutlinePass(material);
            }
        }

        /// <summary>Re-syncs the outline shader pass whenever Unity validates the material.</summary>
        public override void ValidateMaterial(Material material)
        {
            base.ValidateMaterial(material);
            ApplyOutlinePass(material);
        }

        /// <summary>Applies the outline shader pass state immediately after switching a material to this shader.</summary>
        public override void AssignNewShaderToMaterial(Material material, Shader oldShader, Shader newShader)
        {
            base.AssignNewShaderToMaterial(material, oldShader, newShader);
            ApplyOutlinePass(material);
        }

        /// <summary>Enables or disables the <c>SRPDefaultUnlit</c> outline pass to match the material's <c>_Outline</c> float toggle.</summary>
        public static void ApplyOutlinePass(Material material)
        {
            if (material == null || !material.HasProperty(OutlineProperty))
                return;

            bool enabled = material.GetFloat(OutlineProperty) > 0.5f;
            if (material.GetShaderPassEnabled(OutlinePassLightMode) != enabled)
            {
                material.SetShaderPassEnabled(OutlinePassLightMode, enabled);
                EditorUtility.SetDirty(material);
            }
        }
    }
}
