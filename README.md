# 摸金行动 · Unity 版（工程源码）

Delta Force 风"摸金"撤离射击，完整移植自 JS 版（JS 老版继续可用，本目录是 Unity 重写）。

## 已包含
- 3D 第一人称：移动/跳/蹲、鼠标+触屏双输入（虚拟摇杆+右侧视角+功能按钮）
- 3 张地图（3 档难度，程序化生成：高度场地形/水道/树/房子/油桶/沙袋）
- 敌人 AI：巡逻、警觉、侧翼包抄、射击带散布；3 个等级
- 武器：4 把枪 + 匕首（换弹/后坐力/刀刺动画），军火商店购买
- 护甲 3 档、药品、弹药
- 战利品 6 档稀有度（白绿蓝紫黄红），物资箱长按开启
- **背包 6 格 + 局内打开 + 「丢」到地上 + 走过去自动捡回（满包不捡）**
- 撤离点站 6 秒成功；阵亡保首件（保险 85% 折价）
- 小地图、HUD、Toast、命中闪、伤害闪、撤离/开箱进度条
- 存档（PlayerPrefs：钱/战绩/解锁/装备）

## 出包步骤（PC + Unity 2022 LTS）
1. 装 **Unity 2022.3 LTS**（任何 2022.3.x），装时勾选 **Android Build Support (OpenJDK/Mono)**
2. Unity Hub → Open → 选本目录（工程根，含 Assets/ 和 ProjectSettings/）
3. 首次打开 Unity 会自动导入；若 Build Settings 里没有场景：
   File → Build Settings → 确认 `Assets/Scenes/Boot.unity` 在 Scenes In Build 并勾选
   （已预置 EditorBuildSettings，通常自动带上）
4. Player 设置（Project Settings → Player）：
   - Package Name: `com.yg.goldraid`
   - Minimum API Level: Android 11 (API 30) 或更高
   - 勾选 Multithreaded / IL2CPP 可选（默认 Mono 也能跑）
5. File → Build Settings → Android → Build
6. 生成的 `GoldRaid.apk` 直接手机装

## 运行方式
场景里只有一个 `GameManager` 对象（挂在 Boot.unity 上，脚本 `GameManager.cs` 带 `[DefaultExecutionOrder(-100)]`），
`Awake` 时自动建环境光/雾 + UI + 主菜单，**不需要手工摆任何场景物体**。

## 已知注意
- 代码已过 mcs 静态编译（0 错误）；Unity 打开后如有个别 API 差异按报错微调即可
- 音效目前是占位（无真实音频资产）；人物仍是几何体拼装（比 JS 版精细一点）
- 掉帧时地形 MeshCollider 偏重，可在 MapGen 里降 `Grid`（64→48）
