# Custom Knight（适配 BepInEx 版）

## 背景

**Custom Knight** 是空洞骑士的皮肤插件，原版基于 HK Modding API 和 Satchel。由于 HK Modding API 不支持最新版本的空洞骑士，而 **BepInEx 5** 支持。因此有了这个把 **Custom Knight**“翻译”为 **BepInEx** mod 的项目，让最新版游戏也能使用皮肤包。

本 mod 使用 AI 辅助“翻译”，适配游戏版本 1.5.12620。

## 功能

本 mod 约 90% 是原版 **Custom Knight** 的 **BepInEx** 化“翻译”，约 10% 是对新版游戏的适配。总体上功能和交互体验与原版一致（有细微差异），已有皮肤包不需要转换即可使用。

原版 **Custom Knight** 的功能：

### Skinable
- 基础玩家外观替换
- 背包界面
- 存档选择界面

### Swapper
- 导出精灵
- 替换 tk2d 精灵
- 按文本键替换文本
- 按查找替换修改文本

### Cinematics
- 替换过场视频

### 开发者 API（无接口但能力保留）
- 运行时切换皮肤
- 运行时修改当前皮肤
- 把 GameObject 设为可换肤
- 运行时提供皮肤
- 重读当前皮肤文件
- 支持任意 swap 文件

开发者 API 是原版通过 Modding API 暴露的接口。本“翻译”没有 Modding API 的 mod 注册表，内部能力保留（有些是面向玩家功能的前置功能），但没有原样的对外入口。

### 本“翻译”的额外变更

- 新版图集适配。当前游戏重打包了三个 tk2d 图集：**Hud.png**、**Compass.png** 和通过 **Swap** 替换的对话图集（不常见）。由于重打包，精灵布局发生了变化。旧布局皮肤在应用前会自动重映射到新布局。
- 字体、插件 UI、交互方式有细微更改。具体更改不赘述。
- 一些 bug 修复。如原版扫描精灵变种时，由于匹配算法太宽泛，可能导致某些默认精灵被扫描为其它精灵的变种，如**格林之子**被扫描为**坚硬外壳**的变种。现在默认精灵不会被扫描为其它精灵的变种。

## 皮肤开发者注意

如果皮肤图集是按新版游戏的精灵排布制作的（即使用新版游戏解包出的图集作为模板），需要在皮肤的 **skin-config.json** 中加上：

```json
"isNewSprite": true
```

不加这个键时，插件会认为图集是旧布局，并在应用前自动重映射，已经按新布局画好的图集会被搬错位置。

建议仍按旧版精灵排布制作，以同时适配新旧版空洞骑士。

**Swap** 里若有对话图集，其仍需按旧版哈希命名，无论 **isNewSprite** 是否为 true。

## 安装和使用

1. 安装 **BepInEx 5.x**。

2. 把 **BepInEx_CustomKnight.dll** 放进 **BepInEx\plugins**。

   2.5. 启动一次游戏，让下文路径由插件自动生成，你也可以自己创建文件夹跳过这一步。

3. 将皮肤包放在以下路径：**BepInEx\\plugins\\BepInEx_CustomKnight\\Skins\\**

4. 启动游戏，打开暂停菜单，在右侧皮肤列表选择皮肤。在暂停菜单界面按 F8 打开皮肤高级设置。

## 鸣谢

- **Custom Knight**：https://github.com/PrashantMohta/HollowKnight.CustomKnight
- **BepInEx**：https://github.com/BepInEx/BepInEx
- **HK Modding API**：https://github.com/hk-modding/api
- **Satchel**：https://github.com/PrashantMohta/Satchel
- **HarmonyX**：https://github.com/BepInEx/HarmonyX
- **InControl**：https://github.com/pbhogan/InControl
- **Newtonsoft.Json**：https://github.com/JamesNK/Newtonsoft.Json
- **MonoMod**：https://github.com/MonoMod/MonoMod

本“翻译”沿用原版 **Custom Knight** 的 MIT 许可，其许可原文见 THIRD_PARTY_NOTICES\CustomKnight-MIT.txt。

## 构建

### Visual Studio 2022

1. 打开仓库根目录的 **BepInEx_CustomKnight.sln**。
2. 选择 **Release** 和 **Any CPU**，右击“解决方案资源管理器”里的加粗项，点击“生成”。
3. 输出在 **bin\Release\BepInEx_CustomKnight.dll**。

项目使用 .NET Framework 4.8，不需要 .NET SDK，不要使用 dotnet build。仓库根目录的 **Directory.Build.props** 默认游戏路径为 **D:\Steam\steamapps\common\Hollow Knight**；游戏装在别处时修改其中的 **HKRoot**。

### 命令行

也可以直接用 MSBuild 构建。**HKRoot** 可以在命令行覆盖：

```powershell
& 'D:\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe' `
  '.\BepInEx_CustomKnight.csproj' `
  /p:Configuration=Release `
  /p:HKRoot='D:\Steam\steamapps\common\Hollow Knight'
```

输出亦为 **bin\Release\BepInEx_CustomKnight.dll**。

项目引用的游戏 DLL 和 **BepInEx** DLL 均为 Private=false，不随插件分发。
