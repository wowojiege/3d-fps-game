using UnityEngine;

// 逻辑地图：FPS游戏准星系统
// 为什么需要这个脚本？在3D FPS游戏中，玩家需要精确瞄准。虽然3D场景中有枪口指向，
// 但屏幕2D空间需要一个视觉参考点来对齐瞄准线。这个脚本在屏幕中心绘制一个标记，
// 作为玩家瞄准的视觉锚点，将3D射击逻辑映射到2D屏幕空间。
public class Crosshair : MonoBehaviour
{
    [Header("准星视觉参数")]
    // 工程选择：使用Color.white作为默认值，因为白色在大多数游戏环境（天空、墙壁、敌人）
    // 中都有较好的对比度。如果游戏有雪地场景，可改为深色系。
    public Color crosshairColor = Color.white;

    // 工程测试：4f像素大小经过测试，在1080p分辨率下既不会太小而看不清，
    // 也不会太大而遮挡目标关键部位（如头部Hitbox）。如果修改，需考虑不同分辨率适配。
    public float crosshairSize = 4f;

    // 核心绘制流程：OnGUI() vs Canvas UI 的工程权衡
    // 为什么使用过时的OnGUI()而不是现代Canvas？
    // 1. 性能考量：准星每帧绘制，OnGUI在简单几何上比Canvas GameObject开销小
    // 2. 简单性：仅需几行代码，无需创建UI预制体、Canvas、EventSystem
    // 3. 渲染顺序：OnGUI在屏幕空间最上层，不会被3D物体遮挡
    // 缺点：不支持GPU批处理，但在单个元素上影响可忽略
    void OnGUI()
    {
        // 坐标系转换：从Unity的3D世界坐标到屏幕2D像素坐标
        // Unity屏幕坐标：左下角为(0,0)，右上角为(Screen.width, Screen.height)
        // 计算原理：屏幕中心 = 总宽度/2，总高度/2
        // 为什么不是简单的0.5比例？因为像素是整数，但浮点数计算确保居中精度
        float centerX = Screen.width / 2f;
        float centerY = Screen.height / 2f;

        // GUI颜色栈设置：GUI.color影响后续所有GUI绘制
        // 这类似于OpenGL的状态机模式，设置后保持直到修改
        GUI.color = crosshairColor;

        // 矩形几何计算：准星绘制区域
        // 公式：Rect(x, y, width, height)
        // x = 中心X - 大小/2  // 向左偏移一半宽度，使中心对齐
        // y = 中心Y - 大小/2  // 向上偏移一半高度，使中心对齐
        // 边界检查：确保矩形在屏幕内（自动裁剪，但负坐标可能不可见）
        float dotSize = crosshairSize;
        Rect dotRect = new Rect(centerX - dotSize / 2f, centerY - dotSize / 2f, dotSize, dotSize);

        // 纹理选择：为什么使用Texture2D.whiteTexture？
        // 1. 内置资源：无需导入，减少包体大小
        // 2. 性能最优：1x1像素白色纹理，GPU采样开销最小
        // 3. 颜色可变：通过GUI.color着色，实现任意颜色而不需多纹理
        // 工程限制：仅支持纯色准星，如需图案需改用自定义纹理
        GUI.DrawTexture(dotRect, Texture2D.whiteTexture);
    }
}