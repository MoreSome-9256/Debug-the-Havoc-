=== ch01_01_intro ===
@group_dh
system: Guest_9941 加入了频道 #this_is_dh
zephyr: 哟！！来了来了！！
zephyr[async]: 神速啊朋友，4x4刚把新改的路由节点搭好你就连进来了？
xor[async]: 哦哦哦居然来新人了吗？！( •̀ ω •́ )✧
xor: [sticker:error_happy]
l6: ……他这次找的外包测试员连个正经 ID 都没设？直接顶着默认访客号就进来了？
zephyr: 大神都这样，低调懂不懂！
zephyr: 这叫返璞归真（确信）
l6: ……你能不能别给人家乱立人设
zephyr: 别理他，那家伙写他那个意识流独立游戏写魔怔了，看谁都像NPC
zephyr: 我是Zephyr，这个群的主理人
l6: 主理人还在追我（
xor: 我是^v^！你可以叫我异或酱(*°▽°*)
zephyr: 4x4应该跟你说过报酬了吧？虽然是按单结，但只要活漂亮，我们绝不亏待，加密货币秒到账！

* [等等，你们是不是认错人了？我不认识4x4啊]
    zephyr: 懂懂懂，保密协议嘛！
    zephyr: 装作“不小心路过的普通网友”是基本职业素养，4x4调教得真好
    zephyr: 不过放心，这里都是自己人，不用再演辣
    -> intro_gate_check

* [……你们这个ARG的实时聊天室做得挺逼真啊，是接了大模型吗？]
    zephyr[async]: ……ARG？大模型？
    xor[async=0.8]: 哦对的对的！这里是ARG同好交流群！欢迎(☆▽☆)
    l6: ^v^你能别再搅浑水了吗。。。
    -> intro_gate_check

= intro_gate_check
l6: 喂。。。你们看新人进来的网关日志——from: dh.real/puzzle_stage3_fallback
l6: 这根本不是4x4给外包测试员开的专用直连端口啊，这是咱们去年顺手塞在解谜网站底下的那个废弃访客通道！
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
xor: 等等，人家好像还没弄清楚自己到底进了什么地方呢www
zephyr: ……简单来说，你现在看到的是一个不太方便公开介绍的技术交流群

* [等等，所以你们不是arg策划？你们是真的黑客？！]
    zephyr[id=z_hacker_slip]: 我们当然是黑客！
    ~ recall("z_hacker_slip")
    zephyr: 咳，没有这种事情，我们是网络安全兴趣小组
    xor: [sticker:error_lol]
    l6: [sticker:error_speechless]
    l6: 你知道得越少越安全。听我的，现在关掉终端，把电脑缓存清了，就当无事发生（）
    -> intro_recruited

* [别踢我啊！我好不容易才解开那三道谜题进来的，你们刚才说的外援活儿我不能接吗？]
    l6: 你心真大，这可不是在Steam上玩模拟黑客游戏，搞不好是要吃局子饭的
    xor: 哎呀L6你别老把气氛搞得这么严肃嘛（笑
    xor: 人家连 dh.real 的三道锁都能解开，脑子肯定比某位写代码写到秃头的独立游戏制作人好使多啦~
    l6: 你说谁秃头呢？！
    -> intro_recruited

= intro_recruited
zephyr: 等等
zephyr: L6先别急着踢人！
zephyr: 这几天大家都挺忙，你看，你得赶游戏发售的ddl，t0ast在盯主线路防追踪，Eli被Marcus叫走了，Nyx在出外勤
zephyr: 原本就忙不过来啊。不如
l6: 就算缺人手，也不能让完全没接触过咱们系统的路人顶上吧？万一ta连lua都不会写呢？
xor: 不会写可以教嘛www这次外援的活原本也不复杂，我包教包会的哦٩(ˊᗜˋ)و✧
xor: 实在写崩了也没关系，最多就是把对面的网关顺手炸掉而已啦( •̀ ω •́ )✧
l6: ……你不要在新人刚来时就把炸网关说的跟捏泡泡纸一样
zephyr[async=0.5]: 用咱们搭好的现成网关沙盒，套个模板改几个参数就能跑
zephyr: @{player_name} 我们做的事是不一定干净
zephyr: 但一定好玩！！
zephyr: 怎么说？

* [……我完全没写过lua，确定不会拖你们后腿？]
    xor: 没关系没关系！我们会好好教你的(๑•̀ω•́)ノ
    zephyr: 没错！而且我们会给你兜底的，你只管照着模板敲键盘就行！
    -> intro_nickname

* [那好吧，我试试……出了事我可不背锅啊]
    zephyr: 哎痛快！我就喜欢你这脾气.jpg
    xor[async]: 耶耶耶快来和本小姐一起征服世界吧(=｀ω´=)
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
xor[async]: 好耶！！欢迎{player_name}接入！！(☆▽☆)
zephyr[async=0.6]: {player_name}……这代号挺有极客味的，欢迎入伙。
l6: 嗯，已经同步更新节点白名单了，{player_name}。

* [所以……我现在算是正式加入你们了吗？]
    zephyr: 包的 我已经预感到我们会度过非常愉快的几天了
    xor: [sticker:error_happy]
    -> intro_lua_tutorial

* [话说，你们平时都在这个群里聊天？]
    l6: 怎么说呢，这个群更像是这次任务专属的加密通讯频道
    l6: 在任务结束后就会关闭，避免长期用一个频道被找上门
    zephyr: 不过这段时间我们都会用这个群聊天！
    zephyr: 总之享受当下，玩得开心就好哈哈哈
    -> intro_lua_tutorial

// --- ②-A 角色昵称撞车提醒 ---
=== warn_alias_zephyr ===
zephyr: 等等……"{player_name}"？
zephyr: 伙计，大伙平时在群里都直接叫我Zephyr或者Z的，你顶着这个名字很容易把频道消息看串行。
xor[async=0.5]: 确实欸！两个Zephyr 同时刷屏的话我的CPU要烧干了！建议换一个啦(´⊙ω⊙`)
-> ask_reopen_profile_modal

=== warn_alias_l6 ===
l6: "{player_name}"这个名字……怎么说呢
l6: 虽然我更希望大家叫我的本名Lennox，但好像大家已经习惯叫我“L6”了
zephyr: 确实，你也叫这个名字的话容易叫串吧
zephyr: 要不要改一个？
-> ask_reopen_profile_modal

=== warn_alias_eli ===
zephyr: 哇哦哇哦这个名字毋庸置疑——
l6: 是这样的，咱们群里其实有个Eli（）考虑到那家伙的脾气，你最好不要和他撞名
-> ask_reopen_profile_modal

=== warn_alias_xor ===
xor: wow居然和我同名了耶，有品位(*°▽°*)
xor: 但是呢……如果有人顶着我的名字在群里说话，我会忍不住去查查ta是不是想取代我哦( ु´•͈ᴗ•͈)◞♡
xor: 顺便把ta的浏览器历史记录打包做成表情包什么的……开玩笑啦~
xor: 所以还是换一个名字吧，不然我会很困扰的呢(´･ω･`)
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
l6[async=0.4]: 我们的猫就叫error，你要是叫这个，待会它踩键盘乱发乱码的时候大伙会以为是你在发癫。
xor[async=0.8]: 喵？（=・ω・=）
-> ask_reopen_profile_modal

