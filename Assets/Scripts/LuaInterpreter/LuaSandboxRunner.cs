using System;
using System.Text;
using UnityEngine;
using MoonSharp.Interpreter;

public class LuaSandboxRunner
{
    private StringBuilder _outputBuffer = new StringBuilder();

    public struct RunResult
    {
        public bool IsSuccess;
        public string Output;
    }

    public RunResult Execute(string code)
    {
        _outputBuffer.Clear();

        try
        {
            // 1. 使用软沙盒预设：保留基础语法、表、字符串、数学库，屏蔽 IO/OS 等危险操作
            Script script = new Script(CoreModules.Preset_SoftSandbox);

            // 2. 重定向 Lua 的 print() 到我们的 StringBuilder
            script.Options.DebugPrint = msg =>
            {
                _outputBuffer.AppendLine(msg);
            };

            // 3. 挂载 dh 命名空间和首个测试函数 dh.ping()
            Table dhTable = new Table(script);
            dhTable["ping"] = (Func<string, int>)(target =>
            {
                string dest = string.IsNullOrEmpty(target) ? "dh-gateway.local" : target;
                int latency = UnityEngine.Random.Range(18, 65);
                _outputBuffer.AppendLine($"[DH-NET] PING {dest} ... {latency}ms");
                return latency;
            });
            script.Globals["dh"] = dhTable;

            // 4. 执行玩家代码
            script.DoString(code);

            return new RunResult
            {
                IsSuccess = true,
                Output = _outputBuffer.Length > 0
                    ? _outputBuffer.ToString().TrimEnd()
                    : "[OK] 执行完成（无输出）"
            };
        }
        catch (SyntaxErrorException ex)
        {
            return new RunResult
            {
                IsSuccess = false,
                Output = $"[语法错误] {ex.DecoratedMessage}"
            };
        }
        catch (ScriptRuntimeException ex)
        {
            return new RunResult
            {
                IsSuccess = false,
                Output = $"[运行错误] {ex.DecoratedMessage}"
            };
        }
        catch (Exception ex)
        {
            return new RunResult
            {
                IsSuccess = false,
                Output = $"[系统异常] {ex.Message}"
            };
        }
    }
}