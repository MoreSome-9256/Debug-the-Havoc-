EXTERNAL add_affinity(char_id, delta)
EXTERNAL start_lua_task(task_id)
EXTERNAL trigger_event(event_id)
EXTERNAL recall(message_id)

=== ch01_01_intro ===
@group_dh
system: Guest_9941 加入了频道 #this_is_dh
zephyr: 哟！！来了来了！！
zephyr[async]: 神速啊朋友，4x4刚把新改的路由节点搭好你就连进来了？
xor[async]: 哦哦哦居然来新人了吗？！( •̀ ω •́ )✧
xor: [sticker:error_happy]
l6: ……他这次找的外包测试员连个正经 ID 都没设？直接顶着默认访客号就进来了？
zephyr: 大神都这样，返璞归真懂不懂！
zephyr: 别理他，那家伙写他那个意识流独立游戏写魔怔了，看谁都像 NPC
zephyr: 我是Zephyr，这摊子的主理人
l6: 主理人还在追我（
zephyr: 闲话少说，4x4应该跟你说过报酬了吧？虽然是按单结，但只要活漂亮，我们绝不亏待，加密货币秒到账！

* [等等，你们是不是认错人了？我不认识4x4啊]
    zephyr: 懂懂懂，保密协议嘛！
    zephyr: 装作“不小心路过的普通网友”是基本职业素养，4x4 调教得真好
    zephyr: 不过放心，这里都是自己人，不用再演辣
    -> intro_gate_check

* [……你们这个ARG的实时聊天室做得挺逼真啊，是接了大模型吗？]
    zephyr[async]: ……ARG？大模型？
    xor[async=0.8]: 哦对的对的！这里是ARG同好交流群！欢迎(☆▽☆)
    l6: ^v^你能别再搅浑水了吗。。。
    -> intro_gate_check

= intro_gate_check
l6: 喂。。。你们看新人进来的网关日志——from: dh.real/puzzle_stage3_fallback
l6: 这根本不是 4x4 给外包测试员开的专用直连端口啊，这是咱们去年顺手塞在解谜网站底下的那个废弃访客通道！
zephyr: ……
zephyr: 蛤？
xor: 哇哦，居然真有人把那个无人问津的像素猫谜题给解完了？好厉害！(ﾉ>ω<)ﾉ
zephyr: 不对啊，那4x4找的人呢？？
system: 4x4 上线
4x4: 人来不了。
4x4: 航班延误，失联。
system: 4x4 离线
zephyr[async]: ……
l6[async=0.3]: ……
xor[async=0.3]: sos哈哈哈哈哈哈哈哈哈哈哈哈
xor: Zephyr君对着纯路人单方面输出了半天加密货币报酬和保密协议哦(⁄ ⁄•⁄ω⁄•⁄ ⁄)
zephyr: 啊这这这，这是技术性失误！纯属技术性失误！
l6: 行了，既然是误闯进来的普通网友，赶紧把端口封了让人家走吧，别把人卷进麻烦里

* [等等，所以你们不是arg策划？你们是真的黑客？！]
    zephyr[id=z_hacker_slip]: 我们当然是黑客！
    ~ recall("z_hacker_slip")
    zephyr: 咳，没有这种事情，我们是网络安全兴趣小组
    xor: [sticker:error_lol]
    l6: [sticker:error_speechless]
    l6: 你知道得越少越安全。听我的，现在关掉终端，把电脑缓存清了，就当无事发生（）
    -> intro_recruited

* [别踢我啊！我好不容易才解开那三道谜题进来的，你们刚才说的外援活儿我不能接吗？]
    l6: 你心真大，这可不是在 Steam 上玩模拟黑客游戏，搞不好是要吃局子饭的
    xor: 哎呀 L6 你别老把气氛搞得这么严肃嘛（笑
    xor: 人家连 dh.real 的三道锁都能解开，脑子肯定比某位写代码写到秃头的独立游戏制作人好使多啦~
    l6: 你说谁秃头呢？！
    -> intro_recruited

= intro_recruited
zephyr: 等等
zephyr: L6先别急着踢人！
zephyr: 这几天大家都挺忙，你看，你得赶游戏发售的ddl，t0ast 在盯主线路防追踪，Eli被Marcus叫走了，Nyx在出外勤
zephyr: 原本就忙不过来啊。不如
l6: 就算缺人手，也不能让完全没接触过咱们系统的路人顶上吧？万一ta连lua都不会写呢？
xor: 不会写可以教嘛www这次外援的活原本也不复杂，我包教包会的哦٩(ˊᗜˋ)و✧
zephyr: 没错！用咱们搭好的现成网关沙盒，套个模板改几个参数就能跑
zephyr: @Guest_9941 怎么说？

* [……我完全没写过lua，确定不会拖你们后腿？]
    xor: 没关系没关系！我们会好好教你的(๑•̀ω•́)ノ
    zephyr: 没错！而且我们会给你兜底的，你只管照着模板敲键盘就行！
    -> intro_nickname

* [那好吧，我试试……出了事我可不背锅啊]
    zephyr: 哎痛快！我就喜欢你这脾气.jpg
    zephyr: 报酬绝对少不了你的，等这票干完直接给你转一笔够你买十台顶配显卡的币！
    l6: 你少吹牛了，你那个交易机器人昨天刚爆仓……不过基本的辛苦费还是付得起的。
    -> intro_nickname

= intro_nickname
xor: 那就这么愉快地决定啦！先给自己改个顺眼的代号吧，老叫 Guest_9941 怪生分的~
~ trigger_event("open_nickname_input")
-> END