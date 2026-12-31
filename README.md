# WorldWork · 认识陌生工作

**说不出职业名称，也能开始探索。** 先看一份工作为谁解决什么问题，再了解日常任务、入行准备、收入方式、资金缺口与风险，最后用一个小练习试试自己是否感兴趣。

v0.1.0 是中国版职业目录，包含 **5 个领域、15 份工作档案**。可以按领域和工作方式示例筛选，用职业名、检索词或任务搜索，点开独立页面查看证据。数量代表当前收录范围。本站不收简历，不提供在招岗位或个人推荐。

![WorldWork 职业目录](docs/design/catalog.png)

## 本机运行

从仓库根目录执行。需要 .NET 10 SDK，或能面向 net10.0 构建的更新 SDK 和 .NET 10 ASP.NET Core 运行时。无需 Node、数据库或 API 密钥。

```sh
dotnet run --project src/WorldWork -- serve
```

打开 [本机网站](http://127.0.0.1:5080/)，按 Ctrl+C 退出。修改资料后重新运行。也可只生成静态文件，打开生成目录中的 index.html。dist 是生成目录，不要手改其中的文件。

```sh
dotnet build WorldWork.slnx -c Release
dotnet run --no-build --project src/WorldWork -c Release -- check
dotnet run --no-build --project src/WorldWork -c Release -- build
dotnet run --no-build --project tests/WorldWork.Tests -c Release
```

## 参与开发

- **懂行业**　可以直接通过 [Issue](https://github.com/zzb-gif/WorldWork/issues/new/choose) 提出纠错。提交资料 PR 时请附[逐项依据和修改原因](reviews/README.md)。自动检查不会判定内容真假，维护者需要核对原文。详见[贡献指南](CONTRIBUTING.md)。
- **写代码**　先看[模块清单和扩展顺序](docs/plan.md)、[C# 接口](src/WorldWork.Contracts/Modules.cs)、[构建过程](docs/engineering/technology.md)和[验收标准](prompts/01-first-release.md)。只有职业目录已实现。其余接口供协作设计，尚无服务和可调用的网络端点。
- **理解产品**　阅读[产品全景](docs/product/scope.md)、[设计案例](docs/design/occupation-map.md)、[资料来源](docs/research/sources.md)、[决策记录](docs/decisions.md)和[项目进度](STATUS.md)。

## 分开授权

代码和配套技术文档使用 [MIT](LICENSE)。原创职业资料，包括生成网页中的相应内容，使用 [CC BY-NC 4.0](data/LICENSE.md)，须署名，仅限非商业性使用。第三方资料不随本项目重新授权。
