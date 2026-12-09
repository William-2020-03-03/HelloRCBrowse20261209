# Dapper + PostgreSQL 批量编辑 Hello World

一个 .NET 10 Minimal API 项目，使用 Dapper、Npgsql 和 PostgreSQL。只学习批量 SQL、事务和并发，不引入 EF、Redis、登录系统或前端页面。

```text
HTTP → Program.cs（校验请求）→ ObligationRepository.cs（Dapper）→ Npgsql → PostgreSQL
```

## 1. 准备 PostgreSQL

需要 .NET 10 SDK，以及可用的 PostgreSQL。本示例 Compose 使用 PostgreSQL 17。

如果安装了 Docker Desktop，在本目录执行：

```powershell
docker compose up -d --wait
```

它创建独立学习库 `rc_browse_hello`，主机端口为 **54329**，账号 `postgres`，演示密码 `hello_postgres`，数据放在 Docker volume 中。此配置仅用于本机学习。

如果使用已安装的 PostgreSQL，可在 pgAdmin 创建空数据库 `rc_browse_hello`，然后在启动 API 的 PowerShell 中设置实际连接信息（端口通常为 5432）：

```powershell
$env:ConnectionStrings__Postgres = 'Host=localhost;Port=5432;Database=rc_browse_hello;Username=postgres;Password=你的本地密码;Timeout=3;Command Timeout=30'
```

也可以创建不入 Git 的 `appsettings.Local.json` 来覆盖连接字符串。数据库账号需要在学习库中创建 schema 和表的权限。

## 2. 安装、构建、启动

```powershell
cd C:\APACLexisPlus\RCBrowse.RCCustomisation\HelloRCBrowse20261209\server
dotnet restore
dotnet build --no-restore
dotnet run --no-build
```

默认地址 http://localhost:5309 ，与前端 4309 独立。终端按 Ctrl+C 停止。没有额外的业务服务器进程。

在另一个 PowerShell 窗口初始化并读取数据：

```powershell
Invoke-RestMethod http://localhost:5309/health
Invoke-RestMethod http://localhost:5309/api/demo/initialize -Method Post
Invoke-RestMethod http://localhost:5309/api/obligations | Format-Table
```

初始化执行 `sql/schema.sql`，创建 `hello_rcbrowse` schema、业务表和历史表，插入 3 条记录。可重复调用；已有数据和版本不会重置。状态：1=待审核、2=合规、3=不合规。

## 3. 乐观锁：同一个请求执行两遍

```powershell
$base = 'http://localhost:5309'
$rows = Invoke-RestMethod "$base/api/obligations"
$items = @($rows | Where-Object { $_.id -in 1, 2 } | ForEach-Object { @{ id = $_.id; expectedVersion = $_.version } })
$json = @{ items = $items; status = 2; user = 'Alice' } | ConvertTo-Json -Depth 5
Invoke-RestMethod "$base/api/obligations/batch/optimistic" -Method Post -ContentType 'application/json' -Body $json
Invoke-RestMethod "$base/api/obligations/batch/optimistic" -Method Post -ContentType 'application/json' -Body $json
```

第一次 200，版本递增；第二次 409，版本过期。即使一批中只有一条冲突，也整批回滚。不要盲目重发旧版本，应重新 GET 并确认修改。

SQL 用 `unnest` 将 `Ids[]` 和 `Versions[]` 转成输入行，在一条 `UPDATE ... FROM` 内执行 `o.version = input.expected_version` 校验。返回数量不足就回滚；全部更新成功后，在同一连接、同一事务内批量写历史，再提交。

**version 和 updatedAt 是可替代的并发标记，不是必须同时使用。** 本例使用递增 bigint version；updated_at 仅用于展示更新时间。真实 Browse 批量路径使用 updatedAt，并在 Service 中预先比较；本例特意把版本条件放在 UPDATE 中，学习数据库原子校验。

## 4. 普通覆盖：对照实验

把上面的地址改为 `/api/obligations/batch/overwrite`。该接口故意忽略 expectedVersion，同一旧请求仍会成功，并使版本递增。它用来说明：有事务、存在数据库写入锁，仍可能在业务上覆盖别人的修改。

