using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// 任务校验结果
/// </summary>
public struct TaskValidationResult
{
    public bool IsPassed;
    public string Feedback;

    public static TaskValidationResult Pass(string feedback) =>
        new TaskValidationResult { IsPassed = true, Feedback = feedback };

    public static TaskValidationResult Fail(string feedback) =>
        new TaskValidationResult { IsPassed = false, Feedback = feedback };
}

/// <summary>
/// 负责管理当前激活的 Lua 任务、执行校验，并与 InkDialogueDriver 闭环对接
/// </summary>
public class LuaTaskManager : MonoBehaviour
{
    public static LuaTaskManager Instance { get; private set; }

    [Header("当前任务状态（调试可见）")]
    [SerializeField] private string activeTaskId = "";

    // 任务校验完成后，通知 UI 显示提示或推进
    public event Action<string> OnTaskStarted;
    public event Action<string, TaskValidationResult> OnTaskEvaluated;

    // 校验器字典：key = taskId（与 Ink 的 ~ start_lua_task("xxx") 一致）
    private Dictionary<string, Func<string, LuaSandboxRunner.RunResult, TaskValidationResult>> _validators;

    // 各任务完成后默认跳转的 Ink knot（留空则从暂停处继续）
    private Dictionary<string, string> _nextKnots;

    // 1. 新增一个记录“已提前完成任务”的集合
    private HashSet<string> _preCompletedTasks = new HashSet<string>();
    private HashSet<string> _finishedTasks = new HashSet<string>(); // 防止重复触发

