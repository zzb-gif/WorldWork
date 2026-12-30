# v0.1.0 技术实现

第 23 轮确定仅交付职业目录。项目以 .NET 10 为目标，实测 SDK 11.0.101 配合 10.0.16 运行时可编译运行。用 [Razor HtmlRenderer](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-components-outside-of-aspnetcore?view=aspnetcore-10.0) 在构建时生成静态 HTML，无需常驻应用服务器。

## 数据到页面

1. [Catalog](../../src/WorldWork/Catalog.cs) 只读取 data/cn/sources.json 和 data/cn/work 下的 JSON。校验字段、ID、来源、页码、分类重复、任务数量及金额限制。校验通过不能证明事实成立，合并前要复核。
2. [生成器](../../src/WorldWork/Program.cs) 通过 [Razor 模板](../../src/WorldWork/Site.razor) 输出目录和按 ID 命名的独立详情页。模板对资料编码，图标仅从版本控制内的 SVG 源码嵌入。dist 为生成目录。对外分发只取干净构建产物并附带许可。
3. 原生 CSS 和 JavaScript 提供响应式布局、组合筛选及目录返回。筛选词写入当前页面 URL 便于刷新恢复。不要输入私人信息。没有账号、画像、分析脚本或推荐接口。禁用脚本可以浏览静态链接。
4. [回归程序](../../tests/WorldWork.Tests/Program.cs) 以非零退出码表示失败。检查无效输入、资料与页面一致性及内部链接。GitHub Actions 只运行构建和检查，不自动部署。
5. 发布后新增的[证据核对工具](../../tools/WorldWork.Review/Program.cs)从 Git 基准提交和当前文件提取字段差异，与本次新增的修订记录逐项核对。仅作用于资料 PR 的审核，读者构建和使用离线包不依赖 Git。修改资料与修改审核代码分开提交，详见[审核说明](../../reviews/README.md)。

## 扩展原则

[Contracts](../../src/WorldWork.Contracts/Modules.cs) 不依赖 UI 或数据库。当前实现只有 IWorkCatalog。预留类型不代表已提供认证、审核、网络服务或稳定外部协议。通过[路线图](../plan.md)选择一个独立模块，先提交输入输出示例与失败用例，再接入 UI。新增档案默认得到通用图标。

公开 JSON 由 Git 管理，允许审查与回退。目录变大后先测首页体积、检索及构建时间，再考虑分片或服务查询。联网投稿需要独立的待审存储、来源交叉验证和发布权限。候选后端为 ASP.NET Core、EF Core 与 PostgreSQL。需明确单一可写主库、脱敏与撤回机制，禁止原始投稿直接影响公共结果。批量数据采集、AI 服务和任何付费项目均未启用。
