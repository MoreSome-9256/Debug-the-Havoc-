using System;
using MoonSharp.Interpreter;

public class LuaSandboxRunner
{
    // 可选事件：当玩家代码通过 dh.send_chat() 发消息时抛出，供群聊系统监听
    public event Action<string> OnChatMessageSent;

    public struct RunResult
    {
        public bool IsSuccess;
        public string Output;
        public LuaRunContext Context;
    }

    public RunResult Execute(string code)
    {
        var ctx = new LuaRunContext();

        try
        {
            // 软沙盒：屏蔽 IO/OS 等危险模块
            Script script = new Script(CoreModules.Preset_SoftSandbox);

            // 重定向 print()
            script.Options.DebugPrint = msg => ctx.LogConsole(msg);

            // 注册 dh.* 函数库
            DHApiLibrary.Register(script, ctx);

            // 执行玩家代码
            script.DoString(code);


            string finalOutput = ctx.ConsoleOutput.Length > 0
                ? ctx.ConsoleOutput.ToString().TrimEnd()
                : "[OK] 执行完成（无输出）";

            return new RunResult
            {
                IsSuccess = true,
                Output = finalOutput,
                Context = ctx
            };
        }
        catch (SyntaxErrorException ex)
        {
            return new RunResult
            {
                IsSuccess = false,
                Output = $"[语法错误] {ex.DecoratedMessage}",
                Context = ctx
            };
        }
        catch (ScriptRuntimeException ex)
        {
            return new RunResult
            {
                IsSuccess = false,
                Output = $"[运行错误] {ex.DecoratedMessage}",
                Context = ctx
            };
        }
        catch (Exception ex)
        {
            return new RunResult
            {
                IsSuccess = false,
                Output = $"[系统异常] {ex.Message}",
                Context = ctx
            };
        }
    }
}