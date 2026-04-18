using UnityEngine;

// 准星脚本 - 在屏幕中心显示射击准星
public class Crosshair : MonoBehaviour
{
    [Header("准星设置")]
    public Color crosshairColor = Color.white;    // 准星颜色
    public float crosshairSize = 4f;             // 准星大小

    // GUI绘制方法
    void OnGUI()
    {
        // 计算屏幕中心
        float centerX = Screen.width / 2f;
        float centerY = Screen.height / 2f;

        // 设置准星颜色
        GUI.color = crosshairColor;

        // 绘制中心点
        float dotSize = crosshairSize;
        Rect dotRect = new Rect(centerX - dotSize / 2f, centerY - dotSize / 2f, dotSize, dotSize);
        GUI.DrawTexture(dotRect, Texture2D.whiteTexture);
    }
}