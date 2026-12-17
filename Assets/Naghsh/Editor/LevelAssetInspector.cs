using System;
using Naghsh.Content;
using Naghsh.Engine;
using UnityEditor;
using UnityEngine;
namespace Naghsh.Editor
{
    [CustomEditor(typeof(LevelAsset))]
    public sealed class LevelAssetInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Rules use node 0 as the condition root. Logical groups reference child indices. Empty conditions match unconditionally. Priority is descending, with authored order breaking ties.",MessageType.Info);
            if (!GUILayout.Button("Validate Level and Print Rule Summaries")) return;
            try
            {
                var definition = ((LevelAsset)target).CreateDefinition();
                Debug.Log($"Optics: {definition.Optics.Sources.Count} sources, {definition.Optics.Surfaces.Count} surfaces, {definition.Optics.Receivers.Count} receivers, {definition.Optics.Shadows.Count} shadow targets; max {definition.Optics.MaximumReflections} reflections.",target);
                foreach (var rule in definition.Rules) Debug.Log(rule.Summary,target);
                Debug.Log($"Liquids: {definition.Liquids.Containers.Count} containers, {definition.Liquids.Connections.Count} connections, {definition.Liquids.Sources.Count} sources, {definition.Liquids.Valves.Count} valves.",target);
                foreach(var warning in LiquidValidator.Warnings(definition))Debug.LogWarning(warning,target);
                foreach (var warning in RuleValidator.Warnings(definition)) Debug.LogWarning(warning,target);
                Debug.Log($"Level '{definition.Id}' validated: {definition.Rules.Count} rules, {definition.Variables.Count} variables, {definition.Sequences.Count} sequences.",target);
            }
            catch (ArgumentException e) { Debug.LogError(e.Message,target); }
        }
    }
}
