using System.Net;
using System.Text.Json;
using Archery.Core.Auth;
using Archery.Core.Models;

namespace Archery.Core.Query;

public class ArcheryQueryService
{
    private readonly ArcheryAuthService _authService;

    public ArcheryQueryService(ArcheryAuthService authService)
    {
        _authService = authService;
    }

    public async Task<QueryResponse> QueryAsync(QueryParams queryParams, string username, string password)
    {
        return await _authService.ExecuteWithRetryAsync(async cookie =>
        {
            return await ExecuteQueryAsync(queryParams, cookie);
        }, username, password);
    }

    public async Task<QueryResponse> QueryAlertAsync(string timeStart, string timeEnd, string username, string password)
    {
        var sql = AlertQueryTemplate.Build(timeStart, timeEnd);
        var queryParams = new QueryParams
        {
            InstanceName = "RZ_BJ_OPS_ADMIN",
            DbName = "devops_center",
            SqlContent = sql,
            LimitNumber = 100
        };
        return await QueryAsync(queryParams, username, password);
    }

    private async Task<QueryResponse> ExecuteQueryAsync(QueryParams queryParams, string cookie)
    {
        var sql = SqlSafetyHelper.PrepareSql(queryParams.SqlContent, queryParams.LimitNumber);
        var url = $"{_authService.BaseUrl}/query/";
        var formData = new Dictionary<string, string>
        {
            ["instance_name"] = queryParams.InstanceName,
            ["db_name"] = queryParams.DbName,
            ["schema_name"] = queryParams.SchemaName,
            ["tb_name"] = queryParams.TableName,
            ["sql_content"] = sql,
            ["limit_num"] = queryParams.LimitNumber.ToString()
        };

        var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new FormUrlEncodedContent(formData)
        };
        var headers = ArcheryHttpClient.BuildHeaders(_authService.BaseUrl, cookie, "application/x-www-form-urlencoded");
        foreach (var (key, value) in headers)
            req.Headers.TryAddWithoutValidation(key, value);

        var res = await ArcheryHttpClient.Client.SendAsync(req);
        var body = await res.Content.ReadAsStringAsync();

        if (!res.IsSuccessStatusCode)
            throw new HttpRequestException($"Archery 查询失败: {(int)res.StatusCode} {body}", null, res.StatusCode);

        return QueryResultParser.Parse(body);
    }
}
