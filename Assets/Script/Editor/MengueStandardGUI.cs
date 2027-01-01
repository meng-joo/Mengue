using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Mengue/Standard 재질의 인스펙터. 맨 위에 "은은한 빛" 막대를 더하고, 나머지는 유니티의 Standard 인스펙터 그대로다.
/// (Standard 인스펙터는 공개돼 있지 않아서 이름으로 찾아 쓴다. 찾지 못하면 기본 인스펙터로 보인다)
/// </summary>
public class MengueStandardGUI : ShaderGUI
{
    private static readonly GUIContent GlowLabel = new GUIContent("은은한 빛 (에미션)",
        "그림이 제 색 그대로 스스로 빛나는 세기. 주인공·적·코인·특별한 칸에만 준다. 0 이면 빛나지 않는다");

    private readonly ShaderGUI _standard = FindStandard();

    private static ShaderGUI FindStandard()
    {
        Type type = typeof(ShaderGUI).Assembly.GetType("UnityEditor.StandardShaderGUI");
        return type == null ? null : Activator.CreateInstance(type, true) as ShaderGUI;
    }

    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        MaterialProperty glow = FindProperty("_SelfGlow", properties, false);
        if (glow != null)
        {
            materialEditor.ShaderProperty(glow, GlowLabel);
            EditorGUILayout.Space();
        }

        if (_standard != null) _standard.OnGUI(materialEditor, properties);
        else base.OnGUI(materialEditor, properties);
    }

    public override void AssignNewShaderToMaterial(Material material, Shader oldShader, Shader newShader)
    {
        if (_standard != null) _standard.AssignNewShaderToMaterial(material, oldShader, newShader);
        else base.AssignNewShaderToMaterial(material, oldShader, newShader);
    }

    public override void ValidateMaterial(Material material)
    {
        if (_standard != null) _standard.ValidateMaterial(material);
    }
}
