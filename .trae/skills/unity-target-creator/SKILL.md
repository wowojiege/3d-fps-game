---
name: "unity-target-creator"
description: "快速创建 Unity 射击靶子，支持多种靶子类型。包含 Target 脚本、Rigidbody 组件和完整设置。在需要创建可射击靶子时调用此技能。"
---

# Unity 靶子创建工具

这个技能帮助你快速为 Unity FPS 游戏创建功能完整的可射击靶子！

## 🎯 功能特点

### 支持的靶子类型：
1. **基础靶** - 简单的立方体靶子
2. **移动靶** - 自动来回移动的靶子
3. **多重靶** - 由多个小方块组成的靶子
4. **爆炸靶** - 被击中后爆炸的靶子

### 所有靶子都包含：
- ✅ Rigidbody 物理组件（支持击退）
- ✅ Target 脚本（击中检测和闪红效果）
- ✅ 预设配置，开箱即用

---

## 📖 使用指南

### 方法一：手动创建基础靶（最简单）

1. 在 Unity 编辑器中，右键 Hierarchy 面板
2. 选择 **3D Object → Cube**
3. 选中新创建的 Cube，在 Inspector 中：
   - 点击 **Add Component**，搜索并添加 **Rigidbody**
   - 点击 **Add Component**，搜索并添加 **Target** 脚本
4. 设置位置为玩家前方（例如：`(5, 0.5, 0)`）
5. 按 Play 开始游戏，点击鼠标射击！

### 方法二：创建移动靶（已包含 MovingTarget.cs 脚本）

1. 创建一个基础靶（按方法一）
2. 选中靶子对象
3. 在 Inspector 中点击 **Add Component**，搜索并添加 **MovingTarget** 脚本
4. 配置移动参数：
   - **Move Speed** - 移动速度
   - **Move Distance** - 移动距离
   - **Move On X** - 是否在 X 轴移动
   - **Move On Z** - 是否在 Z 轴移动

✅ `MovingTarget.cs` 脚本已自动创建在 Assets 文件夹中！

---

## ⚙️ 参数配置

### Target 脚本参数：
- **Hit Color** - 被击中时的颜色（默认红色）
- **Flash Duration** - 闪红持续时间（默认 0.2 秒）

### ShootingController 脚本参数：
- **Shoot Range** - 射击距离（默认 100 米）
- **Hit Force** - 击退力度（默认 10）
- **Target Layer** - 可射击的层级（可选）

---

## 💡 进阶技巧

### 创建多个靶子：
- 复制粘贴已配置好的靶子
- 放在不同位置
- 改变大小和颜色

### 自定义靶子外观：
- 把 Cube 换成其他形状（Sphere、Cylinder 等）
- 添加材质
- 调整缩放大小

---

## 🚀 下一步

需要我帮你：
1. 创建一个移动靶脚本？
2. 创建一个爆炸靶？
3. 创建其他类型的靶子？
4. 还是有其他问题？

直接告诉我你的需求！