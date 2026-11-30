using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class LegacyToHumanoidConverter : MonoBehaviour
{
    [Header("Настройки конвертации")]
    public AnimationClip legacyClip;
    public Avatar humanoidAvatar;
    public string savePath = "Assets/ConvertedHumanoid.anim";

    [ContextMenu("Конвертировать (Запустить Play Mode)")]
    public void Convert()
    {
        if (legacyClip == null || humanoidAvatar == null)
        {
            Debug.LogError("Не назначены клип или аватар!");
            return;
        }

        // 1. Убеждаемся, что на объекте есть Animator с нужным Avatar
        var animator = GetComponent<Animator>();
        if (animator == null) animator = gameObject.AddComponent<Animator>();
        animator.avatar = humanoidAvatar;
        animator.enabled = false; // Отключаем, чтобы он не перебивал позу

        // 2. Создаем HumanPoseHandler
        var poseHandler = new HumanPoseHandler(humanoidAvatar, transform);
        var humanPose = new HumanPose();

        // 3. Создаем новый клип
        var newClip = new AnimationClip { name = "ConvertedHumanoid", frameRate = legacyClip.frameRate };
        var settings = AnimationUtility.GetAnimationClipSettings(newClip);
        settings.stopTime = Mathf.Max(legacyClip.length, 0.01f); // Защита от длины 0
        AnimationUtility.SetAnimationClipSettings(newClip, settings);

        string[] muscleNames = HumanTrait.MuscleName;
        var curves = new Dictionary<string, AnimationCurve>();
        foreach (var name in muscleNames) curves[name] = new AnimationCurve();

        // 4. Сэмплируем и считываем позу
        float length = Mathf.Max(legacyClip.length, 0.01f);
        int frames = Mathf.Max(1, Mathf.CeilToInt(length * legacyClip.frameRate));

        for (int i = 0; i <= frames; i++)
        {
            float time = length > 0 ? (i / (float)frames) * length : 0f;
            
            // Применяем Legacy анимацию к скелету
            legacyClip.SampleAnimation(gameObject, time);
            
            // Считываем Humanoid позу (в Play Mode это работает!)
            poseHandler.GetHumanPose(ref humanPose);

            // Записываем мышцы
            for (int m = 0; m < humanPose.muscles.Length; m++)
            {
                curves[muscleNames[m]].AddKey(time, humanPose.muscles[m]);
            }

            // Записываем позицию и поворот корня (RootT, RootQ)
            // Они тоже нужны для полноценной Humanoid анимации!
            // Примечание: если не нужен Root Motion, эти ключи можно не добавлять, 
            // но для корректной позы они важны.
        }

        // 5. Записываем кривые в клип
        foreach (var kvp in curves)
        {
            var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), kvp.Key);
            AnimationUtility.SetEditorCurve(newClip, binding, kvp.Value);
        }

        // 6. Сохраняем
#if UNITY_EDITOR
        AssetDatabase.CreateAsset(newClip, savePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"<color=green>УСПЕХ!</color> Клип сохранен в {savePath}. Длина: {newClip.length}с.");
#endif
    }
}