=== easter_egg_elias ===
zephyr: [sticker:error_lol]
xor: 哇哦，这个真名一出来空气都变贵了呢(☆▽☆)
zephyr[async=0.3]: 好家伙，你这消息挺灵通啊，连咱们某位大金主的户籍全名都摸出来了？
l6: 呃……群里有人的真名叫这个。。。我们平时一般只叫他Eli的，突然看见全名还有点不习惯。
xor: 虽然他本人也不太在意这个，但总感觉怪怪的，还是换一个吧~ (´･ω･`)
-> ask_reopen_profile_modal

=== easter_egg_marcus ===
zephyr[async]: ……？
l6[async]: …………？
xor[async]: ……………………？
zephyr: 谁？！谁把VaneTech那个控制狂老登的大名挂到咱们内部频道里了？！
l6: 吓我一跳，我还以为Eli他家那位亲自顺着网线来查岗了……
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

=== intro_lua_tutorial ===
zephyr: 好了，代号敲定！咱们的正式临时工也算走完入职流程了
l6: 什么叫正式临时工啊
l6: 五星级快捷酒店这一块（
zephyr: 问题不大！你Z哥的文化造纸不会输
l6: [sticker:error_no]
xor: 先来熟悉一下咱们的工具环境吧~
zephyr: 对对对，你看到[hl]聊天窗口右下的 Start [/hl]了吗？绿色的那个
zephyr: 点那个就打开[hl]代码编辑窗口[/hl]了
zephyr: 炫酷吧？
xor: [sticker:error_happy]

* [看到了]
    -> after_see_window

= after_see_window
xor: 代码编辑器的窗口可能有点多哦，不过没关系，等正式用的时候很快就知道各自的功能啦(๑>ᴗ<๑)
l6[async=0.5]: 这是我们的内置 Lua 沙盒
zephyr: 哦对了，你先前听说过lua吗？

* [听说过一点，好像很多游戏 Mod 都是拿它写的？]
    l6: 哟，挺懂行嘛
    l6: 没错，《以撒》或者《饥荒》那种游戏的 mod脚本基本都是lua
    l6: 你玩过吗？我建议你去看看以撒的api，特别好的逻辑
    xor: 哦哟哦哟L6来劲了(๑•̀ω•́)
    zephyr[async]: @LennoSix 以撒领域大神
    l6: 咳咳把话题扯回来，我是说咱们这个沙盒的用法和写游戏mod差不多
    xor: 没错，都是调用现成的函数(≧∇≦)/
    zephyr: {player_name}很上道嘛！我就说能解开 dh.real 三道锁的人绝对是块好料！
    zephyr: 等这单干完了我带你去买虚拟币，直接飞起！
    -> intro_toast_arrives

* [完全没听说过……这是某种黑客专用语言吗？]
    zephyr: 哈哈哈并不是！要真是黑客专用语言，那全世界的游戏玩家有一半都得成通缉犯了
    l6: ……其实这玩意儿在游戏圈比在黑客圈出名多了
    xor[async=0.4]: “lua”在葡萄牙语里是“月亮”的意思哦(*´∀`*)
    xor: 简单说就是一种很轻量的脚本语言啦~
    xor: 语法也不复杂，比起从头造一套东西，直接拿它调用现成工具方便多了！
    xor: 很多游戏都拿它写mod和各种小功能哦，比如以撒的结合什么的
    l6: 对对，你玩过吗？我建议你去看看以撒的api，特别好的逻辑
    xor: 哦哟哦哟L6来劲了(๑•̀ω•́)
    zephyr[async]: @LennoSix 以撒领域大神
    l6: 咳咳把话题扯回来，我是说咱们这个沙盒的用法和写游戏mod差不多
    zephyr: 确实，把它当作一种不用背复杂规矩、写几行就能直接指挥工具干活的胶水语言就行！
    -> intro_toast_arrives

= intro_toast_arrives
system: T0_blast 上线
t0ast: 谁这个点在频道里刷屏，吵得我耳机里全是提示音
zephyr: 哟，大姐头巡视领地来了！
t0ast: 这个叫{player_name}的是谁？
t0ast: 算了我自己去翻聊天记录
l6: 说来话长……总之4x4找的人放了鸽子，这位是自己解开外围谜题撞进来的纯路人
t0ast: 你们疯了吧让路人接手任务？
l6: 虽然但是……感觉这次咱要做的事也不复杂吧？
l6: 而且原本就缺人手……
t0ast: 算了，看完聊天记录了，感觉这人还算靠谱
zephyr: 对吧对吧
t0ast: @{player_name} 我看了你解开那三道谜题的过程
t0ast: 至少不是靠瞎试撞出来的
t0ast: 不过这只能证明你的逻辑能力，不能证明你会写代码。所以，先把基础操作学会
t0ast: 否则真出了问题我把Z和L6的脑袋拧下来
zephyr: 不是姐们
l6[async]: ？？？
xor: [sticker:error_lol]
t0ast: 玩笑归玩笑，但是我可不负责替你们擦屁股

* [放心我会保住你们的脑袋的lol]
    -> ask_why_lua_1

= ask_why_lua_1
l6: 谢谢你哈
zephyr[async]: 哦内盖

* [说起来我还有个问题]
    -> ask_why_lua_2

= ask_why_lua_2
* [你们为什么会选择lua语言呢？]
    -> explain_why_lua

= explain_why_lua
zephyr: 好问题！
zephyr: 这可是我们DH独家研发的独门流派——
t0ast: 别听他吹牛
t0ast: 还能为什么，因为某个写独立游戏写魔怔的家伙嫌重新搭轮子太麻烦，直接把自己游戏引擎里的脚本沙盒原封不动搬过来当网关用了呗
l6: 喂。。。
l6: 我为了处理状态隔离和异常回滚折腾了两个晚上
zephyr: 知道知道，你的宝贝代码
t0ast[async]: 谁叫你自己非要熬到凌晨四点还不睡的，咖啡当水喝
l6[id=l6_stayup_slip]: 你昨天不也陪我熬夜了吗
~ recall("id=l6_stayup_slip")
l6: 我是说你也熬到两点
zephyr: 哟哟哟，还“陪我”~
t0ast: @Zephyrus 闭嘴，不然先拧你的
xor: 如果要从地球人的视角解释的话~
xor: lua体积小，速度快，传参也很自由(=｀ω´=)
zephyr: 最关键的是——它轻量无依赖、嵌入式移植性拉满，连我喝醉了都能闭着眼睛写通回调！
t0ast: 你们几个，既然知道{player_name}没什么代码基础，能不能用人话给人家解释？
t0ast: 嘛，因为我们已经有不少用来撬锁、隐身和传数据的现成工具了
t0ast: 所以你要做的只是操作这些工具来达到目的
t0ast: 就相当于你想看电视的时候，不需要自己造电视，也不需要自己录节目，直接动动遥控器就好
t0ast: 而lua就是最适合用作遥控器的语言
t0ast: 明白了吗？

