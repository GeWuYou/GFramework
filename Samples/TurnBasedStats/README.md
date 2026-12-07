# 回合制装备与药剂

基础攻击为 10，武器提供稳定的 4 点加成。两种药剂第一回合同时生效，同类取倍率最高的一种。强效药剂持续 1 回合，普通药剂持续 3 回合。

~~~sh
dotnet run --project Samples/TurnBasedStats
~~~

装备攻击为 14，第 1 至 4 回合的攻击依次为 21、17.5、17.5、14。在本目录用 GFramework Config Tool 打开配置树，或编辑 [药剂目录](config/potion/)。新增一条同类药剂只需新增 YAML 文件。启动时由框架校验并加载类型化表，回合状态由样例推进。

要从本地包验证，先把 Stats 打成带明确版本的包，然后用该版本还原和运行：

~~~sh
dotnet pack GFramework.Gameplay.Stats -c Release -p:PackageVersion=1.3.0-local -o /tmp/gframework-stats-feed
dotnet restore Samples/TurnBasedStats -p:StatsPackageVersion=1.3.0-local -s /tmp/gframework-stats-feed -s https://api.nuget.org/v3/index.json
dotnet run --project Samples/TurnBasedStats --no-restore -p:StatsPackageVersion=1.3.0-local
~~~

程序可接收另一个配置根路径。将 [无效药剂](fixtures/invalid/potion.yaml) 放入临时配置根的 config/potion 目录，复制同一份 schema 到 schemas 目录，再将临时根作为程序参数，可验证非法倍率和时长会在开局前被拒绝。
