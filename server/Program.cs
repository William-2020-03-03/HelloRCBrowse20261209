using HelloRCBrowse.Server;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true).AddEnvironmentVariables();
if (string.IsNullOrEmpty(builder.Configuration["urls"]))
{
    builder.WebHost.UseUrls("http://localhost:5309");
}

builder.Services.AddSingleton(_ =>
{
    return NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("Postgres") ?? throw new InvalidOperationException("缺少 Postgres 连接字符串。"));
});
builder.Services.AddSingleton<ObligationRepository>();
var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (BatchConflictException error)
    {
        await Results.Conflict(new
        {
            error = "BatchConflict",
            message = error.Message
        }).ExecuteAsync(context);
    }
    catch (PostgresException error) when (error.SqlState is "55P03" or "40P01" or "40001")
    {
        await Results.Conflict(new
        {
            error = "DatabaseConflict",
            sqlState = error.SqlState,
            message = "锁冲突、锁等待超时或事务冲突；本次事务已回滚。"
        }).ExecuteAsync(context);
    }
    catch (PostgresException error) when (error.SqlState == "42P01")
    {
        await Results.Problem("请先调用 POST /api/demo/initialize 初始化学习用表。", statusCode: 503).ExecuteAsync(context);
    }
    catch (NpgsqlException error)
    {
        app.Logger.LogError(error, "PostgreSQL request failed");
        await Results.Problem("数据库连接或 SQL 执行失败，请检查 PostgreSQL 和服务端日志。", statusCode: 503).ExecuteAsync(context);
    }
});

app.MapGet("/", () =>
{
    return Results.Ok(new
    {
        project = "Hello RC Browse · PostgreSQL 并发实验",
        steps = new[]
        {
            "POST /api/demo/initialize",
            "GET /api/obligations",
            "POST /api/obligations/batch/optimistic",
            "POST /api/obligations/batch/pessimistic"
        },
        documentation = "server/README.md 和 requests.http；User 为演示标签，无登录系统。"
    });
});

app.MapGet("/health", async (ObligationRepository repository, CancellationToken ct) =>
{
    return Results.Ok(new
    {
        database = await repository.PingAsync(ct) ? "ready" : "unavailable"
    });
});
app.MapPost("/api/demo/initialize", async (ObligationRepository repository, CancellationToken ct) =>
{
    await repository.InitializeAsync(ct);
    return Results.Ok(new
    {
        message = "学习表和 3 条初始数据已就绪；重复调用不会重置已有修改。"
    });
});
app.MapGet("/api/obligations", async (ObligationRepository repository, CancellationToken ct) =>
{
    return Results.Ok(await repository.GetAllAsync(ct));
});

app.MapGet("/api/obligations/history", async (ObligationRepository repository, CancellationToken ct) =>
{
    return Results.Ok(await repository.GetHistoryAsync(ct));
});

// Control experiment: the request version is intentionally ignored to demonstrate stale overwrites.
app.MapPost("/api/obligations/batch/overwrite", async (BatchEditRequest request, ObligationRepository repository, CancellationToken ct) =>
{
    var error = RequestValidation.Validate(request);
    if (error is not null)
    {
        return Results.BadRequest(new
        {
            message = error
        });
    }

    return Results.Ok(await repository.UpdateBatchAsync(request, optimistic: false, ct));
});
app.MapPost("/api/obligations/batch/optimistic", async (BatchEditRequest request, ObligationRepository repository, CancellationToken ct) =>
{
    var error = RequestValidation.Validate(request);
    if (error is not null)
    {
        return Results.BadRequest(new
        {
            message = error
        });
    }

    return Results.Ok(await repository.UpdateBatchAsync(request, optimistic: true, ct));
});
app.MapPost("/api/obligations/batch/pessimistic", async (PessimisticEditRequest request, ObligationRepository repository, CancellationToken ct) =>
{
    var error = RequestValidation.Validate(request.Ids?.ToArray(), request.Status, request.User);
    if (error is not null)
    {
        return Results.BadRequest(new
        {
            message = error
        });
    }

    if (request.HoldSeconds is < 0 or > 10)
    {
        return Results.BadRequest(new
        {
            message = "HoldSeconds 范围为 0–10，仅用于观察锁等待。"
        });
    }

    return Results.Ok(await repository.UpdatePessimisticAsync(request, ct));
});

app.Run();