* [大概理解了]
    -> understand_lua

= understand_lua
xor: t0ast酱非常有当老师的天赋哦(☆▽☆)
t0ast: 闭嘴吧你
zephyr: 66po;lgk;m;gvoindaaaaaaaaaaaaa````````````
l6: ？
xor[async]: 诶？Z君终于疯了吗(°ロ°) !?
t0ast: 别管，估计是error又上他键盘了
zephyr: 卧槽！！我刚写完的半行测试脚本！！
zephyr: error你个死猫快从我回车键上下来——
xor[async=0.4]: 恭喜Z酱触发“行走的混沌熵增协议”成就~(ﾉ>ω<)ﾉ
xor: [sticker:error_happy]
l6: 顺带一提，@{player_name}，要是待会儿频道里突然有人发乱码，别慌，不是被入侵了
l6: 是基地那只三花公猫在行使它的最高管理员权限

* [error？这是你们那个吉祥物吗]
    zephyr: 这是我们真正的老大
    xor[async]: 可以这么说~我们的logo就是以error为原型让XP酱画的哦( •̀ ω •́ )✧
    l6: 虽然它本人根本不在乎就是了……刚刚踩完键盘已经去服务器散热口上舔爪子了
    t0ast: 行了，别管那祖宗了，干正事
    -> lua_lesson_01_ping

* [看看猫]
    zephyr: 待我拍一张
    zephyr: 哎别走啊
    l6: 笑死，error是不可拍摄之物
    xor: 我来给你描述一下吧？error是长毛三花公猫哦~很神奇吧(☆▽☆)
    xor: 说不定哪天缘分到了就能看见它w
    t0ast: 现在先干正事吧
    -> lua_lesson_01_ping

=== lua_lesson_01_ping ===
zephyr: ok那么我们进入正题！
zephyr: 别紧张，我们从最基础的检测网络连通和发消息开始
l6: 我把相关函数放在[hl]侧边栏的工具手册[/hl]里了，点那个[hl]“TOOLS”[/hl]应该就能看到
~ trigger_event("unlock_tool:dh.ping")
~ trigger_event("unlock_tool:dh.write_banner")
l6: 用的时候记得[hl]加dh.的前缀[/hl]

* [kk]
    -> lua_lesson_01_intro_ping

= lua_lesson_01_intro_ping
xor: 好哦！首先是[hl] ping() [/hl]方法，这个是用来[hl]测试节点连接延迟[/hl]的(*´∀`*)
l6: 打过在线游戏就会知道，延迟肯定是越低越好
l6: 过高的延迟会极大影响体验，甚至让连接直接断开
l6: 不过这里测的是 RTT，不是你电脑自带的 ICMP ping
t0ast: 简单说，就是你发出请求到收到回复，中间花了多久
t0ast: 这个数值就是 RTT
t0ast: ping()会返回当前延迟的数值，让你判断连接质量
t0ast: 数字越低，连接越快

* [什么叫“返回”？]
    t0ast: @Zephyrus
    zephyr: 到！
    t0ast: 1+1等于几？
    zephyr: 2！
    t0ast: 这就是返回
    -> lua_lesson_01_var

* [明白了]
    zephyr: ok这就好说了嘛
    -> lua_lesson_01_var

= lua_lesson_01_var
xor: 不过呢，返回的当前延迟数值就像我的心意一样，必须被好好接收到才能生效哦( ु´•͈ᴗ•͈)◞♡
zephyr: 所以我们需要一个容器去[hl]接收数值[/hl]！
zephyr: 容器的名字可以随便取
l6: 也不是随便起
l6: 实际上[hl]只能包含字母数字下划线，并且数字不能打头[/hl]哈
zephyr: ……你怎么什么都要补充一句
l6[async]: 我建议起一个能让人一眼看懂的变量名啊
l6: 不要像某些人一样用“z_is_handsome”或者“qwq”@Zephyrus @^v^
zephyr: 你懂什么
xor[async]: 这是艺术~
l6: 。。。
zephyr: 那就管这个用来接收延迟的容器叫[hl]“delay”[/hl]吧
zephyr: [sticker:error_yes]
zephyr: 所以想接收 ping() 的返回值的话，用
zephyr: [code]local delay = dh.ping()
zephyr: 就可以了
zephyr: 简单吧？
xor: 对了，最前面的 local 是防撞车用的哦！加了它，这个变量就[hl]只在当前作用域内有效[/hl]~
t0ast: 新手养成加 local 的习惯，不然代码写得更复杂后会出问题
xor: [sticker:error_bug]
l6: 行了，第一次写先照猫画虎，敲完点RUN试试
zephyr: gogogo试一下！
~ start_lua_task("task_01_ping")
-> END

=== lua_lesson_02_banner ===
zephyr: 漂亮！延迟正常，节点通畅！
xor: 耶！恭喜{player_name}酱正式拿到第一个返回值~ (ﾉ>ω<)ﾉ

* [居然真的跑起来了]
    xor: 铛铛~很神奇吧(≧∇≦)/
    xor: 接下来会跑更多哦~
    -> lua_lesson_02_banner_1

* [简单，速速把下一个端上来罢（喜]
    l6: 原来你也是…
    zephyr[async]: 意气风发呀{player_name}
    zephyr: 那么继续下一个——
    -> lua_lesson_02_banner_1

= lua_lesson_02_banner_1
t0ast: 下一个函数叫[hl] dh.write_banner() [/hl]，就在工具手册 dh.ping() 下面

* [这个功能的意思是往测试面板上留字吗？]
    -> lua_lesson_02_banner_explain

= lua_lesson_02_banner_explain
zephyr: 对头！
zephyr: 就是往咱们自己的沙盒测试面板上留字，模拟一下拿到写权限接口后的操作
zephyr: 等以后真有已授权或者已经拿到写权限的测试页，也是这么留横幅的
zephyr: 帅不帅
zephyr: [sticker:error_explode]
l6: [sticker:error_speechless]
t0ast: 跟刚才空着括号的 dh.ping() 不一样，这次你得[hl]在括号里也加内容[/hl]
t0ast: 括号里放的就是你要写在面板上的东西
l6: 这叫[hl]“传参数”[/hl]
l6: 注意啊，想让电脑把一句话当成纯文字而不是变量名，必须[hl]用英文半角的双引号把它包起来[/hl]
l6: 像这样：
l6: [code]dh.write_banner("Hello from DH!")
xor: 对了！如果你想把刚才测出来的 delay 也一块儿写上去装个酷的话，[hl]Lua里可以用两个点 .. 把文字和变量拼起来[/hl]哦！( •̀ ω •́ )✧
zephyr: 对对对，比如这样：
zephyr: [code]dh.write_banner("Ping: " .. delay .. "ms")
l6: 这里的[hl] delay 不能加引号[/hl]哈
l6: 不然显示出来的就是“delay”这个词，而不是得到的测试数据了
t0ast: 嘛，规则就是这样。随便写句什么测试一下吧
~ start_lua_task("task_02_banner")
-> END

=== lua_lesson_02_done ===
xor: 好哦(*´∀`*)又完成了一项
xor: {player_name}酱很有天分嘛www
l6: [sticker:error_yes]
zephyr: [sticker:error_yes]

