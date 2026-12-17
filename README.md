# 弹猪猪 PIG POP!

一台放在现实房间里的 MR 弹珠机。翻开左手掌心，捏起弹珠投入机台，按开始并拉动拉杆。钢珠穿过钉阵后落入不同的槽位，获得的游戏内彩票可兑换球、圣诞小镇机台和九件可自由摆放的虚拟收藏品。

## 运行 0.7.1

1. 将仓库克隆到纯英文路径，例如 C:\PigPop。用团结引擎 2022.3.62t20 打开 Game 目录，安装 Android 构建支持并等待 Packages 中的 PICO Unity SDK 和其他依赖解析完成。
2. 打开 Assets/Scenes/SampleScene.unity，切换至 Android，选择 IL2CPP、ARM64、最低 API 32。通过 Build Settings 构建 APK，在支持手势追踪的 PICO OS 6 设备上体验。
3. 首次进入可查看操作说明。翻掌打开「彩票商城」，进入机台分类，免费解锁「圣诞小镇」并点「立即使用」。进度保存在本机。

## 源码

- Game/Assets/PachinkoVR 包含玩法、交互逻辑、编辑器检查与构建脚本。
- Game/Assets/Resources 包含运行时使用的资源。根目录的 mjs 脚本用于生成美术资源，修改前先在仓库根目录运行 npm ci 安装工具依赖。直接打开工程无需重新生成模型。
- 批量构建入口为 PachinkoVR.EditorTools.PachinkoBuild.BuildAndroidApk，输出 Game/Build/Pachinko.apk。该方法会写入编辑器工具链路径，使用前请在 PachinkoBuild.cs 中将 SDK、NDK 和 JDK 路径调整为本机配置。

本仓库不包含设备录屏、个人签名或预编译 APK。
