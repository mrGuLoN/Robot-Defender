#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;


namespace NANDEEE_753.Editor.LutImporter
{
  
    [CustomEditor(typeof(LutImporter))]
    public class LutImporterEditor : ScriptedImporterEditor
    {

        private SerializedProperty _use3DProperty;
        private SerializedProperty _sizeProperty;

        public override void OnEnable()
        {
            base.OnEnable();

            _use3DProperty = serializedObject.FindProperty("use3D");
            _sizeProperty  = serializedObject.FindProperty("size");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            _use3DProperty.boolValue = EditorGUILayout.Toggle("Use 3D Texture", _use3DProperty.boolValue);
            _sizeProperty.intValue   = EditorGUILayout.IntSlider("LUT texture size", _sizeProperty.intValue, 16, 64);

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            DrawExportSection();

            EditorGUILayout.Space();
            ApplyRevertGUI();
        }

        private void DrawExportSection()
        {
            EditorGUILayout.LabelField("Export", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Export as PNG…"))
                {
                    string cubePath = ((LutImporter)target).assetPath;
                    string defaultName = Path.GetFileNameWithoutExtension(cubePath);
                    string defaultDir  = Path.Combine(Application.dataPath, "LUT_Exports");

                    string savePath = EditorUtility.SaveFilePanel(
                        "Save LUT as PNG",
                        defaultDir,
                        defaultName,
                        "png");

                    if (!string.IsNullOrEmpty(savePath))
                    {
                        LutExporter.ExportToPng(cubePath, savePath, _sizeProperty.intValue);
                    }
                }
            }

            EditorGUILayout.HelpBox(
                "PNG всегда содержит 2D-развёртку LUT (ширина = size*size, высота = size). " +
                "При сохранении внутрь Assets/ импортёр автоматически ставит sRGB = false, " +
                "Filter = Bilinear, Wrap = Clamp, Compression = Uncompressed.",
                MessageType.Info);
        }
       
    }

}
#endif