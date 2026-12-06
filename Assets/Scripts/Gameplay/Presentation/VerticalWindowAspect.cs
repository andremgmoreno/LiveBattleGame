using UnityEngine;

public class VerticalWindowAspect : MonoBehaviour
{
    private const float TargetAspect = 9f / 16f;

    private void Start()
    {
        Screen.SetResolution(
            540,
            960,
            FullScreenMode.Windowed
        );
    }

    private void Update()
    {
        int width = Screen.width;
        int height = Screen.height;

        if (height <= 0)
            return;

        float currentAspect = (float)width / height;

        if (Mathf.Abs(currentAspect - TargetAspect) < 0.01f)
            return;

        int correctWidth = Mathf.RoundToInt(height * TargetAspect);

        Screen.SetResolution(
            correctWidth,
            height,
            FullScreenMode.Windowed
        );
    }
}