* [谢谢（？）不过我还是有点没搞懂]
    -> ask_real_mission

= ask_real_mission
* [你们一开始说的“任务”，到底是什么？]
    zephyr: 啊哈，这么快就进入状态了
    zephyr: 坐下来听好喽——
    -> mission_aethercorp_intro

* [你们不是黑客吗？那你们真正要做的可不止这些吧？]
    xor: 哇哦，很敏锐嘛！当然不止往测试面板上写 Hello World 啦~( •̀ ω •́ )✧
    zephyr: 刚刚只是热身，现在要动真格了
    zephyr: [sticker:error_look]
    -> mission_aethercorp_intro

= mission_aethercorp_intro
zephyr: 我们的目标，是AetherCorp旗下刚收购的那个智慧校园子公司AetherEdu的公开网络资产

* [AetherCorp？]
    -> mission_aethercorp_detail

= mission_aethercorp_detail
xor: 是一个天天发通稿吹自己“AI赋能未来”，背地里全网疯抢数据的科技巨头(¬_¬)
zephyr: 狗屁科技巨头
zephyr: 你们前几天刷到那个瓜没？
t0ast: 嗯，他们搞的那个智慧校园试点泄露了学生隐私
xor[async]: 对对对！我前两天也刷到了，好像流出了几张课堂监控截图，还有考勤和迟到记录什么的(´･ω･`)
l6: 他们当时不是说是个别学校配置失误吗
l6: 这解释谁信啊
zephyr[async]: 鬼才信
t0ast: 既然他们一口咬定是“配置失误”，我们就顺手查查他们的公开存储桶和目录索引
t0ast: 看看里面到底还暴露了什么鬼东西
l6: 不过今晚只是第一阶段：外围侦察与数据筛选
l6: 不尝试绕过访问控制，不修改任何配置，也不触碰核心数据库
l6: 今晚只检查无需绕过访问控制就能访问的公开资源
l6: 把里面的元数据、配置文件和哈希值筛一遍
xor[async=0.4]: 听起来是不是超温和的说？就像去人家院子门口翻翻垃圾桶一样~(≧∇≦)ﾉ
t0ast: ……你这比喻真让人下头
-> mission_qna_hub

=== mission_qna_hub ===
* [你们为什么要这样做？]
    -> mission_reason_why

* [选出来的文件会有什么用处？]
    -> mission_reason_files

// 只有当玩家至少问过其中一个之后，才显示“没有别的问题了”的推进选项（防一上来直接跳过）
* {mission_reason_why || mission_reason_files} [嗯……大概明白了]
    -> dm_xor_01_secret

= mission_reason_why
l6: 什么为什么，为什么盯上AetherCorp还是为什么当黑客？
xor: 前者的答案是我们看他们不顺眼啦(=｀ω´=)
zephyr: 我们看任何资本家都不顺眼
xor: @Zephyrus 也包括VaneTech吗（笑
zephyr: 如果不是Eli能一直薅他们的羊毛我们早就对VaneTech和老登重拳出击了好吗
zephyr: 我们是要做一番大事业的
l6: [sticker:error_speechless]
l6: 你上周也是这么说的
zephyr: 上周那是战略调整
t0ast: 上周你亏了钱
zephyr: 。。。
t0ast: @{player_name} 你别听他装高尚了，这家伙纯纯乐子人来的
t0ast: 选中AetherCorp只是因为他们有可疑的，值得深挖的点，仅此而已
xor: 至于“为什么当黑客”，这个问题就相当深奥啦(๑•̀ω•́)
xor: 因为我们是为了爱与和平战斗的光之美少女！
l6: 你也不简单
l6: 我没说过我是黑客啊，我只是个平平无奇的游戏开发者然后被他们拉进来了
zephyr: 因为害怕对方是网警卫而光速切割的L6 belike
l6: 哎我草我不是这个意思 # typing:1.5
xor[async]: [sticker:error_lol]
zephyr: 因为当黑客很酷，就这么简单 # hesitate:3.2,1.5,2.4
zephyr: [sticker:error_explode]
// 如果另一个问题还没问过，就顺口留个话口跳回选项；如果两个都问完了就直接结束
{ not mission_reason_files:
    t0ast: 还有别的问题吗？
    -> mission_qna_hub
- else:
    -> dm_xor_01_secret
}

= mission_reason_files
t0ast: 我们会用这些文件分析这家公司到底干了什么
xor: 说不定能够石锤他们偷偷抓数据的猫腻哦( •̀ ω •́ )✧
zephyr: 然后来个大曝光
zephyr: [sticker:error_explode]

* [诶，你们不拿着黑料勒索吗]
    -> mission_reason_no_blackmail

= mission_reason_no_blackmail
zephyr: 勒索太low了好吧？给人一种“就是冲着钱来的”的感觉
zephyr: 我们可是要成为superhero的人
zephyr: 而且哥不缺钱
xor: 偷偷说一声，Z君你加杠杆买的那个币，好像刚刚跌了(´･ω･`)
zephyr: 卧槽？？！ # typing:0.5
zephyr: 我得去看一眼，告辞！ # typing:1.5
l6: [sticker:error_speechless]
t0ast[async]: [sticker:error_speechless]
xor: 要钱多俗气呀(☆▽☆)
xor: 如果真想让一个人痛苦的话，把他最在乎的账号权限全锁死、再把他的小秘密做成倒计时轮播不是更有艺术感嘛~
t0ast: ……你收着点，别把{player_name}吓跑了
xor: 诶嘿~ (⁄ ⁄•⁄ω⁄•⁄ ⁄)
l6: 说实话就是，勒索搞不好恐怕真的会进去
l6: DH只是大家为了好玩建立的组织，搞敲诈勒索翻车了就太得不偿失了
zephyr: 呜呜呜还好只是插针，差点给我干爆仓了……
zephyr: [sticker:error_cry]
t0ast: 活该，让你手贱开杠杆
xor: [sticker:error_lol]
{ not mission_reason_why:
    t0ast: 还有别的想问的没？
    -> mission_qna_hub
- else:
    -> dm_xor_01_secret
}

