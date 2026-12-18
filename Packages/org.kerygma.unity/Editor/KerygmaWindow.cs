using System;
using UnityEditor;
using UnityEngine;

namespace Kerygma.Editor
{
    /// <summary>Window > Kerygma: the running hosts, their channels with the latest value, and the
    /// connected consumers.</summary>
    public sealed class KerygmaWindow : EditorWindow
    {
        private Vector2 _scroll;

        [MenuItem("Window/Kerygma")]
        private static void Open() => GetWindow<KerygmaWindow>("Kerygma");

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            var hosts = KerygmaRuntime.Hosts;
            if (hosts.Count == 0)
            {
                EditorGUILayout.HelpBox("No host is running. A host appears here after KerygmaHost.Start().",
                    MessageType.Info);
                return;
            }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (KerygmaHost host in hosts)
            {
                EditorGUILayout.LabelField(host.Title + "  (" + host.Id + ")", EditorStyles.boldLabel);
                EditorGUILayout.SelectableLabel("Endpoint: " + host.Endpoint, GUILayout.Height(18));
                EditorGUILayout.LabelField("Emitted " + host.Emitted + "   Answered " + host.Answered +
                                           "   Declined " + host.Declined);
                if (host.Error.Length > 0) EditorGUILayout.HelpBox(host.Error, MessageType.Warning);

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Consumers (" + host.Connected + ")", EditorStyles.miniBoldLabel);
                foreach (var consumer in host.Consumers)
                    EditorGUILayout.LabelField("  " + consumer.Key,
                        consumer.Value.Length > 0 ? consumer.Value : "no label");

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Channels", EditorStyles.miniBoldLabel);
                for (int i = 0; i < host.Slots.Count; i++)
                {
                    KerygmaHost.Slot slot = host.Slots[i];
                    string value = slot.Event
                        ? slot.Sent + " sent"
                        : slot.LastLength < 0
                            ? "no value"
                            : KerygmaFormat.Describe(slot.Format, new ReadOnlySpan<byte>(slot.Last, 0, slot.LastLength));
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField((i + 1) + "  " + slot.Key, GUILayout.Width(220));
                    EditorGUILayout.LabelField(slot.Event ? "event" : "state", GUILayout.Width(44));
                    EditorGUILayout.LabelField(slot.Format, GUILayout.Width(56));
                    EditorGUILayout.LabelField(value);
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.Space(12);
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
