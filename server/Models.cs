namespace HelloRCBrowse.Server;

public sealed record EditItem(long Id, long ExpectedVersion);

public sealed record BatchEditRequest(List<EditItem>? Items, int Status, string? User);

public sealed record PessimisticEditRequest(List<long>? Ids, int Status, string? User, int HoldSeconds = 0, bool Nowait = false);

public sealed class Obligation
{
    public long Id
    {
        get; set;
    }
    public string Title { get; set; } = "";
    public int Status
    {
        get; set;
    }
    public long Version
    {
        get; set;
    }
    public DateTime UpdatedAt
    {
        get; set;
    }
    public string UpdatedBy { get; set; } = "";
}

public sealed record BatchResult(int Updated, IReadOnlyList<Obligation> Items);

public sealed class BatchConflictException(string message) : Exception(message)
{
}

public static class RequestValidation
{
    public static string? Validate(long[]? ids, int status, string? user)
    {
        if (ids is null || ids.Length is < 1 or > 100)
        {
            return "提交 1–100 条记录。";
        }

        if (ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Length)
        {
            return "ID 必须为正数且不能重复。";
        }

        if (status is < 1 or > 3)
        {
            return "Status 只能是 1（待审核）、2（合规）、3（不合规）。";
        }

        if (string.IsNullOrWhiteSpace(user) || user.Length > 60)
        {
            return "User 必填，最多 60 个字符；仅用于演示操作人。";
        }

        return null;
    }

    public static string? Validate(BatchEditRequest request)
    {
        if (request.Items?.Any(item => item is null || item.ExpectedVersion <= 0) == true)
        {
            return "Items 不能包含 null，ExpectedVersion 必须大于 0。";
        }

        return Validate(request.Items?.Select(item => item.Id).ToArray(), request.Status, request.User);
    }
}