=== start_task_03_intro ===
@group_dh
// 两个问题都问完（或玩家主动点“大概明白了”）后统一汇合到这里
zephyr: 咳咳，那么回归正题——
zephyr: 刚才那两步只是在自家沙盒里热身，接下来，才是{player_name}在DH的第一场实战！
xor[async=0.4]: 哦哦哦！
xor[async=0.3]: 来了来了！行动模式启动！( •̀ ω •́ )✧
t0ast: 啧，终于要干正事了？
xor[async]: 让我再开一瓶魔爪www
t0ast: 小心再把饮料洒到键盘上
xor: t0ast酱在说什么呀？根本就没有那种事情（目移 # typing:2.0
l6[async=0.3]: 沙盒的只读限制和接口转发脚本我都接好了，随时能跑
t0ast: 对面那层的接口特征我已经摸透了，要是待会儿撞上什么破验证逻辑，我顺手给它扒开
xor[async=1.0]: 流量加密隧道和校验签名就交给本小姐吧！随时准备破译~( •̀ ω •́ )✧
zephyr[async=0.6]: 基地这边的中转机和硬件跳板已经全功率待命——
zephyr: {player_name}，准备好把你的遥控器……对准真正的目标了吗？

* [来吧！！]
    -> start_task_03_intro_1

* [诶，燃起来了？！]
    -> start_task_03_intro_2

* [好中二（）]
    -> start_task_03_intro_3

= start_task_03_intro_1
zephyr: 冲刺！冲！冲！
xor: 塔塔开(=｀ω´=)
-> level2_start

= start_task_03_intro_2
xor: 喊着友情啊羁绊啊就上了什么的（笑
-> level2_start

= start_task_03_intro_3
l6: 这是企业文化（大嘘
-> level2_start

= level2_start
zephyr: ok那么先看一眼[hl]代码窗口左侧的 INFO 任务栏[/hl]
~ trigger_event("update_info:level2:target")
zephyr: 我已经把目标地址贴进去了

* [是这个“aetheredu-cloud.net”？]
    -> see_target_info

= see_target_info
zephyr: 对头
~ trigger_event("unlock_tool:dh.fetch_index")
~ trigger_event("unlock_tool:dh.download")
~ trigger_event("unlock_tool:dh.upload_loot")
l6: 提醒一句，TOOLS 手册也更新了
l6: 给你解锁了三个新函数：[hl]dh.fetch_index()、dh.download() 和 dh.upload_loot()[/hl]

* [才第二关就这么刺激吗？]
    -> explain_level2_in_detail

= explain_level2_in_detail
xor: 没关系，我们一个个来(ﾉ◕ヮ◕)ﾉ*:･ﾟ✧
l6: 先说 [hl]dh.fetch_index()[/hl]
l6: 调用它，就能获取[hl]目标公开的文件目录[/hl]
l6: 它会[hl]把里面的文件名和路径整理成一份清单[/hl]，再交给你
zephyr: [code]local list = dh.fetch_index()
zephyr: 像刚才的 delay 一样，先用一个变量把它接住！
xor[async=0.4]: 不过呢~ 这次返回的可不是单个数字，而是一整份清单哦(๑•̀ㅂ•́)و✧
xor: 所以这次就要请出 Lua 的[hl] for 循环[/hl]啦！
l6: 模板我直接写给你了，照着抄或者改改都行：
l6: [code]local list = dh.fetch_index()<br>for _, item in ipairs(list) do<br>[tab]print(item)<br>end

* [这行 for _, item in ipairs(list) do 是什么意思？]
    -> explain_for

* [明白了，就是把 list 里的每个文件都打印出来看一眼！]
    -> understand_for

