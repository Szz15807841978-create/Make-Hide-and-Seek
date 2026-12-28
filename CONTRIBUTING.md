# 协作与回归测试

## 开始一项改动

建议 main 保持可运行，每项任务使用独立分支。首次提交前在本机设置自己的 Git 姓名和邮箱。关闭正在编辑的场景或保存后再切换分支。

~~~sh
git switch main
git pull --ff-only
git switch -c feature/prop-test
~~~

- 修改 Depot.unity 前在组内认领场景。其他人可以在独立测试场景或 Prefab 中工作，最后由一人合入主场景。
- 在 Unity 的 Project 面板移动、重命名资源。资源和同名 .meta 一起提交，文件夹也有 .meta。保持 Visible Meta Files 和 Force Text。
- 发生场景冲突时先保留双方分支，逐项重放改动。不要随意覆盖整个场景或重建 GUID。
- 修改包依赖时一起检查 Packages/manifest.json 和 packages-lock.json。导入新模型前记录来源、授权和用途。大体积二进制资源先在组内讨论是否启用 Git LFS。
- 秘钥、缓存、个人设置、下载包、临时导出和第三方原始动作保留在本地。新增目录后用 git status 检查是否被忽略。

## 验证

先手动运行 Depot 场景，复现本次改动涉及的操作。再关闭该项目的 Unity 编辑器，从仓库根目录在 Windows PowerShell 执行：

~~~powershell
& ".\02-Unity工程\Depot\CheckUnity.cmd"
~~~

脚本运行 PoseCheck.Run，在 Play 模式验证仓库中保存的场景，不重新烘焙或保存资产。通过时退出码为 0，日志包含 INTERACTION PASS 和 POSE PLAY PASS。日志位于工程内 Logs/team.log。失败时查看首条编译错误或 Exception，附复现动作和日志片段。脚本失败退出后若仍有工程锁，先确认编辑器已结束再处理。

## 提交与评审

~~~sh
git status --short
git add -p
git diff --cached --stat
git commit -m "调整道具抓握距离并补充回归测试"
git push -u origin HEAD
~~~

git add -p 只选择已跟踪文件的改动。新文件、二进制资源和 .meta 需用 git add 显式加入。向 main 提交合并请求时说明改了什么、如何验证、是否改动主场景或项目设置。涉及动画、物理交互或美术的改动可附一段演示。重要迭代按[模板](04-游戏策划与开发日志/Devlog-Template.md)记录。