## 5. 悲观锁：两个窗口看阻塞

最确定的操作是使用 pgAdmin 或 psql 的两个独立数据库连接，连接到 `rc_browse_hello`：

1. 窗口 A 打开 `sql/lock-session-a.sql`，只执行 BEGIN 和 SELECT FOR UPDATE，保持事务不提交。
2. 窗口 B 按 `sql/lock-session-b.sql` 分段执行。普通 SELECT 能读；FOR UPDATE NOWAIT 立即报 55P03；普通 FOR UPDATE 最多等待 3 秒。
3. 窗口 A 执行 `ROLLBACK;` 释放锁。失败事务所在窗口也单独执行 `ROLLBACK;`，然后才能继续下一实验。

API 也能观察相同效果。A 持锁期间，发送 `requests.http` 中 Bob 的悲观更新请求（nowait=true），应得到 409 / SQLSTATE 55P03。把 nowait 改成 false，等待 3 秒后冲突；若 A 在 3 秒内释放则能继续成功。

也可使用 Alice 的 API 请求 `holdSeconds=8`：服务端取得行锁后打印 `acquired row locks` 日志，等待 8 秒再更新提交。看到该日志后，从另一个终端发送 Bob 请求。HoldSeconds 仅为观察锁的学习暂停，限制为 0–10；真实请求不应持有数据库事务等待用户操作。

悲观路径在事务中按 ID 排序后 `SELECT ... FOR UPDATE`，读到当前数据再更新。事务提交/回滚时释放行锁。它不验证用户先前读到的版本；乐观和悲观接口是两种对照方案。排序能减少本路径的死锁风险，但不能保证所有写入路径都无死锁。

## 6. 一键 API 测试

先启动数据库和 API，再在本目录执行：

```powershell
.\test-api.ps1
```

脚本会修改专用学习表的 1、2、3 号记录，不清空或重置数据。验证批量成功、版本递增、旧版本冲突、部分匹配整批回滚、历史原子性、重复 ID、缺失记录、两个客户端竞争同一版本，以及无竞争时的悲观更新和普通覆盖。锁等待/NOWAIT 的确定性竞争实验使用上面的两个 SQL 会话。

`requests.http` 可在 VS Code REST Client 或 Visual Studio HTTP 编辑器中逐条发送。不要直接假设版本一直是 1，先 GET 读取当前版本。

## 读代码时看什么

| 文件 / 关键字 | 学习点 |
| --- | --- |
| `Program.cs` | 请求校验，400/409/503，三个对照接口 |
| `ObligationRepository.cs` | Dapper 参数绑定、连接和事务生命周期 |
| `unnest` | 数组转多行，一次集合更新，减少逐条 SQL 往返；不代表任何规模都最快 |
| `WHERE version = ...` | 检查和写入在同一 SQL 内完成；UPDATE 仍会使用数据库锁 |
| `RETURNING` | 返回本次真正更新成功的记录和新版本 |
| `FOR UPDATE` / `NOWAIT` | 先锁再读写 / 行锁竞争立即失败 |
| `SET LOCAL lock_timeout` | 仅对当前事务设置 3 秒锁等待上限 |
| `CommitAsync` / 异步释放事务 | 成功提交；异常或取消时未提交事务随释放回滚 |
| `ON CONFLICT DO NOTHING` | 初始化时不重复插入种子数据；不是乐观锁 |
| `sql/schema.sql` | 主键、CHECK、外键、历史唯一约束、timestamptz |

API 从同一组 item 生成等长数组，拒绝重复 ID，每批最多 100 条。历史表只记录每次成功提交后的状态和版本，保持示例简单。User 是模拟操作人，不是认证或权限控制。数据源共享连接池，每个请求单独取得连接和事务。

资料：[Dapper](https://github.com/DapperLib/Dapper) · [Npgsql](https://www.npgsql.org/doc/basic-usage.html) · [PostgreSQL 行锁](https://www.postgresql.org/docs/17/explicit-locking.html) · [unnest](https://www.postgresql.org/docs/17/functions-array.html)
