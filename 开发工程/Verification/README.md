# 上传版本验证

本工程副本在 Unity 6000.6.5f1 中重新构建成功，构建错误为 0。

- 完整路线检查：34 项通过，0 项失败，4552 个固定模拟步。
- 上层地刺专项：15 项通过，0 项失败。
- 上传版本保留地刺，与最后试玩版一致；本地原工程未作修改。

完整路线覆盖冲撞门、中继任务、地下高低两路、必经升降台、Boss、记录匣、末端返回、战斗范围、死亡与重开。

## 当前工程的验证入口

用 `BuildStudy.BuildExisting` 构建后，运行游戏程序时加 `-verify-seven` 检查七关流程，加 `-verify-whitebox-flow` 检查七关的实际通关路线，或加 `-verify-r07` 检查正式 Boss 战。

旧路线只保留无窗口模拟。运行程序时加 `-batchmode -nographics -muteaudio`，再选一个参数，分别为 `-verify-level`（地下两条路线与战斗判定）、`-verify-lift`（升降台）、`-verify-spikes`（地刺）、`-verify-boss`（旧路线 Boss）或 `-camera-probe`（相机轨迹）。这些检查不再生成白模截图。

带窗口运行旧测试参数会转到七关验证。旧 Boss 测试会转到 `-verify-r07`，其余会转到 `-verify-seven`。
