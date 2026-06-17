using System.Collections.Concurrent;
using Archery.Core.Models;

namespace ArcheryDisplay.Services;

/// <summary>
/// 渲染会话管理器，基于 ConcurrentDictionary 实现线程安全
/// 内置会话淘汰机制：最大容量 + TTL 自动清理
/// </summary>
public class SessionManager
{
    private readonly ConcurrentDictionary<string, RenderSession> _sessions = new();

    /// <summary>最大会话数量，超出时淘汰最旧的</summary>
    public int MaxSessions { get; set; } = 100;

    /// <summary>会话存活时间，超时自动淘汰</summary>
    public TimeSpan SessionTtl { get; set; } = TimeSpan.FromMinutes(30);

    public RenderSession Create(RenderRequest request)
    {
        var sessionId = request.SessionId ?? Guid.NewGuid().ToString();
        var session = new RenderSession
        {
            SessionId = sessionId,
            Title = request.Title ?? $"查询-{DateTime.Now:yyyyMMdd_HHmmss}",
            Data = request.Data,
            Context = request.Context,
            CustomInfo = request.CustomInfo ?? new(),
        };
        _sessions[sessionId] = session;

        // 淘汰最旧的会话
        EvictOldestIfNeeded();

        return session;
    }

    public RenderSession? Get(string sessionId)
        => _sessions.TryGetValue(sessionId, out var s) ? s : null;

    /// <summary>
    /// 更新会话 — 创建新对象替换旧的，避免并发原地修改导致竞态
    /// </summary>
    public RenderSession? Update(string sessionId, RenderRequest request)
    {
        // 使用 ConcurrentDictionary 的 AddOrUpdate 模式确保原子替换
        if (!_sessions.TryGetValue(sessionId, out var existing)) return null;

        // 创建新的不可变对象，保留未更新字段的原值
        // 注意: Data 为必填项，必须提供；Title 可选，不传则保留原标题
        var updated = new RenderSession
        {
            SessionId = sessionId,
            Title = request.Title ?? existing.Title,
            Data = request.Data,
            Context = request.Context ?? existing.Context,
            CustomInfo = request.CustomInfo ?? existing.CustomInfo,
            CreatedAt = existing.CreatedAt,
            UpdatedAt = DateTime.Now,
        };

        // 原子替换：只有当前值等于 existing 时才替换（CAS）
        _sessions.TryUpdate(sessionId, updated, existing);
        return updated;
    }

    /// <summary>
    /// 获取所有有效会话（自动过滤过期会话）
    /// </summary>
    public List<RenderSession> GetAll()
    {
        var cutoff = DateTime.Now - SessionTtl;
        var valid = new List<RenderSession>();
        // 收集过期 sessionId，批量移除
        var expiredIds = new List<string>();

        foreach (var kv in _sessions)
        {
            if (kv.Value.CreatedAt < cutoff)
                expiredIds.Add(kv.Key);
            else
                valid.Add(kv.Value);
        }

        // 清理过期会话
        foreach (var id in expiredIds)
            _sessions.TryRemove(id, out _);

        return valid.OrderByDescending(s => s.CreatedAt).ToList();
    }

    public bool Delete(string sessionId)
        => _sessions.TryRemove(sessionId, out _);

    /// <summary>
    /// 当会话数超过上限时，淘汰最旧的会话
    /// </summary>
    private void EvictOldestIfNeeded()
    {
        if (_sessions.Count <= MaxSessions) return;

        // 淘汰最旧的 (MaxSessions - Count) 个会话
        var toEvict = _sessions.Values
            .OrderBy(s => s.CreatedAt)
            .Take(_sessions.Count - MaxSessions)
            .Select(s => s.SessionId)
            .ToList();

        foreach (var id in toEvict)
            _sessions.TryRemove(id, out _);
    }
}