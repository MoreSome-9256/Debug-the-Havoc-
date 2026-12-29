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
    [SerializeField] private string activeTaskId = "";     // 正在阻塞等待 Ink 的任务
    [SerializeField] private string monitoringTaskId = ""; // 已进入相关段落、开始实时给错误提示的任务

    // 任务校验完成后，通知 UI 显示提示或推进
    public event Action<string> OnTaskStarted;
    public event Action<string, TaskValidationResult> OnTaskEvaluated;

    // 校验器字典：key = taskId（与 Ink 的 ~ start_lua_task("xxx") 一致）
    private Dictionary<string, Func<string, LuaSandboxRunner.RunResult, TaskValidationResult>> _validators;

    // 各任务完成后默认跳转的 Ink knot（留空则从暂停处继续）
    private Dictionary<string, string> _nextKnots;

    // 记录“已提前完成任务”与“已完成任务”，防止重复触发
    private HashSet<string> _preCompletedTasks = new HashSet<string>();
    private HashSet<string> _finishedTasks = new HashSet<string>();

    public string ActiveTaskId => activeTaskId;
    public bool HasActiveTask => !string.IsNullOrEmpty(activeTaskId);

    // 进入某个 Ink 段落后，立刻开始“实时校验 + 报错提示”（但还不阻塞对话）
    private Dictionary<string, string> _knotToMonitorTask = new Dictionary<string, string>
    {
        { "lua_lesson_01_ping", "task_01_ping" },
        { "lua_lesson_02_banner", "task_02_banner" },
        { "level2_start", "task_03_fetch_index" },
        { "after_fetch_index", "task_04_filter" },
        { "task_05_about_function", "task_05_loot" },
        { "start_find_proof", "task_06_day1_final" }
    };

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
            InkDialogueDriver.Instance.OnKnotEntered -= HandleKnotEntered;
            InkDialogueDriver.Instance.OnKnotEntered += HandleKnotEntered;
        }
    }

    private void OnDestroy()
    {
        if (InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.OnLuaTaskRequested -= HandleTaskRequested;
            InkDialogueDriver.Instance.OnKnotEntered -= HandleKnotEntered;
        }
    }

    private void HandleKnotEntered(string knotName)
    {
        if (_knotToMonitorTask.TryGetValue(knotName, out string taskId))
        {
            if (!_finishedTasks.Contains(taskId) && !_preCompletedTasks.Contains(taskId))
            {
                monitoringTaskId = taskId;
                Debug.Log($"[LuaTaskManager] 进入段落 {knotName}，提前开启任务实时校验: {taskId}");
            }
        }
    }

    private void OnEnable()
    {
        if (InkDialogueDriver.Instance != null)
        {
            // InkDialogueDriver.Instance.OnLuaTaskRequested += HandleTaskRequested;
        }
    }

    private void OnDisable()
    {
        if (InkDialogueDriver.Instance != null)
        {
            // InkDialogueDriver.Instance.OnLuaTaskRequested -= HandleTaskRequested;
        }
    }

    private void RegisterTasks()
    {
        _validators = new Dictionary<string, Func<string, LuaSandboxRunner.RunResult, TaskValidationResult>>
        {
            { "task_01_ping", ValidateTask01Ping },
            { "task_02_banner", ValidateTask02Banner },
            { "task_03_fetch_index", ValidateTask03FetchIndex },
            { "task_04_filter", ValidateTask04Filter },
            { "task_05_loot", ValidateTask05Loot },
            { "task_06_day1_final", ValidateTask06Day1Final }
        };

        _nextKnots = new Dictionary<string, string>
        {
            { "task_01_ping", "lua_lesson_02_banner" },
            { "task_02_banner", "lua_lesson_02_done" },
            { "task_03_fetch_index", "start_task_04_intro" },
            { "task_04_filter", "task_05_about_function" },
            { "task_05_loot", "task_05_success" },
            { "task_06_day1_final", "task_06_finished" }
        };
    }

    private void HandleTaskRequested(string taskId)
    {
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

        activeTaskId = taskId;
        Debug.Log($"[LuaTaskManager] 收到 Ink 任务请求: {taskId}");
        OnTaskStarted?.Invoke(taskId);
    }

    public TaskValidationResult? EvaluateCurrentRun(string rawCode, LuaSandboxRunner.RunResult runResult)
    {
        // 优先用正在阻塞等待的任务；否则用当前段落正在监听的任务
        string targetTaskId = HasActiveTask ? activeTaskId : monitoringTaskId;
        if (string.IsNullOrEmpty(targetTaskId)) return null;
        if (!_validators.TryGetValue(targetTaskId, out var validator)) return null;

        var result = validator.Invoke(rawCode, runResult);
        OnTaskEvaluated?.Invoke(targetTaskId, result);

        if (result.IsPassed)
        {
            if (HasActiveTask && activeTaskId == targetTaskId)
            {
                // 正常完成：清除状态并推进 Ink 对话
                activeTaskId = "";
                monitoringTaskId = "";
                _finishedTasks.Add(targetTaskId);

                string nextKnot = _nextKnots.TryGetValue(targetTaskId, out var knot) && !string.IsNullOrEmpty(knot)
                    ? knot
                    : null;

                InkDialogueDriver.Instance?.CompleteLuaTask(nextKnot);
            }
            else
            {
                // 提前完成：缓存结果，等对话走到 start_lua_task 时直接跳过等待
                monitoringTaskId = "";
                _preCompletedTasks.Add(targetTaskId);
                Debug.Log($"[LuaTaskManager] 玩家提前完成了任务: {targetTaskId}，已缓存结果！");
            }
        }

        return result;
    }

    /// <summary>
    /// 统一本地化入口：从 Localization.csv 读取文案并格式化动态参数
    /// </summary>
    private static string Loc(string key, params object[] args)
    {
        string raw = LocalizationManager.GetText(key);
        return (args != null && args.Length > 0) ? string.Format(raw, args) : raw;
    }

    // ==================== 具体关卡校验 ====================

    private TaskValidationResult ValidateTask01Ping(string rawCode, LuaSandboxRunner.RunResult runResult)
    {
        if (!runResult.IsSuccess)
        {
            if (Regex.IsMatch(rawCode, @"(?<!\.)\bping\s*\("))
            {
                return TaskValidationResult.Fail(Loc("task_01_err_prefix"));
            }
            return TaskValidationResult.Fail(Loc("task_01_err_runtime"));
        }

        var pingCall = runResult.Context.CallLogs.FirstOrDefault(c => c.FunctionName == "dh.ping");
        if (string.IsNullOrEmpty(pingCall.FunctionName))
        {
            return TaskValidationResult.Fail(Loc("task_01_err_not_called"));
        }

        bool hasAssignment = Regex.IsMatch(rawCode, @"\b[a-zA-Z_]\w*\s*=\s*dh\.ping\s*\(");
        if (!hasAssignment)
        {
            return TaskValidationResult.Fail(Loc("task_01_err_no_assign"));
        }

        return TaskValidationResult.Pass(Loc("task_01_pass", pingCall.ReturnValue));
    }

    private TaskValidationResult ValidateTask02Banner(string rawCode, LuaSandboxRunner.RunResult runResult)
    {
        if (!runResult.IsSuccess)
        {
            if (rawCode.Contains("“") || rawCode.Contains("”") || rawCode.Contains("‘") || rawCode.Contains("’"))
            {
                return TaskValidationResult.Fail(Loc("task_02_err_cn_quote"));
            }

            if (Regex.IsMatch(rawCode, @"(?<!\.)\bwrite_banner\s*\("))
            {
                return TaskValidationResult.Fail(Loc("task_02_err_prefix"));
            }

            if (runResult.Output.Contains("attempt to concatenate"))
            {
                return TaskValidationResult.Fail(Loc("task_02_err_concat"));
            }

            return TaskValidationResult.Fail(Loc("task_02_err_runtime"));
        }

        var bannerCalls = runResult.Context.CallLogs.Where(c => c.FunctionName == "dh.write_banner").ToList();
        if (bannerCalls.Count == 0)
        {
            return TaskValidationResult.Fail(Loc("task_02_err_not_called"));
        }

        var successCall = bannerCalls.LastOrDefault(c => c.ReturnValue == "true");
        if (string.IsNullOrEmpty(successCall.FunctionName))
        {
            return TaskValidationResult.Fail(Loc("task_02_err_empty"));
        }

        bool usedPingTogether = runResult.Context.CallLogs.Any(c => c.FunctionName == "dh.ping")
                                && Regex.IsMatch(successCall.Args, @"\d+");
        if (usedPingTogether)
        {
            return TaskValidationResult.Pass(Loc("task_02_pass_bonus", successCall.Args));
        }

        return TaskValidationResult.Pass(Loc("task_02_pass", successCall.Args));
    }

    private TaskValidationResult ValidateTask03FetchIndex(string rawCode, LuaSandboxRunner.RunResult runResult)
    {
        if (!runResult.IsSuccess)
        {
            if (runResult.Output.Contains("'end' expected"))
            {
                return TaskValidationResult.Fail(Loc("task_03_err_end"));
            }

            if (runResult.Output.Contains("'do' expected"))
            {
                return TaskValidationResult.Fail(Loc("task_03_err_do"));
            }

            if (Regex.IsMatch(rawCode, @"(?<!\.)\bfetch_index\s*\("))
            {
                return TaskValidationResult.Fail(Loc("task_03_err_prefix"));
            }

            if (Regex.IsMatch(rawCode, @"\bipair\s*\("))
            {
                return TaskValidationResult.Fail(Loc("task_03_err_ipairs"));
            }

            if (runResult.Output.Contains("attempt to call a nil value"))
            {
                return TaskValidationResult.Fail(Loc("task_03_err_nil_call"));
            }

            return TaskValidationResult.Fail(Loc("task_03_err_runtime"));
        }

        bool calledFetch = runResult.Context.CallLogs.Any(c => c.FunctionName == "dh.fetch_index");
        if (!calledFetch)
        {
            return TaskValidationResult.Fail(Loc("task_03_err_not_called"));
        }

        bool hasForLoop = Regex.IsMatch(rawCode, @"\bfor\b.*\bin\b\s+i?pairs\s*\(");
        if (!hasForLoop)
        {
            return TaskValidationResult.Fail(Loc("task_03_err_no_loop"));
        }

        string output = runResult.Output ?? "";
        var expectedKeywords = DHApiLibrary.GetMockFileNames().ToList();
        int matchedCount = expectedKeywords.Count(k => output.Contains(k));

        if (matchedCount == 0)
        {
            return TaskValidationResult.Fail(Loc("task_03_err_no_print"));
        }

        if (matchedCount < 3)
        {
            return TaskValidationResult.Fail(Loc("task_03_err_partial"));
        }

        return TaskValidationResult.Pass(Loc("task_03_pass", matchedCount));
    }
    private TaskValidationResult ValidateTask04Filter(string rawCode, LuaSandboxRunner.RunResult runResult)
    {
        // 1. 先排查语法与运行时报错
        if (!runResult.IsSuccess)
        {
            if (rawCode.Contains("“") || rawCode.Contains("”") || rawCode.Contains("‘") || rawCode.Contains("’"))
            {
                return TaskValidationResult.Fail(Loc("task_04_err_cn_quote"));
            }

            if (runResult.Output.Contains("'end' expected"))
            {
                return TaskValidationResult.Fail(Loc("task_04_err_end"));
            }

            if (runResult.Output.Contains("'then' expected"))
            {
                return TaskValidationResult.Fail(Loc("task_04_err_then"));
            }

            if (Regex.IsMatch(rawCode, @"\bstring_find\b|\bstringfind\b|\bfind\s*\(\s*item"))
            {
                return TaskValidationResult.Fail(Loc("task_04_err_string_find"));
            }

            return TaskValidationResult.Fail(Loc("task_04_err_runtime"));
        }

        // 2. 检查是否调用了 dh.fetch_index()
        bool calledFetch = runResult.Context.CallLogs.Any(c => c.FunctionName == "dh.fetch_index");
        if (!calledFetch)
        {
            return TaskValidationResult.Fail(Loc("task_04_err_not_called"));
        }

        // 3. 检查是否保留了 for 循环
        bool hasForLoop = Regex.IsMatch(rawCode, @"\bfor\b.*\bin\b\s+i?pairs\s*\(");
        if (!hasForLoop)
        {
            return TaskValidationResult.Fail(Loc("task_04_err_no_loop"));
        }

        // 4. 检查是否写了 if ... string.find(...)（宽容匹配，不死卡变量名和打印前缀文案）
        bool hasIfFilter = Regex.IsMatch(rawCode, @"\bif\b[\s\S]*\bstring\.find\s*\(");
        if (!hasIfFilter)
        {
            return TaskValidationResult.Fail(Loc("task_04_err_no_filter"));
        }

        // 5. 核心输出校验：控制台里必须出现目标文件，且不能混入其他无关文件
        const string targetFile = "aetheredu_roster_sync_b04.csv";
        string output = runResult.Output ?? "";

        bool hasTarget = output.Contains(targetFile);
        bool hasUnrelatedFile = DHApiLibrary.GetMockFileNames()
            .Any(name => name != targetFile && output.Contains(name));

        if (!hasTarget)
        {
            return TaskValidationResult.Fail(Loc("task_04_err_no_target"));
        }

        if (hasUnrelatedFile)
        {
            return TaskValidationResult.Fail(Loc("task_04_err_not_filtered_out"));
        }

        // 6. 全部通过
        return TaskValidationResult.Pass(Loc("task_04_pass", targetFile));
    }
    private TaskValidationResult ValidateTask05Loot(string rawCode, LuaSandboxRunner.RunResult runResult)
    {
        // 1. 先排查语法与运行时报错
        if (!runResult.IsSuccess)
        {
            if (rawCode.Contains("“") || rawCode.Contains("”") || rawCode.Contains("‘") || rawCode.Contains("’"))
            {
                return TaskValidationResult.Fail(Loc("task_05_err_cn_quote"));
            }

            if (runResult.Output.Contains("'end' expected"))
            {
                return TaskValidationResult.Fail(Loc("task_05_err_end"));
            }

            if (runResult.Output.Contains("'then' expected"))
            {
                return TaskValidationResult.Fail(Loc("task_05_err_then"));
            }

            if (Regex.IsMatch(rawCode, @"(?<!\.)\bdownload\s*\("))
            {
                return TaskValidationResult.Fail(Loc("task_05_err_prefix_download"));
            }

            if (Regex.IsMatch(rawCode, @"(?<!\.)\bupload_loot\s*\("))
            {
                return TaskValidationResult.Fail(Loc("task_05_err_prefix_upload"));
            }

            return TaskValidationResult.Fail(Loc("task_05_err_runtime"));
        }

        var logs = runResult.Context.CallLogs;

        // 2. 检查是否调用了 dh.fetch_index()
        bool calledFetch = logs.Any(c => c.FunctionName == "dh.fetch_index");
        if (!calledFetch)
        {
            return TaskValidationResult.Fail(Loc("task_05_err_not_fetched"));
        }

        // 3. 检查是否保留了 for 循环
        bool hasForLoop = Regex.IsMatch(rawCode, @"\bfor\b.*\bin\b\s+i?pairs\s*\(");
        if (!hasForLoop)
        {
            return TaskValidationResult.Fail(Loc("task_05_err_no_loop"));
        }

        // 4. 检查 dh.download() 是否调用且命中了目标文件
        const string targetFile = "aetheredu_roster_sync_b04.csv";
        var downloadCalls = logs.Where(c => c.FunctionName == "dh.download").ToList();
        if (downloadCalls.Count == 0)
        {
            return TaskValidationResult.Fail(Loc("task_05_err_no_download"));
        }

        bool downloadedTarget = downloadCalls.Any(c => c.Args == targetFile && c.ReturnValue == "OK");
        if (!downloadedTarget)
        {
            return TaskValidationResult.Fail(Loc("task_05_err_download_wrong"));
        }

        // 5. 检查 dh.upload_loot() 调用与结果
        var uploadCalls = logs.Where(c => c.FunctionName == "dh.upload_loot").ToList();
        if (uploadCalls.Count == 0)
        {
            return TaskValidationResult.Fail(Loc("task_05_err_no_upload"));
        }

        bool uploadedTarget = uploadCalls.Any(c => c.ReturnValue == "true");
        if (!uploadedTarget)
        {
            // 常见新手坑：直接把文件名 item 传给了 upload_loot
            bool passedFilename = uploadCalls.Any(c => c.Args.Contains(".csv") || c.Args.Contains(".log") || c.Args.Contains(".json"));
            if (passedFilename)
            {
                return TaskValidationResult.Fail(Loc("task_05_err_upload_filename"));
            }

            return TaskValidationResult.Fail(Loc("task_05_err_upload_wrong"));
        }

        // 6. 全部通过
        return TaskValidationResult.Pass(Loc("task_05_pass"));
    }
    private TaskValidationResult ValidateTask06Day1Final(string rawCode, LuaSandboxRunner.RunResult runResult)
    {
        // 1. 语法与运行时报错
        if (!runResult.IsSuccess)
        {
            if (rawCode.Contains("“") || rawCode.Contains("”") || rawCode.Contains("‘") || rawCode.Contains("’"))
            {
                return TaskValidationResult.Fail(Loc("task_06_err_cn_quote"));
            }

            if (runResult.Output.Contains("'end' expected"))
            {
                return TaskValidationResult.Fail(Loc("task_06_err_end"));
            }

            if (runResult.Output.Contains("'then' expected"))
            {
                return TaskValidationResult.Fail(Loc("task_06_err_then"));
            }

            if (Regex.IsMatch(rawCode, @"(?<!\.)\bdownload\s*\("))
            {
                return TaskValidationResult.Fail(Loc("task_06_err_prefix_download"));
            }

            if (Regex.IsMatch(rawCode, @"(?<!\.)\bupload_loot\s*\("))
            {
                return TaskValidationResult.Fail(Loc("task_06_err_prefix_upload"));
            }

            return TaskValidationResult.Fail(Loc("task_06_err_runtime"));
        }

        var logs = runResult.Context.CallLogs;

        // 2. 检查是否调用了 dh.fetch_index()
        if (!logs.Any(c => c.FunctionName == "dh.fetch_index"))
        {
            return TaskValidationResult.Fail(Loc("task_06_err_not_fetched"));
        }

        // 3. 检查是否使用了 for 循环
        if (!Regex.IsMatch(rawCode, @"\bfor\b.*\bin\b\s+i?pairs\s*\("))
        {
            return TaskValidationResult.Fail(Loc("task_06_err_no_loop"));
        }

        // 4. 检查 dh.download()：必须命中目标文件，且不能顺手下载其他无关文件
        const string targetFile = "edu_insight_pilot_b04_review.md";
        var downloadCalls = logs.Where(c => c.FunctionName == "dh.download").ToList();
        if (downloadCalls.Count == 0)
        {
            return TaskValidationResult.Fail(Loc("task_06_err_no_download"));
        }

        bool downloadedTarget = downloadCalls.Any(c => c.Args == targetFile && c.ReturnValue == "OK");
        if (!downloadedTarget)
        {
            return TaskValidationResult.Fail(Loc("task_06_err_wrong_file"));
        }

        bool downloadedOthers = downloadCalls.Any(c => c.Args != targetFile && c.ReturnValue == "OK");
        if (downloadedOthers)
        {
            return TaskValidationResult.Fail(Loc("task_06_err_too_many"));
        }

        // 5. 检查 dh.upload_loot() 调用与结果
        var uploadCalls = logs.Where(c => c.FunctionName == "dh.upload_loot").ToList();
        if (uploadCalls.Count == 0)
        {
            return TaskValidationResult.Fail(Loc("task_06_err_no_upload"));
        }

        bool uploadedTarget = uploadCalls.Any(c => c.ReturnValue == "true");
        if (!uploadedTarget)
        {
            bool passedFilename = uploadCalls.Any(c =>
                c.Args.Contains(".md") || c.Args.Contains(".csv") || c.Args.Contains(".log") || c.Args.Contains(".json"));
            if (passedFilename)
            {
                return TaskValidationResult.Fail(Loc("task_06_err_upload_filename"));
            }

            return TaskValidationResult.Fail(Loc("task_06_err_upload_wrong"));
        }

        // 6. 全部通过
        return TaskValidationResult.Pass(Loc("task_06_pass"));
    }
}