using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using MoonSharp.Interpreter;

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

        // 后续关卡的函数（dh.fetch_index / dh.download / dh.scan_proc ...）
        // 直接在这里往下加即可

        script.Globals["dh"] = dhTable;
    }
}