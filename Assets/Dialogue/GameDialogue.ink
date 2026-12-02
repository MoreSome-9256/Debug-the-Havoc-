EXTERNAL add_affinity(char_id, delta)
EXTERNAL start_lua_task(task_id)
EXTERNAL trigger_event(event_id)
EXTERNAL recall(message_id)
VAR player_name = "Guest_9941"
VAR name_check_tag = "normal"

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

=== post_name_setup ===
// 根据 C# 传入的 name_check_tag 自动分流
{ name_check_tag:
    - "normal":
        -> welcome_normal_crew
    - "alias_zephyr":
        -> warn_alias_zephyr
    - "alias_l6":
        -> warn_alias_l6
    - "alias_eli":
        -> warn_alias_eli
    - "alias_xor":
        -> warn_alias_xor
    - "alias_toast":
        -> warn_alias_toast
    - "alias_nyx":
        -> warn_alias_nyx
    - "alias_4x4":
        -> warn_alias_4x4
    - "alias_xp":
        -> warn_alias_xp
    - "easter_error":
        -> easter_egg_error
    - "easter_elias":
        -> easter_egg_elias
    - "easter_marcus":
        -> easter_egg_marcus
    - else:
        -> welcome_normal_crew
}

// --- ① 正常名称的欢迎流程 ---
=== welcome_normal_crew ===
xor[async]: 好耶！！欢迎 {player_name} 正式接入！！(☆▽☆)
zephyr[async=0.6]: {player_name}……这代号挺有极客味的，欢迎入伙。
l6: 嗯，已经同步更新节点白名单了，{player_name}。
-> END

// --- ②-A 角色昵称撞车提醒 ---
=== warn_alias_zephyr ===
zephyr: 等等……"{player_name}"？
zephyr: 伙计，大伙平时在群里都直接叫我 Zephyr 或者 Z 的，你顶着这个名字很容易把频道消息看串行。
xor[async=0.5]: 确实欸！两个 Zephyr 同时刷屏的话我的 CPU 要烧干了！建议换一个啦(´⊙ω⊙`)
-> ask_reopen_profile_modal

=== warn_alias_l6 ===
l6: "{player_name}"这个名字……怎么说呢
l6: 虽然我更希望大家叫我的本名Lennox，但好像大家已经习惯叫我“L6”了
zephyr: 确实，你也叫这个名字的话容易叫串吧
zephyr: 要不要改一个？
-> ask_reopen_profile_modal

=== warn_alias_eli ===
zephyr: 哇哦哇哦这个名字毋庸置疑——
xor: 太子爷转世来了(´･ω･`)
l6: 是这样的，咱们群里其实有个Eli（）考虑到那家伙的脾气，你最好不要和他撞名
-> ask_reopen_profile_modal

=== warn_alias_xor ===
xor: wow居然和我同名了耶，有品位(*°▽°*)
xor: 但是我有时也会自称异或，理解错在叫谁这种事情会很尴尬吧？要不要换一个名字呢(´･ω･`)
-> ask_reopen_profile_modal

=== warn_alias_toast ===
zephyr: @LennoSix 你来解释
l6: 喂。。。
l6: 我们这边……有人叫这个
l6: 要不你换个名字吧
-> ask_reopen_profile_modal

=== warn_alias_nyx ===
zephyr: ？真的是Nyx吗？
zephyr: @not_your_X 你用小号伪装成萌新进来骗我们的？
xor: 好像不是她本人啦，真的只是重名哦~
zephyr: 草，@{player_name} 建议你换一个名字，不然大家会以为是另一个人在玩cosplay哈哈哈哈
-> ask_reopen_profile_modal

=== warn_alias_4x4 ===
xor: "{player_name}"这个称呼听起来有点耳熟……
zephyr: 我们会这么叫4x4来着，你要不要换个名字？
-> ask_reopen_profile_modal

=== warn_alias_xp ===
xor: 好像撞名了哦(´･ω･`)要不要换一个名字呢？
-> ask_reopen_profile_modal

// --- ②-B 彩蛋名称触发（以 error 和 Marcus Vane 为例） ---
=== easter_egg_error ===
zephyr: ……噗。你认真的吗？
l6[async=0.4]: 我们的猫就叫 error，你要是叫这个，待会它踩键盘乱发乱码的时候大伙会以为是你在发癫。
xor[async=0.8]: 喵？（=・ω・=）
-> ask_reopen_profile_modal

=== easter_egg_elias ===
zephyr: [sticker:error_lol]
xor: 哇哦，这个真名一出来空气都变贵了呢(☆▽☆)
zephyr[async=0.3]: 好家伙，你这消息挺灵通啊，连咱们某位大金主的户籍全名都摸出来了？
l6: 呃……群里有人的真名叫这个。。。我们平时一般只叫他 Eli 的，突然看见全名还有点不习惯。
xor: 虽然他本人也不太在意这个，但总感觉怪怪的，还是换一个吧~ (´･ω･`)
-> ask_reopen_profile_modal

=== easter_egg_marcus ===
zephyr[async]: ……？
l6[async]: …………？
xor[async]: ……………………？
zephyr: 谁？！谁把 VaneTech 那个控制狂老登的大名挂到咱们内部频道里了？！
l6: 吓我一跳，我还以为 Eli 他家那位亲自顺着网线来查岗了……
xor[async=0.5]: 哇哦，新人一上来就玩这么刺激的cosplay吗？但是顶着大反派的名字在基地里晃悠，小心路过的时候被某人套麻袋哦~ ( •̀ ω •́ )✧
zephyr: 这名字太晦气了，我求你换一个
-> ask_reopen_profile_modal

// --- 统一复用：询问玩家“重新修改”还是“坚持不改” ---
=== ask_reopen_profile_modal ===
* [行吧，那我重新改一个]
    ~ trigger_event("open_nickname_input")
    -> END
* [没事，我就用这个，辨识度高]
    zephyr: 行吧，既然你坚持，那大伙自己多留神别认错人就是了。
    -> welcome_normal_crew