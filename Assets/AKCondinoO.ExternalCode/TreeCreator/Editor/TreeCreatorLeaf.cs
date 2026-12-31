using System;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.Rendering.BuiltIn;
using UnityEngine;
using UnityEngine.Rendering;
namespace FloodCity
{
 public class TreeCreatorLeaf : ShaderGUI
 {
  protected enum Expandable
  {
   /// <summary>
   /// Use this for surface options foldout.
   /// </summary>
   SurfaceOptions = 1 << 0,
   /// <summary>
   /// Use this for surface input foldout.
   /// </summary>
   SurfaceInputs = 1 << 1,
   /// <summary>
   /// Use this for advanced foldout.
   /// </summary>
   Advanced = 1 << 2,
   /// <summary>
   /// Use this for additional details foldout.
   /// </summary>
   Details = 1 << 3,
  }
  /// <summary>
  /// The surface type for your object.
  /// </summary>
  public enum SurfaceType
  {
   /// <summary>
   /// Use this for opaque surfaces.
   /// </summary>
   Opaque,
   /// <summary>
   /// Use this for transparent surfaces.
   /// </summary>
   Transparent
  }
  /// <summary>
  /// The blend mode for your material.
  /// </summary>
  public enum BlendMode
  {
   /// <summary>
   /// Use this for alpha blend mode.
   /// </summary>
   Alpha,   // Old school alpha-blending mode, fresnel does not affect amount of transparency
   /// <summary>
   /// Use this for premultiply blend mode.
   /// </summary>
   Premultiply, // Physically plausible transparency mode, implemented as alpha pre-multiply
   /// <summary>
   /// Use this for additive blend mode.
   /// </summary>
   Additive,
   /// <summary>
   /// Use this for multiply blend mode.
   /// </summary>
   Multiply
  }
  /// <summary>
  /// Options to select the texture channel where the smoothness value is stored.
  /// </summary>
  public enum SmoothnessSource
  {
   /// <summary>
   /// Use this when smoothness is stored in the alpha channel of the specular map.
   /// </summary>
   SpecularAlpha,
   /// <summary>
   /// Use this when smoothness is stored in the alpha channel of the base map.
   /// </summary>
   BaseAlpha,
  }
  /// <summary>
  /// The face options to render your geometry.
  /// </summary>
  public enum RenderFace
  {
   /// <summary>
   /// Use this to render only front face.
   /// </summary>
   Front = 2,
   /// <summary>
   /// Use this to render only back face.
   /// </summary>
   Back = 1,
   /// <summary>
   /// Use this to render both faces.
   /// </summary>
   Both = 0
  }
  /// <summary>
  /// The options for controlling the render queue.
  /// </summary>
  public enum QueueControl
  {
   /// <summary>
   /// Use this to select automatic behavior.
   /// </summary>
   Auto = 0,
   /// <summary>
   /// Use this for explicitly selecting a render queue.
   /// </summary>
   UserOverride = 1
  }
  /// <summary>
  /// The names for options available in the SurfaceType enum.
  /// </summary>
  public static readonly string[] surfaceTypeNames = Enum.GetNames(typeof(SurfaceType));
  /// <summary>
  /// The text and tooltip for the Surface Type GUI.
  /// </summary>
  public static readonly GUIContent surfaceType = EditorGUIUtility.TrTextContent("Surface Type",
   "Select a surface type for your texture. Choose between Opaque or Transparent.");
  // Foldout states
  private bool mainFoldout = true;
  private bool translucencyFoldout = true;
  private bool advancedFoldout = false;
  MaterialEditor materialEditor;
  MaterialProperty[] props;
  public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] props)
  {
   this.materialEditor = materialEditor;
   this.props = props;
   Material material = materialEditor.target as Material;
   // --- Main Color & Maps ---
   mainFoldout = EditorGUILayout.BeginFoldoutHeaderGroup(mainFoldout, "Main");
   if (mainFoldout)
   {
    DrawProperty("_Color", "Main Color");
    DrawTextureWithTiling("_MainTex", "Base Map (RGB + Alpha)");
    DrawTextureWithTiling("_ShadowTex", "Shadow Texture");
    DrawTextureWithTiling("_BumpSpecMap", "Normal/Spec Map (GA=Normal, R=Spec)");
    DrawTextureWithTiling("_TranslucencyMap", "Translucency/Gloss Map");
    DrawProperty("_Cutoff", "Alpha Cutoff");
   }
   EditorGUILayout.EndFoldoutHeaderGroup();
   // --- Translucency ---
   translucencyFoldout = EditorGUILayout.BeginFoldoutHeaderGroup(translucencyFoldout, "Translucency");
   if (translucencyFoldout)
   {
    DrawProperty("_TranslucencyColor", "Translucency Color");
    DrawProperty("_TranslucencyViewDependency", "View Dependency");
    DrawProperty("_ShadowStrength", "Shadow Strength");
    DrawProperty("_ShadowOffsetScale", "Shadow Offset Scale");
   }
   EditorGUILayout.EndFoldoutHeaderGroup();
   // --- Rendering Options ---
   EditorGUILayout.Space(4);
   EditorGUILayout.LabelField("Rendering", EditorStyles.boldLabel);
   // Use your enums here:
   {
    // SurfaceType enum usage
    MaterialProperty surfaceProp = FindProperty("_Surface", props, false);
    DoPopup(surfaceType, surfaceProp, surfaceTypeNames);
    // RenderFace enum usage for cull mode
    MaterialProperty cullProp = FindProperty("_Cull", props, false);
    if (cullProp != null)
    {
     RenderFace renderFace = (RenderFace)(int)cullProp.floatValue;
     renderFace = (RenderFace)EditorGUILayout.EnumPopup("Cull Mode", renderFace);
     cullProp.floatValue = (float)(int)renderFace;
    }
    DrawProperty("_AlphaClip", "Alpha Clipping");
    DrawProperty("_ReceiveShadows", "Receive Shadows");
    DrawProperty("_QueueOffset", "Queue Offset");
   }
   // --- Advanced / Hidden Properties ---
   advancedFoldout = EditorGUILayout.BeginFoldoutHeaderGroup(advancedFoldout, "Advanced (Hidden)");
   if (advancedFoldout)
   {
    DrawProperty("_SpecColor", "Specular Color");
    DrawProperty("_BlendModePreserveSpecular", "Preserve Specular");
    DrawProperty("_AlphaToMask", "Alpha To Mask");
    DrawProperty("_AddPrecomputedVelocity", "Add Precomputed Velocity");
   }
   SetupMaterialKeywords(material);
   EditorGUILayout.EndFoldoutHeaderGroup();
  }
  public override void AssignNewShaderToMaterial(Material material, Shader oldShader, Shader newShader)
  {
   base.AssignNewShaderToMaterial(material, oldShader, newShader);
   // Set default property values
   material.SetFloat("_Surface", (float)SurfaceType.Opaque);   // Default Opaque
   material.SetFloat("_AlphaClip", 1);                         // Default no alpha clip
   material.SetFloat("_ReceiveShadows", 1);                    // Default receive shadows
   material.SetFloat("_Cull", (float)RenderFace.Both);         // Default back-face culling
   material.SetFloat("_Blend", (float)BlendMode.Alpha);        // Default blend mode
   material.SetColor("_Color", Color.white);                   // Default white
   // Set initial keywords
   SetupMaterialKeywords(material);
  }
  private void SetupMaterialKeywords(Material material)
  {
   // Surface Type
   SurfaceType surface = (SurfaceType)(int)material.GetFloat("_Surface");
   CoreUtils.SetKeyword(material, "_SURFACE_TYPE_TRANSPARENT", surface == SurfaceType.Transparent);
   // Alpha Clip
   bool alphaClip = material.GetFloat("_AlphaClip") > 0.5f;
   CoreUtils.SetKeyword(material, ShaderKeywordStrings._ALPHATEST_ON, alphaClip);
   // Receive Shadows
   bool receiveShadows = material.GetFloat("_ReceiveShadows") > 0.5f;
   CoreUtils.SetKeyword(material, "_RECEIVE_SHADOWS_OFF", !receiveShadows);
   // Normal Map
   Texture normalMap = material.GetTexture("_BumpSpecMap");
   CoreUtils.SetKeyword(material, "_NORMALMAP", normalMap != null);
   // Emission
   CoreUtils.SetKeyword(material, "_EMISSION", true);
   // Specular Map / Gloss
   MaterialProperty specColorProp = FindProperty("_SpecColor", props, false);
   CoreUtils.SetKeyword(material, "_SPECULAR_COLOR", specColorProp != null);
   // Optional: Gloss from Base Alpha (if your material uses it)
   CoreUtils.SetKeyword(material, "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A", false);
  }
  /// <summary>
  /// Helper function to draw a popup.
  /// </summary>
  /// <param name="label">The label to use.</param>
  /// <param name="property">The property to display.</param>
  /// <param name="options">The options available.</param>
  private void DoPopup(GUIContent label, MaterialProperty property, string[] options)
  {
   if (property != null)
    materialEditor.PopupShaderProperty(property, label, options);
  }
  // --- Helpers ---
  private void DrawProperty(string name, string label)
  {
   MaterialProperty prop = FindProperty(name, props, false);
   if (prop != null)
    materialEditor.ShaderProperty(prop, label);
  }
  private void DrawTexture(string name, string label)
  {
   MaterialProperty prop = FindProperty(name, props, false);
   if (prop != null)
    materialEditor.TexturePropertySingleLine(new GUIContent(label), prop);
  }
  private void DrawTextureWithTiling(string name, string label)
  {
   MaterialProperty texProp = FindProperty(name, props, false);
   if (texProp != null)
   {
    materialEditor.TextureProperty(texProp, label); // Shows texture slot + tiling/offset
   }
  }
  private void DrawTextureWithColor(string texName, string colorName, string label)
  {
   MaterialProperty texProp = FindProperty(texName, props, false);
   MaterialProperty colorProp = FindProperty(colorName, props, false);
   if (texProp != null)
    materialEditor.TexturePropertySingleLine(new GUIContent(label), texProp, colorProp);
  }
 }
}