= explain_for
t0ast: 简单说，就是把 list 里的东西挨个拿出来
xor: 一个一个拿！每拿一个，就执行一次下面的代码～
t0ast[async=0.4]: 前面的 _ 和后面的 item 分别接收序号和当前项目
zephyr: 翻译一下：别管排第几个，把文件名一个个拿出来就行
l6: ……你这个翻译倒也没错
xor: 不过我们现在只关心文件名，不关心它排第几个
xor: 所以第一个位置就用下划线占着，表示这个值暂时不用啦(´･ω･`)
l6: 下划线只是一个约定俗成的名字，你写 i 也行，只是大家习惯用 _ 表示“我不要这个”
zephyr: 简单来说，这段代码就是：
zephyr: 挨个拿出 list 里的文件名，叫它 item，然后把它打印出来！
-> after_explain_for

= understand_for
zephyr: 就是这个意思！
-> after_explain_for

= after_explain_for
xor: for 循环就是这样啦~
xor: 每拿到一个新项目，就会把 do 和 end 之间的代码执行一遍！
t0ast: 等 list 里的项目全部处理完，它就会自己停下来
xor: 所以列表有多少项，这里的 print(item) 就会执行多少次！
xor: 其实不难，多写一些就明白啦(*°▽°*)
~ start_lua_task("task_03_fetch_index")
-> END

=== start_task_04_intro ===
zephyr: 如何，看到文件目录了吗？

* [看到了，14个文件]
    -> after_fetch_index

= after_fetch_index
zephyr: 漂亮，14条全找到了
l6: 嗯……全是些 `cdn_cache`、`k8s_ingress`、`ssl_cert` 之类的边缘运维配置
t0ast: 看着挺像那么回事。不过我们要的不是这些垃圾
t0ast: 留意一下文件名里带 [hl]roster[/hl] 的条目，那里面才可能有我们想要的配置索引
xor[async=0.4]: 14 个文件靠肉眼扫虽然也行，但用代码挑出来才帅嘛！( •̀ ω •́ )✧
l6: 接下来要用到 [hl]if[/hl] 条件判断，再配一个 [hl]string.find()[/hl]
l6: 在刚才的 for 循环里面，把 print(item) 改成这样：
l6: [code]if string.find(item, "roster") then<br>[tab]print("找到了: " .. item)<br>end

* [if string.find(item, "roster") ？]
    -> explain_string_find

* [用 if 来筛选出我们需要的 roster 文件，对吧]
    -> understand_if

= explain_string_find
xor: 就是在当前这条 item 里，找找有没有出现 [hl]roster[/hl] 这串字符啦！(☆▽☆)
l6: 不要求整个文件名和它一模一样，只要文件名里[hl]包含 roster[/hl] 就算命中
t0ast: 找到的话，if 条件就成立，接着执行 then 和 end 中间的代码
t0ast: 没找到就跳过，继续看下一个文件
l6: 不过这个方法是严格区分大小写的，用的时候需要注意一下
l6: 还有，别忘了我们是在 for 循环里面加 if
l6: 所以 [hl]if 和 for 各自都要有一个 end[/hl]，里面的 if 先结束，外面的 for 最后结束
-> after_explain_task_04

= understand_if
l6: 没错
xor: 就是这个意思哦~
t0ast: 不过string.find() 找的是[hl]有没有包含这串字符[/hl]
t0ast: 不是要求整个文件名完全一样
l6: 以及这个方法是严格区分大小写的，用的时候需要注意一下
-> after_explain_task_04

= after_explain_task_04
{ start_task_03_intro.understand_for && understand_if:
    -> easter_egg_coding_pro
- else:
    -> after_explain_task_04_2
}

= easter_egg_coding_pro
l6: ……等一下，{player_name}
l6: 你之前说你没怎么写过代码，但我怎么觉得你上手快得有点离谱？
t0ast: 你其实有代码基础对吗
xor[async]: 呜哇！难道说我们不小心捡到什么隐藏大佬了吗？！(☆▽☆)
zephyr[async]: 给大神跪了

* [其实稍微接触过一点点其他语言]
    t0ast: 啧，我就说。难怪连解释都省了
    l6: 那早说嘛，害我刚才还绞尽脑汁想怎么用大白话讲 ipairs
    t0ast: 不过你应该也能看出来，Lua 的某些语法和 c++、java 等常见编程语言稍有区别
    zephyr: 对对，千万别记混了
    -> after_explain_task_04_2

* [纯靠猜的，英文单词凑一起大概能看懂！]
    xor: 这就是传说中的“编程直觉”吗！(ﾉ>ω<)ﾉ
    zephyr: 听见没L6，什么叫天赋型选手！
    l6: 苦也，这也言6
    -> after_explain_task_04_2

= after_explain_task_04_2
zephyr: 试试看，把控制台里多余的垃圾全筛掉！
~ start_lua_task("task_04_filter")
-> END

=== task_05_about_function ===
xor: 怎么样怎么样，有吗？

* [有，叫"aetheredu_roster_sync_b04.csv"]
    -> after_find_roster

= after_find_roster
~ trigger_event("update_info:level2:loot_header,roster_pending")
xor: 好耶！
xor: [sticker:error_happy]
t0ast: 行了，别光打印在自己控制台里了，把它拖回频道来让我看一眼
l6: 最后一步很简单——[hl]保留刚才的 if，把里面那行 print() 换成先下载、再回传[/hl]：
l6: [code]local data = dh.download(item)<br>dh.upload_loot(data)
l6: 这里的 item 就是刚才找到的文件名
l6: [hl]dh.download(item)[/hl] 会根据这个文件名下载对应的文件，并把文件内容返回给你
l6: 所以我们用一个新的变量 data 把它接住
zephyr: 然后把这个 data 交给 [hl]dh.upload_loot(data)[/hl]，就能把刚才下载的内容传回来了
xor[async=0.4]: 从文件名到文件内容，再从你手里传回频道——完美接力！(☆▽☆)
t0ast: 老规矩，只拉我们要的那一个，别顺手把别的垃圾全拖回来
~ start_lua_task("task_05_loot")
-> END

=== task_05_success ===
~ trigger_event("update_info:level2:roster_open")
zephyr: 漂亮！到手了
xor: [sticker:error_happy]
xor: 辛苦{player_name}酱啦！
xor: 快快快，打开看看里面有什么大瓜！(☆▽☆)
l6: 点INFO栏高亮的超链接就可以打开了
~ trigger_event("wait_close_file:roster_csv")
-> END

=== after_open_roster_csv ===
// 玩家点开 CSV 并看完 10 秒后的下一段对话
t0ast: ……？
l6: …………？
xor[async]: 诶？
xor: 诶诶？？
zephyr[async]: ……等等
xor: [sticker:error_thinking]
zephyr: St_Jude_High_Legacy
zephyr: classroom_id
zephyr: “疑似趴桌/未注视讲台”
zephyr: 这他妈都是啥啊
xor[async]: 马萨卡？
l6[async]: AetherEdu的边缘测试桶里还存着高中的考勤表？
t0ast: 我怎么觉得不是测试桶里存着高中表
t0ast: 而是就他妈的把高中教务同步文件拖回来了？！

* [纳尼怎会如此]
    -> realize_wrong_target

* [该不会是我传错文件了吧…？]
    -> realize_wrong_target

* [路径或者地址真的没问题吗？]
    -> realize_wrong_target

= realize_wrong_target
system: Elias 上线
eli: 。
eli: 198.51.100.0。
eli: .99 段才是AetherEdu的公开基础设施测试池
eli: .100 是他们部署在合作高中里的租户数据同步节点。
eli: @Zephyrus
zephyr: 卧槽 # typing:0.5
zephyr: 卧槽卧槽！！！！ # typing:1.0
zephyr: 史上最大的烂尾！！ # typing:1.0
xor[async]: sos哈哈哈哈哈哈哈哈哈哈哈
l6[async]: ……
xor: [sticker:error_lol]
t0ast: [sticker:error_speechless]
eli: 闹了半天，又是“全员就位”又是三层跳板
eli: 结果各位就跑去翻了人家高中的考勤表？
zephyr: 喂！两个网段就差一位，域名还全挂在 aetheredu-cloud.net 底下，记混了很正常吧！！
eli: 是吗。
eli: 那昨晚是谁给我发语音，一边打嗝一边喊“把99改成100凑个整吉利”的？
l6: ……？
t0ast[async]: 笑死
zephyr: 靠、靠北！你不是说你睡了吗！！
eli: 是睡了
eli: 但没聋
l6[async]: 没少喝啊哥
zephyr: 那只是功能性饮料！是我的魔爪伏特加特调！
xor: 草生
xor: [sticker:error_lol]
eli[async]: 。
eli: 要不是怕你哪天顺手把咱们基地的路由器也给黑了，我才懒得看这出闹剧。
xor: 嘴上说着懒得看，结果还是第一时间上线救场了呢E酱~ ( •̀ ω •́ )✧
eli: 闭嘴。
zephyr[async=0.3]: 诶对了，刚从Marcus Vane那个控制狂老登的宴会脱身？
eli: 嗯，烦死了。刚把领带摘了
xor: 诶？等等等等！！
xor: 你们快看表格第5行那个 EDU019_1099 ！！
xor: Final_Art_Project_v19_REAL.psd [待审: 墨镜error猫]`……
xor: @X;3wacdP ！！这该不会是你的美术作业吧？！(ﾟДﾟ≡ﾟдﾟ)
xp: ……？
xp: 啊、怎么突然艾特我……
xp: 我看看……
l6[async]: 难道说 # delay:2.0
xp: 诶？！这、这真的是我在美术教室交的作业……
xp: 怎么会出现在你们拉回来的文件里……？
zephyr[async]: 卧槽真的假的，我随手抄错一个 IP 都能精准摸到咱们自己人的学校？！
xp: 而且那个0.34的“LOW_ENGAGE”是什么意思…（小声
t0ast[async]: 所以XP的高中也是AetherEdu的试点学校？
eli: ……
eli: 表头里有些字段不对劲
zephyr: 啊？

* [是 student_uid, classroom_id 和 attendance_status]
    l6: 这些倒都是高中数据库的常见属性…
    xor: 但是后面居然还挂着 attention_score、device_activity、ai_tutor_usage？！
    -> find_extra_attribute

* [是 attention_score, engagement_level 和 device_activity]
    xor: 确实呢，怎么会有这些Σ(°Д°;
    -> find_extra_attribute

= find_extra_attribute
t0ast: 哈，好家伙。专注度和AI助手使用情况都来了
zephyr[async]: 我去这岂不是上课低个头都要被记下来？
xp: 我明明一直在画画，只是没开他们那个AI助手而已……
zephyr: 他们在用这套系统监视学生？
zephyr: 这tm是人能干出来的事？？
l6[async]: 没有人类了（
l6: 为什么也要记录ai使用情况啊…？
zephyr[async]: 还有最右两列，insight_profile_id和sync_job_id是什么意思？
t0ast: insight_profile_id，字面意思是“洞察档案ID”
t0ast: 正常同步学校名单，有学号就够了
xor[async]: 所以多挂一个档案编号，说明后台给每个人单独建了分析档案(°ロ°) !?
t0ast: 而且它把现实教室里的考勤、专注度，和AI助手里的提问记录全绑进同一张表了
xp: ……所以，我画画时没用那个AI助手，也被记录在这个档案里了吗？
xor: 吓哭了(；´д｀)ゞ
l6: 最后一列 sync_job_id 全都是同一个值：EDU_INSIGHT_PILOT_B04
zephyr: 靠，所以这份名单还是某个同步任务的下游输入
t0ast: 那数据都被送到哪了？
zephyr[async]: 又是 insight 又是 pilot 的……听着像AetherCorp内部哪个试点项目？
eli: ……
eli: 是 AetherEdu Student Insight Program。
eli: 对外宣传是“辅助教师了解学情、优化教学资源”
t0ast: 哈，又是熟悉的公关话术。那对内呢？
eli: ……分成两条线，一条搞课堂行为分析，一条推AI学习助手。但底层共享同一套学生档案。
eli: 不过他们以前可不会把这种学校端同步表直接挂在外面
l6: 所以你觉得，前几天网上漏出来的课堂截图和考勤表，就是这套系统流出去的？
eli: 八九不离十。但光凭一张 CSV，AetherCorp 照样可以甩锅说是“测试占位符”或“学校配置失误”。

* [等等，你怎么对他们内部的项目这么熟？]
    -> explain_eli_source

= explain_eli_source
eli: ……
eli: 上周AetherCorp的副总来参加酒会，喝多了之后在阳台跟人吹牛
eli: 吹他们今年靠“数据闭环”拿了多少预算
t0ast: 哈？这种商业机密人家能随便跟你一个外人说？
zephyr: @T0_blast 姐姐，人家不是跟“外人”说，是跟VaneTech的太子爷套近乎呢（笑
eli: 你话太多了
eli: Marcus只是觉得“带个听话的养子出席行业晚宴”很能衬托他慈善家的排面
eli: 至于那些凑上来讨好他、顺便在我耳边倒垃圾的蠢货……我只是正好在听罢了。
zephyr: 顺便还把人家的话原封不动记下来了
zephyr: 不愧是咱们的首席情报官！
eli: 。反正他们既然敢在公开酒会上吹，那就别怪我们顺藤摸瓜

*[所以还差一份能把他们捶死的证据？]
    -> start_find_proof

= start_find_proof
t0ast: 确实
zephyr: 既然这台机器上跑着相关的同步任务
zephyr: 那我赌还有别的跟这个项目有关的文档或配置
zephyr: 有感觉吗
eli: 别光盯着 CSV 了，{player_name}。
eli: 既然刚才那份文件是你拉回来的，这次就交给你了——[hl]自己去目录里把和 `EDU_INSIGHT_PILOT_B04` 相关的内部文档翻出来，传回频道[/hl]
~ trigger_event("update_info:level2:clue_job_id")
xor: 这次可没有现成模板了哦~不过思路和刚才都是一样的！
zephyr: 加油{player_name}，靠你了！
~ start_lua_task("task_06_day1_final")
-> END

=== task_06_finished ===
~ trigger_event("update_info:level2:review_open")
zephyr: 漂亮，{player_name}！
xor: 哇啊！{player_name}酱太强了吧！(ﾉ>ω<)ﾉ
t0ast: [sticker:error_yes]
l6: 打开看看他们到底在搞什么
~ trigger_event("wait_close_file:review_md")
-> END

=== after_open_review_md ===
t0ast: ……
l6: ……
xor[async]: ……
zephyr[async]: …………我靠。
l6: 第2节……“若前置显式授权告知，预计将导致42%至55%的样本退出”
l6: 所以他们干脆不弹窗、不告知，拿一份校级总协议把所有学生和老师全蒙在鼓里？
t0ast: 还有第3节。他们自己都标注了有14.2% 的误判率
t0ast: 明知道是错的，产品侧还建议保留并加大权重，拿去跟学生平时分和老师绩效挂钩
xp: ……
xp: 原来那个0.34的 LOW_ENGAGE，不是因为机器坏了……
xp: 是他们根本不在乎是不是误判
xor[async=0.3]: 呜哇……我真的有点生气了(；´д｀)ゞ
xor: [sticker:error_anger]
xor: 什么叫“不启用 AI 模块就把基础检索降级为手动模式”啊！这不是拿学校的正常教学当人质吗？！
xor: 好想把他们那个产品经理的账号绑上十万个色情垃圾邮件订阅，再顺手把他家智能音箱的声音全改成尖叫鸡哦
xor: 虽然只是想想啦~ 真这么干的话Eli又要嫌我手法不够优雅了(´･ω･`)
eli: ……
eli: 手法确实太糙了。要弄就弄他们股价，别弄智能音箱
xor: 好耶！不愧是Eli酱！(ﾉ>ω<)ﾉ
zephyr: 妈的，真给我看恶心了
zephyr: 把这两份文件直接打包甩公网上得了
zephyr: 我倒要看看明天早上AetherCorp的公关还怎么洗！
t0ast: 冷静点，Zephyr
t0ast: 现在放出去，你猜他们公关会怎么说？
t0ast: “这只是单个灰度试点节点的过期评估草稿，尚未正式实装。”
t0ast: 连带着XP的学校都被他们顺手摘出去甩锅
eli: ……难得跟t0ast意见一致。
eli: 一份 EDU-019 的试点报告，分量还不够砸穿他们的股价和通稿
eli: 而且你们看最后那个指标——AI_RETENTION_RATE: 81.4%
eli: 这已经是一套跑顺的商业闭环了。
zephyr[async]: 靠
l6: 所以我们不能只盯着这一所高中
l6: 得查清楚：他们到底在多少所学校部署了这套东西？那些“不装 AI 就降级”的权限锁，是不是已经写进主干版本了？
zephyr: onp，真歪打正着摸到大的了啊
xp: ……谢谢你们
xp: 刚才看到自己被标低分的时候还觉得挺丢人的，现在想想……有点庆幸是你们先发现了它QAQ
xor: XP酱别怕！咱们DH可是专门治这种装模作样的破公司的！( •̀ ω •́ )✧
eli: 行了，时间不早了，今天先到这儿
eli: {player_name}——第一天能自己把那份文档翻出来，干得还算像样
zephyr: 哟，今天居然没附带三条修改意见？
eli: ……你对我的评价标准倒是很熟悉
zephyr: 那当然，毕竟想从你嘴里听句好话可不容易
eli: 那你可以继续保持这个愿望
eli: 总之，主干节点那边我晚点再顺手摸一下，你们先歇着，有发现我再叫人
t0ast: 嗯，有新发现随时丢频道里。{player_name}辛苦了，先歇会儿吧
xor[async=0.4]: 好耶！忙完这一波，总算能喘口气啦～(☆▽☆)
-> side_what_is_dh

=== side_what_is_dh ===
* [对了，一直想问，DH 到底是什么的缩写啊？]
    -> discuss_dh_meaning

= discuss_dh_meaning
zephyr: 好问题！终于有人问到这个极具哲学深度的问题了
zephyr: DH的全称当然是——Dark Hacker！够酷吧？
l6: [sticker:error_speechless]

* [好土()]
    -> discuss_dh_meaning_2

* [真的假的]
    -> discuss_dh_meaning_2

= discuss_dh_meaning_2
l6: 明明是Debug Hell，我每天都在里面坐牢
xor[async=0.3]: 呜哇不对不对！是Darkness Heart哦！暗黑之心，听起来超中二超帅的吧( •̀ ω •́ )✧
xor: 或者Digital Haven？听起来是不是很像正经大组织~
t0ast: 算了，依我看最贴切的只有Dumbass Hotline

* [这件事居然没有统一口径吗]
    xor: 诶，要不趁现在统一一下？(☆▽☆)
    xor: 刚刚这些都是开玩笑的~我们要起一个真正独特的名字QwQ
    -> discuss_dh_meaning_3

* [听起来都不够像“黑客组织”啊喂]
    xor: 确实！让我想一个更独特、更酷的名字！
    -> discuss_dh_meaning_3

= discuss_dh_meaning_3
xor: 比如Diophantine Hypothesis！听起来像什么超厉害的密码学结社！
l6: 你赢了，你的组织名小众又变态
l6: 谁看得懂丢番图是什么鬼啊……
zephyr[async]: 你们格局都小了，要我说就叫Demonic Hackathon，恶魔黑客松！
t0ast: ……听着像通宵写代码猝死俱乐部
eli: 。
eli: 如果非要往学术上靠，Dysphoric Heuristic更符合这个群的日常精神状态
xor: [sticker:error_lol]
xp: [sticker:error_thinking]
zephyr: 好吧好吧，实际上在起名的时候我根本就没有想全称什么的
zephyr: 我挑了两个自认为最酷的字母，直接拿来用了

* [就这？]
    zephyr: 但是——
    zephyr: 就和宇宙的终极答案是42一样
    zephyr: 这不是坏答案，只是没遇到合适的问题！
    zephyr: [sticker:error_explode]
    -> discuss_dh_meaning_4

= discuss_dh_meaning_4
l6: 我去Zephyr的鬼脑里装的都是什么
t0ast[async]: @Zephyrus 你最近的书单电影单游戏单给我发一下
xor[async]: omg Z酱居然能说出这么有哲理的话吗( ；∀；)
zephyr: 我求求你们别串了

* [绝赞胡搅蛮缠中]
    eli: Zephyr是这样的
    -> side_meta_codename_check

* [最高端的组织往往需要最朴素的名字belike]
    xor: 哦对的对的！
    -> side_meta_codename_check

* [我觉得挺有哲理的]
    l6: 完蛋你被他同化了
    -> side_meta_codename_check

=== side_meta_codename_check ===
* [说到名字，我搜不到AetherCorp这家公司呢  这是哪个国家的？]
-
zephyr: 哦？刚入伙就想查我们户口？
xor: {player_name}酱肯定不是那个意思啦~
xor: 不过呢，搜不到就对了(๑¯∀¯๑)
l6: 毕竟你已经知道了AetherCorp合作的高中有XP的学校
l6: 如果真能搜到AetherCorp的信息，就相当于把我们的ip给盒了（
l6: 因此只要牵涉到真实公司、地标或者机构名称，在进你这台终端的网关时，都会经过一层实时语义脱敏
xor[async=0.4]: 铛铛！这些AetherCorp、VaneTech之类的，全都是本小姐配的动态代号哦( •̀ ω •́ )✧
xor: 包括太子爷的真名也是~ @Elias

* [wow好强的隐私意识]
    t0ast: 废话，干这行要是不把脱敏焊死在网关上，我们早就被打包送进局子团建了
    l6[async=0.4]: 严格来说是“防外泄”，毕竟频道里还有个天天喝多了手滑改网段的定时炸弹
    zephyr: 哎不是
    -> after_codename_eli

* [所以Eli的“DH版真名”是Elias Vane？]
    -> after_codename_eli

= after_codename_eli
eli: 我说过很多次了，那个词典替换表到底是谁写的？
xor: 呜哇！不是我啦！我只负责配加密路由，名字明明是Z君起的！(つД`)ノ
zephyr: 喂！这叫极致的反差美学！一听就很有家族企业继承人的气场！
eli: 你倒是挺会给别人安排身份
t0ast: 他上次还说自己是地下情报组织的首领
zephyr: 那是必要的气氛包装！
eli: 下次基地的报销账单我就用这个名字签
zephyr: 别别别我错了
xor: [sticker:error_lol]
zephyr: 总之——地点保密，问就是公海游轮或者近地轨道空间站
xor: 不过也有可能，我们其实就住在同一座城市、甚至共享同一个基站呢？( •̀ ω •́ )✧
xor: 那些你觉得离你很远的“智慧校园”和压榨人的破公司，也许就发生在你身边哦~
zephyr: 喂喂喂，别在频道里讲赛博鬼故事啊
xor: 嘻嘻，开玩笑的啦~
-> dm_zephyr_01_intro