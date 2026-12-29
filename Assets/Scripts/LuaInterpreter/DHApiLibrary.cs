using MoonSharp.Interpreter;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// 每次运行 Lua 脚本时新建一份上下文，用于记录调用轨迹与副作用
/// </summary>
public class LuaRunContext
{
    public StringBuilder ConsoleOutput { get; } = new StringBuilder();
    public List<string> WrittenBanners { get; } = new List<string>();
    public List<CallRecord> CallLogs { get; } = new List<CallRecord>();

    public struct CallRecord
    {
        public string FunctionName;
        public string Args;
        public string ReturnValue;
    }

    public void LogConsole(string line)
    {
        ConsoleOutput.AppendLine(line);
    }

    public void RecordCall(string funcName, string args, string returnValue = "")
    {
        CallLogs.Add(new CallRecord
        {
            FunctionName = funcName,
            Args = args,
            ReturnValue = returnValue
        });
    }
}

/// <summary>
/// DH 组织专属内置函数库（dh.*）
/// </summary>
public static class DHApiLibrary
{
    // 模拟当前目标节点上的文件目录与内容（表面伪装成 AetherEdu 边缘存储桶）
    private static readonly Dictionary<string, string> MockFiles = new Dictionary<string, string>
    {
        { "edge_nginx_access_20261224.log", "198.51.100.14 - GET /api/v2/health 200 (12ms)\n198.51.100.88 - GET /static/bundle.js 304" },
        { "cdn_cache_manifest_v4.json",     "{\"region\":\"ap-east-1\",\"ttl\":3600,\"nodes\":12,\"status\":\"synced\"}" },
        { "metrics_collector_04.dat",       "0x7F 0x45 0x4C 0x46 ... (binary telemetry snapshot)" },
        { "aether_sync_daemon.log",         "[INFO] 03:00:01 Sync job started.\n[INFO] Bucket policy: public-read." },
        { "schema_migration_notes.txt",     "TODO: deprecate legacy /pub-index/ before Q1 rollout." },
        { "asset_checksum_202612.sha256",   "a94a8fe5ccb19ba61c4c0873d391e987982fbbd3  bundle_main.tar.gz\n5d41402abc4b2a76b9719d911017c592  favicon.ico" },
        { "k8s_ingress_backup.yaml",        "apiVersion: networking.k8s.io/v1\nkind: Ingress\nmetadata:\n  name: edge-s3-04" },
        { "ssl_cert_renew_job.log",         "[OK] Certificate valid until 2027-06-15. Auto-renew enabled." },
        { "tmp_healthcheck_dump.json",      "{\"uptime\":\"48d 12h\",\"load\":0.14,\"mem_free\":\"6.2GB\"}" },
        { "legacy_auth_proxy_cfg.ini",      "[proxy]\nmode=readonly\nrate_limit=60/min\npii_filter=strict" },
        // 动态按当前语言加载 Resources/MockFiles/aetheredu_roster_sync_b04_{zh/en}.csv
        { "aetheredu_roster_sync_b04.csv",  "__CSV__:aetheredu_roster_sync_b04" },
        { "bucket_lifecycle_policy.json",   "{\"rules\":[{\"id\":\"expire-tmp\",\"days\":30}]}" },
        { "robots_edge_override.txt",       "User-agent: *\nDisallow: /internal/\nAllow: /pub-index/" },
        { "edu_insight_pilot_b04_review.md", "__CSV__:edu_insight_pilot_b04_review" },
    };

    public static IEnumerable<string> GetMockFileNames() => MockFiles.Keys;

    public static string GetMockFileContent(string fileName)
    {
        if (!MockFiles.TryGetValue(fileName, out string content))
            return string.Empty;

        return ResolveMockContent(content);
    }

    private static string ResolveMockContent(string raw)
    {
        if (raw.StartsWith("__CSV__:"))
        {
            string baseName = raw.Substring("__CSV__:".Length);
            return LoadMockCsv(baseName, "TENANT_ID,NOTE\nEDU-019,DH_LOOT_ROSTER_OK");
        }
        return raw;
    }

    private static string LoadMockCsv(string resourceName, string fallback)
    {
        string langSuffix = LocalizationManager.CurrentLanguage == GameLanguage.EN ? "en" : "zh";

        // 优先加载对应语言版本（如 aetheredu_roster_sync_b04_en）
        TextAsset asset = Resources.Load<TextAsset>($"MockFiles/{resourceName}_{langSuffix}");

        // 找不到时兜底加载无后缀原文件（如 aetheredu_roster_sync_b04）
        if (asset == null)
        {
            asset = Resources.Load<TextAsset>($"MockFiles/{resourceName}");
        }

        return asset != null ? asset.text : fallback;
    }

