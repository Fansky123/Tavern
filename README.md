# 酒馆手记 · Tavern

[![一只戴眼镜的小龙正用羽毛笔记下酒馆里的对局](site/assets/cover.jpg)](https://tavern.fanapi.cc/)

酒馆手记是国服《炉石传说》单人酒馆战棋的 Windows 桌面助手。招募时在悬浮窗里看选牌、升本与阵容建议，战斗后查上次交手的站位，结束后逐回合复盘。离线分析、图鉴和存档无需注册。

**[官网与功能预览](https://tavern.fanapi.cc/tavern/) · [Windows 安装包](https://s3.fanapi.cc/tavern-releases/v0.4.3/Tavern-0.4.3-Setup-x64.exe) · [免安装版](https://s3.fanapi.cc/tavern-releases/v0.4.3/Tavern-0.4.3-Portable-x64.zip) · [GitHub Releases](https://github.com/Fansky123/Tavern/releases)**

### 安装 v0.4.3

支持 Windows 10 / 11 x64，两版都包含 .NET 运行时。安装包提供中文安装向导和卸载入口。使用免安装版请解压全部文件，双击 `Tavern.exe` 并保留同目录的 `coach.exe`。

当前程序未进行代码签名。可在 PowerShell 中执行 `Get-FileHash .\Tavern-0.4.3-Setup-x64.exe -Algorithm SHA256`，与 [校验文件](https://s3.fanapi.cc/tavern-releases/v0.4.3/SHA256SUMS.txt) 或 [对应版本的发布记录](https://github.com/Fansky123/Tavern/releases/tag/v0.4.3) 核对。遇到校验不一致请停止安装。

![实时牌桌和酒馆教练](site/assets/table.webp)

## 钱包和平台 AI

从 v0.4.2 起，账号请求携带固定的助手标识 `X-Game-Assistant: tavern`，供共用后台区分酒馆手记与焰镜。标识不包含设备编号、玩家昵称或游戏日志。使用原账号即可，余额和计费方式不变。

1. 点击顶部「登录 / 钱包」。第一次使用可直接注册，账号支持汉字、字母、数字和部分符号，长度为 3–60 个字符。密码为 10–72 个 UTF-8 字节。勾选记住登录后，客户端用 Windows 当前用户加密保存会话凭证。
2. 客户端默认连接 https://tavern.fanapi.cc 。平台账号与本机测试账号相互独立。旧版本如仍在本机登录，请先退出，再在「账号服务地址」填入正式地址并保存。不会向新地址转发原来的会话。未登录且保留旧默认值的客户端会自动改用正式地址。
3. 打开「我的钱包」，选择当前可用的支付方式，单次 1 元起充。金额支持两位小数。付款后会自动查询结果，也可返回客户端点击「刷新余额」。如未到账，请先保留订单号并联系运营方，避免重复付款。
4. 选择 gpt-6.2-sol 或 gpt-6.3-astra。两款模型共用余额。以客户端展示的每百万 Token 价格为准。缓存命中量已包含在输入量中，只收取一次缓存费用。服务端在请求前检查余额，完整回答且用量有效时按实际用量扣费。可在「余额流水」核对模型、单价、用量、费用和余额。
5. 在悬浮窗或牌桌点击「AI 分析当前」，也可在「问教练」中选择「平台 AI」提问。每一次成功的分析或重试都会单独计费。等待期间可查看下方的离线教练。若提示「牌桌已变化」，请先核对当前手牌和金币。
6. 默认关闭自动分析。点击悬浮窗「开启每轮自动」或钱包里的「每轮招募自动分析一次」，确认后在本机为当前账号、服务、模型和价格保存选择。切换模型或调价后请重新确认。实时招募每轮自动分析至多一次，回放不会自动请求。随时可点「关闭自动」。
7. 旧版有效会员按原权益使用至到期。旧版客户端不会自动扣除钱包余额，请升级后再按量使用。

## 系统托盘

默认最小化到 Windows 系统托盘，悬浮窗与跟踪继续工作。左键点击图标恢复主窗口，右键可切换悬浮窗、打开设置或完全退出。关闭按钮默认退出应用，可在「偏好设置 → 系统托盘」改为收进托盘。更新前请先退出托盘中的手记。

## 打开第一局

点顶栏「启动炉石」，通过战网启动《炉石传说》。要先登录或更新，点旁边的「战网」即可单独打开平台。游戏已经运行时，按钮变为「切回炉石」。右键系统托盘图标也有这两个入口。无需先登录手记或选择日志，助手不会自动登录、选区或开始对局。

1. 默认寻找 D:\Hearthstone\Logs 中最新的 Hearthstone_…\Power.log。其他安装位置请在齿轮菜单选择 Logs 目录并保存，或手动打开一份 Power.log。
2. 启动炉石前，如底栏出现「设置 512 MB 日志」，建议点它并确认。随后进入单人酒馆战棋。看到「实时招募」代表正在跟踪有新记录的对局。战斗中会保留上一张招募快照。
3. 用右上角按钮切换悬浮窗。拖动悬浮窗标题移动位置，点折叠图标切换精简视图。推荐窗口化或无边框显示，独占全屏下未验证。
4. 点击回合、卡牌或历史购买，查看对应时间点的场面。拖动时间条或使用播放按钮以 1×、2×、4× 速度浏览操作。点「跟踪最新」恢复跟踪。

| 快捷键 | 操作 |
| --- | --- |
| Ctrl + Alt + T | 打开或关闭悬浮窗 |
| Ctrl + Alt + L | 开关鼠标穿透。穿透期间也可用此快捷键解锁 |
| Ctrl + O | 打开日志 |
| 左右键、Home、End | 上一步、下一步、开局、最后一步 |
| 空格 | 播放或暂停 |
| Ctrl + Enter | 在提问框内发送 |
| Esc | 返回牌桌、关闭卡牌详情或停止回放 |

## 读懂建议

- 牌桌按照日志中的牌位摆放。紫色角标是星级，左下和右下分别是攻击与生命。缺少实时属性时回退到本地基础值。金色标签、金色光圈与盾形底框分别表示金色、圣盾与嘲讽。卡牌详情包含基础文本，部分数值会随实际对局变化。
- 决策页按当前场面、费用、对子、三连、空位、种族和手牌给出排序与取舍。发现候选记录齐全时也能比较选项。金币由资源字段估算，特殊货币、减费和有条件的效果要再核对游戏牌面。
- 阵容页根据场上与手牌给出方向和可留意的牌。按种族或技能条件计算的建议没有使用实时梯队数据，不代表最优解。
- 记牌页单列普通版、金色、商店和公开的对手记录。对手数据只取当前时点以前每个席位最后一次见到的随从，其中可能有临时单位。隐藏手牌、未公开的站位、公共卡池精确余量和真实胜率均无法直接得出。
- 对手页展示当时的公开排名、酒馆等级、生命、护甲、三连、过往交手和残影提示。只见到攻击事件时会标为部分记录。场面对照仅比较公开属性。
- 复盘页可回看同一文件里的多局对战、回合、购买、发现和交手记录，并导出 Markdown。图鉴收录本地版本带卡池标记的 281 个随从和 81 个法术，支持名称、技能、编号、星级和种族筛选。图鉴范围可能大于本局实际可用范围。

## 日志与存档

默认自动保存解析后的快照，在设置中可关闭后续保存。存档在 %LOCALAPPDATA%\TavernCompanion\Replays，配置在同级 preferences.json。存档不保存原始日志、玩家昵称、账号、提问或密钥。旧日志被游戏清理后，可从「对局复盘」打开已有存档。程序不自动清理炉石文件。

炉石在 Power.log 写入 `Truncating log` 后，实时跟踪会暂停，悬浮窗会收起旧建议。主窗口的「回看截断前的牌桌」可以查看已记录的回合。未写入的回合无法恢复。

**建议把单个日志文件的上限设为 512 MB。** 炉石默认约 10 MB 的上限可能在对局中途用完。连续对局会共用同一个 Power.log，文件按实际记录量增长。设为 512 MB 后，手记会在预计剩余容量不超过 128 MB 时提醒你打完本局再重启炉石。各次启动的其他日志和历史文件另计。

在齿轮菜单的「日志与存档」中选择 128、256、512 或 1024 MB。512 MB 为推荐值。确认后，手记会备份安装目录的 client.config 并写入 [Log] 段的 FileSizeLimit.Int。反复调节会保留最初的备份，点击「还原日志上限」可恢复原状态。其他程序修改过配置时，手记会停止覆盖。

修改要等下次启动炉石才生效，实际写入行为取决于游戏版本。如当前正在对局，请打完再完全退出并重新启动炉石。手记会在 Logs 目录查找新的 Power.log。若已手动导入回放，先点「跟踪最新」。

如果没有 Power.log，请打开「日志与存档」，检查目录并选择「启用详细日志」。确认后，手记会备份 %LOCALAPPDATA%\Blizzard\Hearthstone\log.config 并配置 [Power] 段的 LogLevel=1、FilePrinting=true 和 Verbose=true，可在原位置还原。重新启动炉石后生效。也可在首次运行前通过 TAVERN_LOGS 指向其他日志目录。

## 教练与隐私

随客户端启动的 coach.exe 仅侦听随机的 127.0.0.1 端口。离线规则和预设问题无需密钥。关闭主窗口会结束随附服务。账号后台单独运行。程序只读对局日志，不读取游戏进程内存，不注入游戏，不代替玩家进行操作。

使用平台 AI 时无需在客户端填写 API 密钥。后台保留账户、模型、用量、账单、订单和请求状态，不存储原始日志或对话正文。登录后客户端会定期刷新余额。退出登录会移除本地凭证。

个人接口为可选项。可在设置里填写兼容 Chat Completions 的 HTTPS 基础地址、模型名称和 API 密钥。个人接口默认地址为 https://midcode.cc/v1 。密钥默认只在本次使用，也可勾选 Windows 当前用户加密存储。更换地址后须重新输入。首次使用亦可通过 MIDCODE_BASE_URL、MIDCODE_MODEL、MIDCODE_API_KEY 提供参数。请勿把真实密钥随应用打包。

「问教练」默认离线。主动选择模型问答并发送，或勾选本次启动的每轮招募自动请求，才会向所选服务发送局面，可能产生费用。数据包括英雄、回合、酒馆等级、生命与护甲、费用、可见卡牌及属性、相关旧交手记录和问题。不会自动上传原始文件或玩家标识。请勿在问题里写账号或敏感信息。自动请求按本局回合去重，本地决策则随每个新局面更新。

## 构建与验证

| 目录 | 内容 |
| --- | --- |
| [desktop](desktop) | .NET 10、WPF 客户端、透明悬浮窗、日志解析和回放 |
| [server](server) | 随客户端启动的 Go 分析服务和离线决策规则 |
| [server/cmd/tavern-admin](server/cmd/tavern-admin) | 可独立部署的账号、钱包、模型、用量和订单服务，含管理端网页 |
| [site](site) | 静态下载页，可用 `python -m http.server 8080 --directory site` 本地预览 |
| [installer](installer) 与 [tools](tools) | NSIS 安装向导、卡库、素材和发布工具 |

在 Windows 上安装 .NET 10 SDK 和 Go 1.24 或更高版本。在仓库根目录运行下列命令。源码内置卡牌数据，缺少原画时会显示自绘卡背。若需本地缓存插画，可在构建前使用 Node.js 22 或更新版本执行 `node tools/catalog.cjs --art-only`。该步骤会从 HearthstoneJSON 下载缩略图，须遵守相关素材的使用条件。

```
go -C server test ./... -count=1
go -C server vet ./...
go -C server build -trimpath -ldflags "-s -w" -o ../dist/coach.exe .
go -C server build -trimpath -ldflags "-s -w" -o ../ops/tavern-admin.exe ./cmd/tavern-admin
dotnet publish desktop/Tavern.csproj -c Release -o dist
dist\Tavern.exe
```

本机联调可以先运行 `ops\tavern-admin.exe`，管理入口为 [本机后台](http://127.0.0.1:17790/admin/)。退出当前平台账号后，把客户端账号服务地址改为 `http://127.0.0.1:17790`。首次运行也可设置 `TAVERN_PLATFORM`。自建服务、AI 密钥及支付设置见 [部署说明](ADMIN.md)。

若有自己的日志，可在本机运行回放测试。请勿把日志、截图中的身份信息或任何凭据提交到仓库。

```text
dist\Tavern.exe --audit report.json "D:\日志目录\Power.log"
dotnet run --project tests/ReplayTests.csproj -c Release -- frames.json "D:\日志目录\Power.log"
```

测试首个日志需包含可识别的完整招募快照。--preview 文件夹 会在提供合适日志时生成本地 UI 截图并自动关闭。自动化预览不使用用户密钥和实际存档。tools/catalog.cjs 可从本地 HearthstoneJSON 完整中文卡库更新已知条目，--art 可补充缺失牌图。tools/paint.py 用 Pillow 生成自绘图标和纸张纹理。

v0.4.0 在三份国服日志和七局脱敏记录上验证了 1,256 个招募快照。样本中的 181 次可识别拖动购买均能匹配到前一张商店快照。约 445 MB 的合并回放用于验证大文件读取和剩余容量提醒。实际日志上限取决于游戏版本。游戏补丁可能改变日志格式或卡牌效果，请在游戏中核对实际费用和属性。当前主要支持单人模式。

可选桌面集成测试需要将 TAVERN_DESKTOP_EXE 和 TAVERN_DESKTOP_PROOFS 分别设为已构建的 Tavern.exe 和测试截图目录的绝对路径，并将 TAVERN_LOGS 指向有完整招募记录的日志目录。执行 go -C server test ./cmd/tavern-admin -run TestDesktopEndToEnd -count=1 -v。测试使用 127.0.0.1:17818、临时数据库和模拟模型，分别检查两款模型的登录、余额、提问、扣款、流水与退出。测试不会调用收费模型。

## 制作发布包

完成上述构建后，使用 Python 3.11 或更新版本和 NSIS 3。请把 SDK 路径换成本机 dotnet.exe 所在目录，并确保 makensis.exe 可从命令行调用。

```text
python tools/notices.py "C:\Program Files\dotnet"
makensis /INPUTCHARSET UTF8 installer\Tavern.nsi
python tools/package.py
```

`dist` 下会得到安装程序、免安装 ZIP 和 SHA256SUMS.txt。请先校验文件再上传到自己的发布存储。自建网站需更新 `site/index.html` 中的下载地址、仓库、版本和域名。仓库不包含运营数据、支付参数、实际服务密钥或玩家日志。

## 授权与反馈

- [HearthstoneJSON 中文数据](https://hearthstonejson.com/)和[卡图接口](https://hearthstonejson.com/docs/images.html)提供卡牌资料和图像。牌图属于各自权利人。酒馆背景使用 gpt-image-2.6-flare 生成，酒杯徽章和属性角标由本项目绘制。
- [回归样本来源](https://github.com/ElGrandeNono/bg-tracker/tree/7980419344f9b0895eed28f4aab53188727334d9/fixtures)和[长日志配置参考](https://github.com/ElGrandeNono/bg-tracker/blob/main/packages/core/src/watcher/gameConfig.ts)。
- 自有代码以 [MIT](LICENSE) 授权，第三方内容的权利归属见 [NOTICE.md](NOTICE.md)。本项目与暴雪娱乐、网易无隶属关系。使用前请核对游戏和赛事规则。
- 欢迎在 [Issues](https://github.com/Fansky123/Tavern/issues) 提交功能建议和可复现的问题。涉及安全或隐私时请先阅读 [SECURITY.md](SECURITY.md)。
