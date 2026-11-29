using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StoryBeatDatabase", menuName = "DH/Story Beat Database")]
public class StoryBeatDatabaseSO : ScriptableObject
{
    [Serializable]
    public class StoryBeatEntry
    {
        [Tooltip("唯一节拍ID，如 beat_01_intro")]
        public string beatId;

        [Tooltip("对应 .ink 文件里的 === knot_name === 名称")]
        public string knotName;

        [Tooltip("是否为主线核心段（剧情模式下可选择是否跳过非核心闲聊段）")]
        public bool isCoreBeat = true;

        [Header("挂机模式 (Sync) 现实触发时间")]
        [Tooltip("建档当天为 Day 1，次日为 Day 2，以此类推")]
        [Min(1)] public int triggerDay = 1;
        [Range(0, 23)] public int triggerHour = 9;
        [Range(0, 59)] public int triggerMinute = 0;
    }

    public List<StoryBeatEntry> beats = new List<StoryBeatEntry>();
}