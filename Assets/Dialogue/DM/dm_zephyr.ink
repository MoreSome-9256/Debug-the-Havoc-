=== dm_zephyr_01_intro ===
@zephyr
zephyr: 喂，{player_name}，还在吗？

* [在，怎么了？]
    zephyr: 嘿嘿，想跟你说个正经事
    -> dm_zephyr_01_reason

* [你该不会要拉我买币吧（）]
    zephyr: 卧槽你把我想成什么人了！
    zephyr: 虽然刚才确实涨了两个点，但这次真不是！
    -> dm_zephyr_01_reason

= dm_zephyr_01_reason
zephyr: 今天真得谢谢你。要不是你歪打正着摸进来，还把那份文档翻出来，咱们估计真要错过一条大鱼了
zephyr: 群里那帮家伙嘴上不说，其实都挺认可你的
zephyr: 不过话说回来，一直对着冷冰冰的字符敲字，总觉得少点“同事”的实感啊
zephyr: 你现在方便接个加密视频不？就当是……领队的入职谈话？

* [等等，你们不是超注重隐私的吗？怎么突然要开视频]
    zephyr: 啧，这你就不懂了吧！
    zephyr: 我刚用4x4给的新路由节点搭了条点对点单向加密流，连画面都走了本地实时混淆——绝对安全！
    zephyr: 再说了，只开我这边，你不开摄像头也行
    -> dm_zephyr_01_start_call

* [行啊，让我看看大群主长什么样]
    zephyr: 嘿嘿，那你可得做好心理准备，别被哥的帅气闪瞎眼！
    zephyr: 放心，只开我这边的单向加密流，你那边不用开摄像头
    -> dm_zephyr_01_start_call

= dm_zephyr_01_start_call
zephyr: 我戴个墨镜调整一下灯光 # delay:3.0
zephyr: OK！
zephyr: 接听吧，{player_name}！
~ trigger_event("start_video_call:zephyr_day1")
-> END