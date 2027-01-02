// === 外部函数与全局变量（全项目统一写在这里，子文件里不要重复写） ===
EXTERNAL add_affinity(char_id, delta)
EXTERNAL start_lua_task(task_id)
EXTERNAL trigger_event(event_id)
EXTERNAL recall(message_id)

VAR player_name = "Guest_9941"
VAR name_check_tag = "normal"
VAR is_story_mode = true

// === 引入群聊剧本 ===
INCLUDE Group/group_day1.ink

// === 引入各角色私聊剧本 ===
INCLUDE DM/dm_xor.ink
INCLUDE DM/dm_zephyr.ink
INCLUDE DM/dm_l6.ink
INCLUDE DM/dm_t0ast.ink
INCLUDE DM/dm_eli.ink
INCLUDE DM/dm_xp.ink
INCLUDE DM/dm_nyx.ink
INCLUDE DM/dm_4x4.ink