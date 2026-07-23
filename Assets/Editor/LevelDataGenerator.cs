using UnityEngine;
using UnityEditor;
using System.IO;

public class LevelDataGenerator : EditorWindow
{
    private int totalLevels = 10;
    private string savePath = "Assets/ScriptableObjects/Levels";

    [MenuItem("CandyCrush/Generate Level Data")]
    public static void ShowWindow()
    {
        GetWindow<LevelDataGenerator>("Level Data Generator");
    }

    private void OnGUI()
    {
        GUILayout.Label("Tạo hàng loạt LevelData", EditorStyles.boldLabel);
        totalLevels = EditorGUILayout.IntField("Tổng số level", totalLevels);
        savePath = EditorGUILayout.TextField("Thư mục lưu", savePath);

        if (GUILayout.Button("Generate"))
        {
            GenerateLevels();
        }
    }

    private void GenerateLevels()
    {
        if (!Directory.Exists(savePath))
        {
            Directory.CreateDirectory(savePath);
        }

        for (int i = 1; i <= totalLevels; i++)
        {
            string assetPath = $"{savePath}/Level_{i}.asset";

            LevelData data = AssetDatabase.LoadAssetAtPath<LevelData>(assetPath);
            bool isNew = data == null;

            if (isNew)
            {
                data = ScriptableObject.CreateInstance<LevelData>();
            }

            LevelDifficultyCalculator.ApplyDifficultyCurve(data, i);

            if (isNew)
            {
                AssetDatabase.CreateAsset(data, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(data);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Đã tạo/cập nhật {totalLevels} LevelData tại {savePath}");
    }
}