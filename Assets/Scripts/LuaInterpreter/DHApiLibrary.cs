using MoonSharp.Interpreter;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static UnityEditor.Timeline.TimelinePlaybackControls;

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
    // 模拟当前目标节点上的文件目录与内容
    private static readonly Dictionary<string, string> MockFiles = new Dictionary<string, string>
{
    { "sys_boot.log", "[INFO] Kernel initialized at 04:12:08\n[INFO] Mounting /var/www..." },
    { "cache_tmp_01.dat", "0x4F 0x91 0x00 0x1A ... (garbage bytes)" },
    { "readme_old.txt", "TODO: migrate legacy portal before Friday." },
    { "student_roster_final.csv", "ID,NAME,CLASS\n202601,Lin,3-2\n202602,Zhou,3-2\n[SECRET_FLAG: DH_LOOT_ROSTER_OK]" },
    { "nginx_access.log", "192.168.1.44 - GET /index.html 200" }
};
    /// <summary>
    /// 向 MoonSharp 的 Script 实例中注册 dh.* 全局表
    /// </summary>
    public static void Register(Script script, LuaRunContext ctx)
    {
        Table dhTable = new Table(script);

        // 1. dh.ping(target) -> int (延迟毫秒数)
        // 支持不传参（默认 ping 组织网关），也支持传入自定义节点地址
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
                ctx.LogConsole("[DH-POST] 写入失败：内容不能为空");
                ctx.RecordCall("dh.write_banner", "(empty)", "false");
                return false;
            }

            // 防止玩家写死循环灌爆控制台
            if (ctx.WrittenBanners.Count >= 5)
            {
                ctx.LogConsole("[DH-POST] 写入频率受限：单次最多写入 5 条");
                return false;
            }

            ctx.WrittenBanners.Add(msg);
            ctx.LogConsole($"[DH-POST] 已向测试节点状态板写入 -> \"{msg}\"");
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

            // MoonSharp 里创建 Lua 数组（ipairs 可以直接遍历）
            var luaTable = DynValue.NewTable(script, list);

            ctx.LogConsole($"[DH-FS] fetch_index() -> 返回了 {list.Length} 个文件条目");
            ctx.RecordCall("dh.fetch_index", "", $"table({list.Length})");
            return luaTable;
        });

        // 4. dh.download(file) -> 返回文件内容字符串（找不到则返回 nil）
        dhTable["download"] = (Func<DynValue, DynValue>)(arg =>
        {
            if (arg == null || arg.Type != DataType.String || string.IsNullOrWhiteSpace(arg.String))
            {
                ctx.LogConsole("[DH-FS] 下载失败：dh.download(file) 需要传入字符串文件名");
                ctx.RecordCall("dh.download", "", "nil");
                return DynValue.Nil;
            }

            string fileName = arg.String.Trim();
            if (MockFiles.TryGetValue(fileName, out string content))
            {
                ctx.LogConsole($"[DH-FS] 下载成功: \"{fileName}\" ({content.Length} bytes)");
                ctx.RecordCall("dh.download", fileName, "OK");
                return DynValue.NewString(content);
            }
            else
            {
                ctx.LogConsole($"[DH-FS] 目标不存在: \"{fileName}\"，检查文件名是否正确？");
                ctx.RecordCall("dh.download", fileName, "NOT_FOUND");
                return DynValue.Nil;
            }
        });

        // 5. dh.upload_loot(data) -> 回传数据并校验
        dhTable["upload_loot"] = (Func<DynValue, DynValue>)(arg =>
        {
            if (arg == null || arg.Type != DataType.String || string.IsNullOrWhiteSpace(arg.String))
            {
                ctx.LogConsole("[DH-UP] 回传失败：传入的数据为空");
                ctx.RecordCall("dh.upload_loot", "", "false");
                return DynValue.False;
            }

            string payload = arg.String;
            bool isTargetLoot = payload.Contains("DH_LOOT_ROSTER_OK");
            string shortArg = payload.Length > 24 ? payload.Substring(0, 24) + "..." : payload;

            if (isTargetLoot)
            {
                ctx.LogConsole("[DH-UP] 战利品校验通过，已成功回传！");
                ctx.RecordCall("dh.upload_loot", shortArg, "true");
                return DynValue.True;
            }
            else
            {
                ctx.LogConsole("[DH-UP] 收到数据，但似乎不是我们需要的目标文件。");
                ctx.RecordCall("dh.upload_loot", shortArg, "wrong_file");
                return DynValue.False;
            }
        });

        script.Globals["dh"] = dhTable;
    }
}