# ARK简易模组管理工具-ARK easy mod manager

本项目是源于[方舟生存进化](https://store.steampowered.com/app/346110/ARK_Survival_Evolved/)内部模组管理过于简陋而产生的自用项目，主要用于方舟生存进化的模组排序调整、启用禁用、备份功能。

## 说明

1、本身就是自用项目，无所谓盗用，因此才开发源代码，玩得开心就行，有需要额外加功能的可以自行进行修订，不存在版权问题。

2、目前0.1版本仅测试创意工坊内容成功，本地模组未测试（因为本人暂未增加本地模组）

3、加载问题，最上面为优先加载，核心模组尽量在最上方（优先加载）

4、“选择游戏配置路径”为ARK的内置模组管理路径，默认为'steamapps\common\ARK\ShooterGame\Saved\Config\WindowsNoEditor\GameUserSettings.ini'。

5、待补充......



## 自行编译

通过 C# 编译器进行编译

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
  /target:winexe /platform:anycpu /optimize+ ^
  /out:ARK简易模组管理工具-ARK easy mod manager.exe ^
  /win32manifest:app.manifest ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
  Program.cs Models.cs Theme.cs AppLog.cs ^
  ArkRepository.cs ModRowControl.cs MainForm.cs
```
