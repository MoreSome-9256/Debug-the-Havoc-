EXTERNAL add_affinity(char_id, delta)
EXTERNAL start_lua_task(task_id)
EXTERNAL trigger_event(event_id)

=== start ===
// 1. 大群开场 + 测试撤回 + 测试“正在输入”
# channel: group_dh
# speaker: zephyr
# typing: 1.2
# delay: 0.6
# loc: ch01_001
欢迎新人！刚拉进群就能赶上今晚的硬仗，运气不错嘛。

# speaker: t0ast
# id: msg_t0ast_slip
# typing: 1.5
# delay: 0.8
# loc: ch01_002
别废话了，刚拿到的内网密码是 Admin@2026_Prod——

// 撤回上面那条发错的密码
# recall: msg_t0ast_slip
# delay: 0.5

# speaker: t0ast
# typing: 1.0
# delay: 0.6
# loc: ch01_003
……手滑发错频道了，当没看见。

// 2. 测试私聊首次弹出（侧边栏会自动弹出 zephyr 头像并排在群聊下方！）
# channel: zephyr
# speaker: zephyr
# typing: 1.5
# delay: 0.6
# loc: ch01_004
私聊说。帮我个忙，大群里人多眼杂，把附件里的十六进制密钥异或解出来。

// 3. 测试分支选项（标准写法：标签跟在 [] 后面）
* [没问题，发我端口和数据] # loc: ch01_opt_1
    ~ add_affinity("zephyr", 5)
    # channel: zephyr
    # speaker: zephyr
    # delay: 0.8
    # loc: ch01_005
    够爽快，终端权限推给你了，写个 Lua 脚本跑一下。
    ~ start_lua_task("task_01_xor")
    -> DONE

* [你刚才也在看吧？] # loc: ch01_opt_2
    ~ add_affinity("t0ast", 5)
    # channel: zephyr
    # speaker: zephyr
    # delay: 0.8
    # loc: ch01_006
    哈哈哈哈被抓包了！算我一份，有不懂的随时问我。
    -> END