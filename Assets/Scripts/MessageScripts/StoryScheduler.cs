using System;
using System.Collections;
using UnityEngine;

public class StoryScheduler : MonoBehaviour
{
    public static StoryScheduler Instance { get; private set; }

    [Header("核心引用")]
    [SerializeField] private StoryBeatDatabaseSO beatDatabase;
    [SerializeField] private InkDialogueDriver dialogueDriver;

    [Header("剧情模式衔接参数")]
    [Tooltip("剧情模式下，上一段对话/任务彻底结束后，自动开启下一段的停顿秒数")]
    [SerializeField] private float overclockNextBeatDelay = 1.5f;
    [Tooltip("剧情模式下是否跳过非核心（isCoreBeat = false）的纯日常水群段")]
    [SerializeField] private bool skipNonCoreInOverclock = false;

    [Header("挂机模式轮询参数")]
    [Tooltip("挂机模式下检查现实系统时间的间隔（秒）")]
    [SerializeField] private float syncCheckInterval = 5f;

    private Coroutine _transitionCoroutine;
    private float _syncTimer;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (dialogueDriver != null)
        {
            dialogueDriver.OnKnotCompleted += HandleKnotCompleted;
        }

        // 延迟一帧确保 InkDialogueDriver 完成初始化后再由调度器接管推进
        StartCoroutine(BootSchedulerRoutine());
    }

    private void OnDestroy()
    {
        if (dialogueDriver != null)
        {
            dialogueDriver.OnKnotCompleted -= HandleKnotCompleted;
        }
    }

    private IEnumerator BootSchedulerRoutine()
    {
        yield return null;

        var save = SaveManager.CurrentSave;
        if (save == null) yield break;

        if (string.IsNullOrEmpty(save.saveCreatedDate))
        {
            save.saveCreatedDate = DateTime.Now.ToString("yyyy-MM-dd");
            SaveManager.AutoSave();
        }

        // 如果上次退出时正好卡在某段对话中间（或等待玩家回复/做任务），优先恢复现场
        if (!string.IsNullOrEmpty(save.currentActiveKnot) && dialogueDriver.HasPendingWork)
        {
            yield break;
        }

        // 否则评估下一段应该触发的节拍
        EvaluateNextBeat(isInitialBoot: true);
    }

    private void Update()
    {
        var save = SaveManager.CurrentSave;
        if (save == null || beatDatabase == null) return;

        // 挂机模式：周期性检查现实时间是否到达下一段预设触发点
        if (save.gameMode == "sync" && !dialogueDriver.IsBusy)
        {
            _syncTimer += Time.deltaTime;
            if (_syncTimer >= syncCheckInterval)
            {
                _syncTimer = 0f;
                EvaluateNextBeat(isInitialBoot: false);
            }
        }
    }

    /// <summary>
    /// 当 InkDialogueDriver 走到 -> END 且所有选项、Lua任务均已结清时触发
    /// </summary>
    private void HandleKnotCompleted(string finishedKnotName)
    {
        var save = SaveManager.CurrentSave;
        if (save == null || beatDatabase == null) return;

        // 标记该段落对应的 Beat 为已完成
        var matchedBeat = beatDatabase.beats.Find(b => b.knotName == finishedKnotName);
        if (matchedBeat != null && !save.completedBeatIds.Contains(matchedBeat.beatId))
        {
            save.completedBeatIds.Add(matchedBeat.beatId);
        }

        save.currentActiveKnot = "";
        SaveManager.AutoSave();

        // 剧情模式：只要过完一段对话和任务，短暂停顿后立刻衔接到下一段！
        if (save.gameMode == "overclock")
        {
            if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = StartCoroutine(TriggerNextOverclockBeatDelayed());
        }
    }

    private IEnumerator TriggerNextOverclockBeatDelayed()
    {
        yield return new WaitForSeconds(overclockNextBeatDelay);
        EvaluateNextBeat(isInitialBoot: false);
    }

    private void EvaluateNextBeat(bool isInitialBoot)
    {
        var save = SaveManager.CurrentSave;
        if (save == null || beatDatabase == null || dialogueDriver.IsBusy) return;

        bool isOverclock = (save.gameMode == "overclock");

        // 按顺序查找第一个尚未完成的节拍
        StoryBeatDatabaseSO.StoryBeatEntry nextBeat = null;
        foreach (var beat in beatDatabase.beats)
        {
            if (save.completedBeatIds.Contains(beat.beatId))
                continue;

            if (isOverclock && skipNonCoreInOverclock && !beat.isCoreBeat)
            {
                save.completedBeatIds.Add(beat.beatId);
                continue;
            }

            nextBeat = beat;
            break;
        }

        if (nextBeat == null)
        {
            Debug.Log("[StoryScheduler] 所有已配置的剧本节拍均已执行完毕！");
            return;
        }

        if (isOverclock)
        {
            // 剧情模式：无视现实时间限制，直接启动下一段
            StartBeat(nextBeat);
        }
        else
        {
            // 挂机模式：检查现实时间是否已到达该节拍的触发时刻
            if (HasReachedRealTimeTrigger(save.saveCreatedDate, nextBeat))
            {
                StartBeat(nextBeat);
            }
        }
    }

    private void StartBeat(StoryBeatDatabaseSO.StoryBeatEntry beat)
    {
        Debug.Log($"[StoryScheduler] 触发剧本节拍: {beat.beatId} -> Knot: {beat.knotName}");
        SaveManager.CurrentSave.currentActiveKnot = beat.knotName;
        SaveManager.AutoSave();

        dialogueDriver.StartKnot(beat.knotName);
    }

    private bool HasReachedRealTimeTrigger(string createdDateStr, StoryBeatDatabaseSO.StoryBeatEntry beat)
    {
        if (!DateTime.TryParse(createdDateStr, out DateTime baseDate))
            baseDate = DateTime.Today;

        // 计算目标触发的精确现实 DateTime
        DateTime targetDateTime = baseDate.Date
            .AddDays(beat.triggerDay - 1)
            .AddHours(beat.triggerHour)
            .AddMinutes(beat.triggerMinute);

        return DateTime.Now >= targetDateTime;
    }
}