    private static string Loc(string key, params object[] args)
    {
        string raw = LocalizationManager.GetText(key);
        return (args != null && args.Length > 0) ? string.Format(raw, args) : raw;
    }

    /// <summary>
    /// 向 MoonSharp 的 Script 实例中注册 dh.* 全局表
    /// </summary>
    public static void Register(Script script, LuaRunContext ctx)
    {
        Table dhTable = new Table(script);

        // 1. dh.ping(target) -> int (延迟毫秒数)
        dhTable["ping"] = (Func<string, int>)(target =>
        {
            string dest = string.IsNullOrWhiteSpace(target) ? "dh-gateway.local" : target.Trim();
            int latency = UnityEngine.Random.Range(18, 65);

            ctx.LogConsole($"[DH-NET] PING {dest} ... {latency}ms");
            ctx.RecordCall("dh.ping", dest, latency.ToString());
            return latency;
        });

        // 2. dh.write_banner(msg) -> bool (向当前沙盒测试靶机/目标面板写入文本)
        dhTable["write_banner"] = (Func<DynValue, bool>)(msgValue =>
        {
            string msg = msgValue.Type == DataType.String
                ? msgValue.String
                : msgValue.ToPrintString();

            if (string.IsNullOrWhiteSpace(msg))
            {
                ctx.LogConsole(Loc("api_post_err_empty"));
                ctx.RecordCall("dh.write_banner", "(empty)", "false");
                return false;
            }

            if (ctx.WrittenBanners.Count >= 5)
            {
                ctx.LogConsole(Loc("api_post_err_rate_limit"));
                return false;
            }

            ctx.WrittenBanners.Add(msg);
            ctx.LogConsole(Loc("api_post_ok", msg));
            ctx.RecordCall("dh.write_banner", msg, "true");
            return true;
        });

        // 3. dh.fetch_index() -> 返回 Lua Table (1-based 数组)
        dhTable["fetch_index"] = (Func<DynValue>)(() =>
        {
            var list = new DynValue[MockFiles.Count];
            int i = 0;
            foreach (var key in MockFiles.Keys)
            {
                list[i++] = DynValue.NewString(key);
            }

            var luaTable = DynValue.NewTable(script, list);

            ctx.LogConsole(Loc("api_fs_fetch_ok", list.Length));
            ctx.RecordCall("dh.fetch_index", "", $"table({list.Length})");
            return luaTable;
        });

        // 4. dh.download(file) -> 返回文件内容字符串（找不到则返回 nil）
        dhTable["download"] = (Func<DynValue, DynValue>)(arg =>
        {
            if (arg == null || arg.Type != DataType.String || string.IsNullOrWhiteSpace(arg.String))
            {
                ctx.LogConsole(Loc("api_fs_dl_err_arg"));
                ctx.RecordCall("dh.download", "", "nil");
                return DynValue.Nil;
            }

            string fileName = arg.String.Trim();
            if (MockFiles.TryGetValue(fileName, out string rawContent))
            {
                string content = ResolveMockContent(rawContent);
                ctx.LogConsole(Loc("api_fs_dl_ok", fileName, content.Length));
                ctx.RecordCall("dh.download", fileName, "OK");
                return DynValue.NewString(content);
            }
            else
            {
                ctx.LogConsole(Loc("api_fs_dl_not_found", fileName));
                ctx.RecordCall("dh.download", fileName, "NOT_FOUND");
                return DynValue.Nil;
            }
        });

        // 5. dh.upload_loot(data) -> 回传数据并校验
        dhTable["upload_loot"] = (Func<DynValue, DynValue>)(arg =>
        {
            if (arg == null || arg.Type != DataType.String || string.IsNullOrWhiteSpace(arg.String))
            {
                ctx.LogConsole(Loc("api_up_err_empty"));
                ctx.RecordCall("dh.upload_loot", "", "false");
                return DynValue.False;
            }

            string payload = arg.String;
            bool isTargetLoot = payload.Contains("DH_LOOT_ROSTER_OK") || payload.Contains("EDU_INSIGHT_PILOT_B04");
            string shortArg = payload.Length > 24 ? payload.Substring(0, 24) + "..." : payload;

            if (isTargetLoot)
            {
                ctx.LogConsole(Loc("api_up_ok"));
                ctx.RecordCall("dh.upload_loot", shortArg, "true");
                return DynValue.True;
            }
            else
            {
                ctx.LogConsole(Loc("api_up_wrong_file"));
                ctx.RecordCall("dh.upload_loot", shortArg, "wrong_file");
                return DynValue.False;
            }
        });

        script.Globals["dh"] = dhTable;
    }
}