    public string ActiveTaskId => activeTaskId;
    public bool HasActiveTask => !string.IsNullOrEmpty(activeTaskId);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        RegisterTasks();
    }

    private void Start()
    {
        if (InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.OnLuaTaskRequested -= HandleTaskRequested;
            InkDialogueDriver.Instance.OnLuaTaskRequested += HandleTaskRequested;
            Debug.Log("[LuaTaskManager] 订阅成功");
        }
        else
        {
            Debug.LogError("[LuaTaskManager] 找不到 InkDialogueDriver.Instance");
        }
    }

    private void OnEnable()
    {
        if (InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.OnLuaTaskRequested += HandleTaskRequested;
        }
    }

    private void OnDisable()
    {
        if (InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.OnLuaTaskRequested -= HandleTaskRequested;
        }
    }

    private void RegisterTasks()
    {
        _validators = new Dictionary<string, Func<string, LuaSandboxRunner.RunResult, TaskValidationResult>>
        {
            { "task_01_ping", ValidateTask01Ping },
            { "task_02_banner", ValidateTask02Banner }
        };

        _nextKnots = new Dictionary<string, string>
        {
            // 如果剧本里紧接着写了任务完成后的节点名，填在这里；
            // 目前剧本在 -> END 暂停，填好后续 knot 名即可自动跳转
            { "task_01_ping", "lua_lesson_02_banner" },
            { "task_02_banner", "lua_lesson_02_done" }
        };
    }

    // 2. 收到 Ink 的 ~ start_lua_task("task_01_ping") 时
    private void HandleTaskRequested(string taskId)
    {
        // 如果玩家在对话播完前就已经提前跑通了！
        if (_preCompletedTasks.Contains(taskId))
        {
            _preCompletedTasks.Remove(taskId);
            _finishedTasks.Add(taskId);
            activeTaskId = "";

            string nextKnot = _nextKnots.TryGetValue(taskId, out var knot) && !string.IsNullOrEmpty(knot)
                ? knot
                : null;

            Debug.Log($"[LuaTaskManager] 检测到任务 {taskId} 已提前完成，直接跳过等待并推进对话 -> {nextKnot ?? "继续"}");

            if (InkDialogueDriver.Instance != null)
            {
                InkDialogueDriver.Instance.CompleteLuaTask(nextKnot);
            }
            return;
        }

        // 正常情况：对话暂停，等待玩家跑通
        activeTaskId = taskId;
        Debug.Log($"[LuaTaskManager] 收到 Ink 任务请求: {taskId}");
        OnTaskStarted?.Invoke(taskId);
    }

    // 3. 玩家点 RUN 后调用（去掉原先“没有 HasActiveTask 就直接 return null”的限制）
    public TaskValidationResult? EvaluateCurrentRun(string rawCode, LuaSandboxRunner.RunResult runResult)
    {
        // 情况 A：当前正卡在某个任务上 -> 正常校验并推进
        if (HasActiveTask)
        {
            if (!_validators.TryGetValue(activeTaskId, out var validator)) return null;

            var result = validator.Invoke(rawCode, runResult);
            OnTaskEvaluated?.Invoke(activeTaskId, result);

            if (result.IsPassed)
            {
                string finishedTaskId = activeTaskId;
                activeTaskId = "";
                _finishedTasks.Add(finishedTaskId);

                string nextKnot = _nextKnots.TryGetValue(finishedTaskId, out var knot) && !string.IsNullOrEmpty(knot)
                    ? knot
                    : null;

                if (InkDialogueDriver.Instance != null)
                {
                    InkDialogueDriver.Instance.CompleteLuaTask(nextKnot);
                }
            }
            return result;
        }

        // 情况 B：对话还没走到 start_lua_task -> 悄悄检查玩家是不是提前把某关跑通了
        foreach (var kvp in _validators)
        {
            string taskId = kvp.Key;
            if (_finishedTasks.Contains(taskId) || _preCompletedTasks.Contains(taskId)) continue;

            var result = kvp.Value.Invoke(rawCode, runResult);
            if (result.IsPassed)
            {
                _preCompletedTasks.Add(taskId);
                Debug.Log($"[LuaTaskManager] 玩家提前完成了任务: {taskId}，已缓存结果！");
                OnTaskEvaluated?.Invoke(taskId, result); // 也可以直接播一下 PASS 动效
                return result;
            }
        }

        return null;
    }

    // ==================== 具体关卡校验 ====================

    private TaskValidationResult ValidateTask01Ping(string rawCode, LuaSandboxRunner.RunResult runResult)
    {
        // 1. 先排查运行报错
        if (!runResult.IsSuccess)
        {
            // 零基础常见错误：忘了加 dh. 前缀
            if (Regex.IsMatch(rawCode, @"(?<!\.)\bping\s*\("))
            {
                return TaskValidationResult.Fail("[TASK] 好像漏掉前缀啦！用工具函数时要加上 dh. ，试试写成 dh.ping()");
            }
            return TaskValidationResult.Fail("[TASK] 代码运行报错了，先检查一下红色提示吧。");
        }

        // 2. 检查运行时轨迹里是否真的调用了 dh.ping()
        var pingCall = runResult.Context.CallLogs.FirstOrDefault(c => c.FunctionName == "dh.ping");
        if (string.IsNullOrEmpty(pingCall.FunctionName))
        {
            return TaskValidationResult.Fail("[TASK] 还没检测到 dh.ping() 的调用哦，去代码里加上它再运行一次吧！");
        }

        // 3. 检查是否用变量接住了返回值（不卡死变量名，只要有赋值符号即可，如 local delay = dh.ping()）
        bool hasAssignment = Regex.IsMatch(rawCode, @"\b[a-zA-Z_]\w*\s*=\s*dh\.ping\s*\(");
        if (!hasAssignment)
        {
            return TaskValidationResult.Fail("[TASK] dh.ping() 已经跑通了！不过别忘了用变量把它返回的延迟接住哦，比如：local delay = dh.ping()");
        }

        return TaskValidationResult.Pass($"[TASK PASS] 节点连通成功！当前延迟: {pingCall.ReturnValue}ms");
    }

    private TaskValidationResult ValidateTask02Banner(string rawCode, LuaSandboxRunner.RunResult runResult)
    {
        // 1. 先排查运行/语法报错
        if (!runResult.IsSuccess)
        {
            // 高频新手坑 A：用了中文全角引号 “ ” 或 ‘’
            if (rawCode.Contains("“") || rawCode.Contains("”") || rawCode.Contains("‘") || rawCode.Contains("’"))
            {
                return TaskValidationResult.Fail("[TASK] 检测到中文引号啦！代码里的字符串必须用英文半角双引号 \" \" 包起来哦。");
            }

            // 高频新手坑 B：忘了加 dh. 前缀
            if (Regex.IsMatch(rawCode, @"(?<!\.)\bwrite_banner\s*\("))
            {
                return TaskValidationResult.Fail("[TASK] 好像漏掉前缀啦！记得写成 dh.write_banner(\"你的内容\")");
            }

            // 高频新手坑 C：字符串拼接漏了点，或者括号里没加引号写了个裸英文词
            if (runResult.Output.Contains("attempt to concatenate"))
            {
                return TaskValidationResult.Fail("[TASK] 用 .. 拼接时，记得确保被拼的变量已经有值了（比如先运行 local delay = dh.ping()）。");
            }

            return TaskValidationResult.Fail("[TASK] 代码运行报错了，先检查一下红色提示（常见原因：漏了英文双引号或右括号）吧。");
        }

        // 2. 检查运行时轨迹里是否真的调用了 dh.write_banner()
        var bannerCalls = runResult.Context.CallLogs.Where(c => c.FunctionName == "dh.write_banner").ToList();
        if (bannerCalls.Count == 0)
        {
            return TaskValidationResult.Fail("[TASK] 还没检测到 dh.write_banner() 的调用哦，去试试往测试面板上留句话吧！");
        }

        // 3. 检查是否至少有一次成功写入（排除传了空参/空字符串的情况）
        var successCall = bannerCalls.LastOrDefault(c => c.ReturnValue == "true");
        if (string.IsNullOrEmpty(successCall.FunctionName))
        {
            return TaskValidationResult.Fail("[TASK] dh.write_banner() 括号里不能留空哦，至少写点什么再运行吧！");
        }

        // 4. 彩蛋反馈：如果玩家真的把 dh.ping() 的 delay 拼上去了（结果里带数字），额外夸一句
        bool usedPingTogether = runResult.Context.CallLogs.Any(c => c.FunctionName == "dh.ping")
                                && Regex.IsMatch(successCall.Args, @"\d+");
        if (usedPingTogether)
        {
            return TaskValidationResult.Pass($"[TASK PASS] 写入成功（还顺手带上了延迟数据，很酷哦！）-> \"{successCall.Args}\"");
        }

        return TaskValidationResult.Pass($"[TASK PASS] 写入权限验证通过！面板已显示: \"{successCall.Args}\"");
    }
}